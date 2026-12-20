using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class SeatEditor {
    static MeshFilter FindFilter(string name)=>UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Single(f=>f.name==name&&f.GetComponent<MeshRenderer>().enabled);
    // Copy the six untouched feet with their complete vertex records, including the old tangent basis.
    static string FilterFront(MeshFilter filter,bool create,out int keep,out int cut){
        var mesh=filter.sharedMesh;
        using var snapshot=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(mesh);var d=snapshot[0];
        if(d.subMeshCount!=1||mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color)||mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1))throw new Exception("unexpected source channels");
        using var pos=new NativeArray<Vector3>(d.vertexCount,Allocator.Temp);using var n=new NativeArray<Vector3>(d.vertexCount,Allocator.Temp);
        using var uv=new NativeArray<Vector2>(d.vertexCount,Allocator.Temp);using var tan=new NativeArray<Vector4>(d.vertexCount,Allocator.Temp);
        using var ix=new NativeArray<int>(d.GetSubMesh(0).indexCount,Allocator.Temp);
        d.GetVertices(pos);d.GetNormals(n);d.GetTangents(tan);d.GetUVs(0,uv);d.GetIndices(ix,0,true);
        var remap=new Dictionary<int,int>();var vs=new List<Vector3>();var ns=new List<Vector3>();var us=new List<Vector2>();var ts=new List<Vector4>();var ids=new List<int>();cut=keep=0;
        bool Target(Vector3 p)=>Mathf.Abs(Mathf.Abs(p.x)-3.5f)<.70f&&Mathf.Abs(p.z-18.2f)<.70f&&p.y>3.939f&&p.y<4.251f;
        using var ledger=new MemoryStream();using var wr=new BinaryWriter(ledger);
        for(int i=0;i<ix.Length;i+=3){
            int count=0;for(int j=0;j<3;j++)if(Target(filter.transform.TransformPoint(pos[ix[i+j]])))count++;
            if(count==3){cut++;continue;}if(count!=0)throw new Exception("patch crosses triangle boundary");keep++;
            for(int j=0;j<3;j++){
                int v=ix[i+j];var p=pos[v];var normal=n[v];var t=tan[v];var st=uv[v];
                foreach(float val in new[]{p.x,p.y,p.z,normal.x,normal.y,normal.z,t.x,t.y,t.z,t.w,st.x,st.y})wr.Write(val);
                if(!create)continue;
                if(!remap.TryGetValue(v,out int mapped)){mapped=vs.Count;remap[v]=mapped;vs.Add(p);ns.Add(normal);ts.Add(t);us.Add(st);}ids.Add(mapped);
            }
        }
        if(create){
            var dest=new Mesh{name="Six preserved forecourt collars"};dest.SetVertices(vs);dest.SetNormals(ns);dest.SetTangents(ts);dest.SetUVs(0,us);dest.SetTriangles(ids,0);dest.RecalculateBounds();
            AssetDatabase.CreateAsset(dest,Dir+"Six untouched feet.asset");filter.sharedMesh=dest;
        }
        wr.Flush();return BitConverter.ToString(SHA256.Create().ComputeHash(ledger.ToArray())).Replace("-","");
    }
    public static void Prepare(){
        var scene=EditorSceneManager.OpenScene(Base);if(!EditorSceneManager.SaveScene(scene,Main,true))throw new Exception("scene copy");scene=EditorSceneManager.OpenScene(Main);
        var batch=FindFilter("Front_Ashlar");string before=FilterFront(batch,true,out int retained,out int removed);if(removed!=472||retained!=1416)throw new Exception("patch size");
        var rows=new List<string>{"source_front_retained_triangles="+retained,"source_front_removed_triangles="+removed,"untouched_attributes_sha256="+before};
        using var b=new BinaryReader(File.OpenRead(Path.Combine(Root,"Models/seats.bin")));if(b.ReadInt32()!=2)throw new Exception("two seats required");
        var seen=new HashSet<string>();for(int k=0;k<2;k++){
            string name=Encoding.UTF8.GetString(b.ReadBytes(b.ReadInt32())),id=name.Substring(5);if(!seen.Add(id)||!(id=="018"||id=="024"))throw new Exception(name);
            var mf=FindFilter("R24 Stone neck "+id);var tr=mf.transform;bool flipped=tr.localToWorldMatrix.determinant<0;
            int nv=b.ReadInt32(),ni=b.ReadInt32();var p=new Vector3[nv];var n=new Vector3[nv];var uv=new Vector2[nv];var ix=new int[ni];float maxTransformError=0;
            for(int i=0;i<nv;i++){float x=b.ReadSingle(),y=b.ReadSingle(),h=b.ReadSingle(),nx=b.ReadSingle(),ny=b.ReadSingle(),nz=b.ReadSingle();
                var world=new Vector3(x,h,y-148);p[i]=tr.InverseTransformPoint(world);maxTransformError=Mathf.Max(maxTransformError,(tr.TransformPoint(p[i])-world).magnitude);
                n[i]=tr.localToWorldMatrix.transpose.MultiplyVector(new(nx,nz,ny)).normalized;uv[i]=new(b.ReadSingle(),b.ReadSingle());}
            for(int i=0;i<ni;i+=3){ix[i]=b.ReadInt32();ix[i+(flipped?1:2)]=b.ReadInt32();ix[i+(flipped?2:1)]=b.ReadInt32();}
            var m=new Mesh{name="Turned stone "+id,vertices=p,normals=n,uv=uv,triangles=ix};m.RecalculateTangents();m.RecalculateBounds();
            float minArea=float.MaxValue;for(int i=0;i<ni;i+=3){int a=ix[i],q=ix[i+1],c=ix[i+2];var cross=Vector3.Cross(p[q]-p[a],p[c]-p[a]);minArea=Mathf.Min(minArea,cross.magnitude*.5f);
                if(Vector3.Dot(cross,n[a])<=0||Vector3.Dot(cross,n[q])<=0||Vector3.Dot(cross,n[c])<=0)throw new Exception("winding "+name);}
            if(minArea<1e-9f||maxTransformError>.00002f||m.tangents.Any(t=>!float.IsFinite(t.x+t.y+t.z+t.w)||Mathf.Abs(t.w)!=1))throw new Exception("transport gate "+name);
            rows.Add(FormattableString.Invariant($"{name}: {nv} vertices, {ni/3} triangles, min face {minArea:E4}, max transform error {maxTransformError:E3} m"));AssetDatabase.CreateAsset(m,Dir+name+".asset");mf.sharedMesh=m;
        }
        if(b.BaseStream.Position!=b.BaseStream.Length)throw new Exception("trailing data");EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(Main);string after=FilterFront(FindFilter("Front_Ashlar"),false,out int remaining,out int hits);
        if(remaining!=retained||hits!=0||after!=before)throw new Exception("untouched feet differ on reload");rows.Add("reloaded_sha256="+after);File.WriteAllLines(Path.Combine(Root,"Reports/import.txt"),rows);
        File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true).Union(AssetDatabase.GetDependencies(East,true)).Union(AssetDatabase.GetDependencies(Pond,true)).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)));
    }
}
