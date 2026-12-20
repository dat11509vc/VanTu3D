using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public static partial class MP1InteriorCompletion
{
    const string Scene = "Assets/GableApproach/MP1Visit.unity";
    const string DirectoryPath = "Assets/GableApproach/Interior/Completion";
    const string WorkName = "MP1 | interior completion";
    const string Evidence = "D:/SOURCE/VanTu3D/Docs/Programme/MP1Production/";
    const float Floor = 3.606f;
    static readonly float[] Posts = {-17.5f,-10.5f,-3.5f,3.5f,10.5f,17.5f};
    static readonly float[] Rows = {30.4f,37.6f,45.8f};

    sealed class Assembly
    {
        readonly List<Vector3> vertices = new();
        readonly List<Vector2> uv = new();
        readonly List<Color> colors = new();
        readonly List<int> triangles = new();

        readonly Func<Vector3,Vector3,Color> lighting;
        public Assembly(Func<Vector3,Vector3,Color> lighting=null) => this.lighting=lighting;

        public void Polygon(Vector3[] points, Vector3 normal, Vector3 grain)
        {
            if (Vector3.Dot(Vector3.Cross(points[1]-points[0],points[2]-points[0]),normal)<0)
                Array.Reverse(points);
            int start = vertices.Count;
            Vector3 across = Vector3.Cross(normal,grain).normalized;
            if (across.sqrMagnitude<.1f) { grain=Vector3.forward; across=Vector3.Cross(normal,grain).normalized; }
            foreach (var p in points)
            {
                vertices.Add(p);
                uv.Add(new Vector2(Vector3.Dot(p,across)*.8f,Vector3.Dot(p,grain)*.47f));
                float entry = Mathf.Exp(-Mathf.Abs(p.z-25.2f)/8f)*Mathf.Exp(-p.x*p.x/95);
                float flank = Mathf.SmoothStep(0,.12f,Mathf.Abs(p.x)/24);
                float light = .32f + entry*.18f + flank + Mathf.Max(normal.y,0)*.09f;
                light *= 1f + normal.z*-.12f;
                colors.Add(lighting==null?new Color(light*1.06f,light,light*.92f,1):lighting(p,normal));
            }
            for (int i=1;i+1<points.Length;i++) triangles.AddRange(new[]{start,start+i,start+i+1});
        }

        public void Prism(Vector3 start, Vector3 end, Vector2[] outline)
        {
            float signedArea=0;
            for(int i=0;i<outline.Length;i++)
            {
                Vector2 from=outline[i], to=outline[(i+1)%outline.Length];
                signedArea+=from.x*to.y-to.x*from.y;
            }
            if(signedArea<0)Array.Reverse(outline);
            Vector3 axis=(end-start).normalized;
            Vector3 cross = Mathf.Abs(axis.y)>.9f ? Vector3.right : Vector3.Cross(Vector3.up,axis).normalized;
            Vector3 rise=Vector3.Cross(axis,cross);
            var a=outline.Select(p=>start+cross*p.x+rise*p.y).ToArray();
            var b=outline.Select(p=>end+cross*p.x+rise*p.y).ToArray();
            Polygon((Vector3[])a.Clone(),-axis,rise);
            Polygon((Vector3[])b.Clone(),axis,rise);
            for(int i=0;i<a.Length;i++)
            {
                int j=(i+1)%a.Length;
                Vector3 n=Vector3.Cross(a[j]-a[i],axis).normalized;
                Polygon(new[]{a[i],a[j],b[j],b[i]},n,axis);
            }
        }

        public void Beam(Vector3 a,Vector3 b,float width,float depth,float bevel)
        {
            float x=width/2,y=depth/2;
            Prism(a,b,new[]{new Vector2(-x+bevel,-y),new(x-bevel,-y),new(x,-y+bevel),new(x,y-bevel),
                new(x-bevel,y),new(-x+bevel,y),new(-x,y-bevel),new(-x,-y+bevel)});
        }

        public void Bracket(float x,float z,Vector3 axis)
        {
            // The profile grows back into the column and laps the existing tie beam.
            Vector3 thickness=Vector3.Cross(Vector3.up,axis);
            var profile=new[]{new Vector2(.35f,10.49f),new(.58f,10.58f),new(.81f,10.85f),
                new(1.10f,11.25f),new(1.47f,11.58f),new(1.68f,11.72f),
                new(1.68f,11.85f),new(.35f,11.85f)};
            // Use convex sections to keep the underside curve and flat top free of triangulation artifacts.
            for(int i=0;i<profile.Length-3;i++)
            {
                Vector2 u=profile[i],v=profile[i+1];
                Prism(new Vector3(x,0,z)-thickness*.18f,new Vector3(x,0,z)+thickness*.18f,
                    new[]{new Vector2(-u.x,u.y),new Vector2(-v.x,v.y),
                          new Vector2(-v.x,11.85f),new Vector2(-u.x,11.85f)});
            }
        }

        public GameObject Store(Transform parent,string name,Material material,string folder=DirectoryPath)
        {
            var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uv);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            string path=$"{folder}/{name}.asset";
            var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(saved)
            {
                EditorUtility.CopySerialized(mesh,saved);
                UnityEngine.Object.DestroyImmediate(mesh);
                mesh=saved;
            }
            else AssetDatabase.CreateAsset(mesh,path);
            var node=new GameObject(name);
            node.transform.SetParent(parent,false);
            node.layer=10;
            node.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=node.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            return node;
        }
    }

    static Material Finish(string name,string reference,Color tint,string folder=DirectoryPath)
    {
        var source=AssetDatabase.LoadAssetAtPath<Material>(reference);
        if(!source) throw new Exception("Missing source finish "+reference);
        string path=$"{folder}/{name}.mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat)
        {
            mat=new Material(Shader.Find("VanTu/Interior/Architectural finish")){name=name};
            AssetDatabase.CreateAsset(mat,path);
        }
        var tex=source.HasProperty("_BaseMap")?source.GetTexture("_BaseMap"):source.mainTexture;
        if(tex)mat.SetTexture("_BaseMap",tex);
        mat.SetColor("_Tint",tint);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Transform Study(string name) => GameObject.Find("MP1 | central bay finish").transform.Find(name);

    public static void Integrate()=>Build(false);
    public static void Refine()=>Build(true);

    static void Build(bool refine)
    {
        var scene=EditorSceneManager.OpenScene(Scene);
        var existing=GameObject.Find(WorkName);
        if(refine!=!!existing)throw new Exception("Unexpected interior completion state");
        if(!GameObject.Find("UF1 | central timber rise")||!GameObject.Find("FF1 | lateral timber frame")||
            !GameObject.Find("MP1 | rear sanctuary wall")||!Study("CB1 Body")||!Study("CB1 Stand"))
            throw new Exception("Unexpected MP1 baseline");
        if(existing)UnityEngine.Object.DestroyImmediate(existing);
        else AssetDatabase.CreateFolder("Assets/GableApproach/Interior","Completion");
        var root=new GameObject(WorkName);
        var timber=Finish("Interior chestnut","Assets/PostArtLab/SP1 Shaft finish.asset",new Color(.70f,.73f,.75f,1));
        var lining=Finish("Interior soffit timber","Assets/PostArtLab/SP1 Shaft finish.asset",new Color(.84f,.85f,.83f,1));
        var stone=Finish("Interior blue grey stone","Assets/RearScreenLab/Stone.mat",new Color(.86f,.91f,.95f,1));

        var joints=new Assembly();
        foreach(float x in Posts) foreach(float z in Rows)
        {
            float neck=Mathf.Abs(x)<11?1.08f:1.0f;
            joints.Beam(new(x,11.37f,z),new(x,11.53f,z),neck,neck,.14f);
            joints.Beam(new(x,11.53f,z),new(x,11.77f,z),neck+.17f,neck+.17f,.17f);
            if(x>-17.5f)joints.Bracket(x,z,Vector3.left);
            if(x<17.5f)joints.Bracket(x,z,Vector3.right);
            if(z>30.4f)joints.Bracket(x,z,Vector3.back);
            if(z<45.8f)joints.Bracket(x,z,Vector3.forward);
        }
        joints.Store(root.transform,"Column heads and profiled braces",timber);

        // Secondary framing stays in the four flank bays. The central well stays open to UF1.
        foreach(int side in new[]{-1,1})
        {
            var ceiling=new Assembly();
            var edge=new Assembly();
            foreach(float x in new[]{10.5f,17.5f})
                edge.Beam(new(side*x,11.77f,30.4f),new(side*x,11.77f,45.8f),.32f,.31f,.035f);
            for(int i=0;i<Rows.Length-1;i++)
            {
                float start=Rows[i],end=Rows[i+1];
                for(int k=1;k<=6;k++)
                {
                    float z=Mathf.Lerp(start,end,k/7f);
                    ceiling.Beam(new(side*10.38f,11.91f,z),new(side*17.62f,11.91f,z),.14f,.24f,.022f);
                }
                // A narrower field of timber boards over the lateral gallery, between the exposed cross pieces.
                for(int k=0;k<10;k++)
                {
                    float x=side*(13.15f+k*.40f);
                    ceiling.Beam(new(x,12.04f,start+.18f),new(x,12.04f,end-.18f),.388f,.075f,.011f);
                }
            }
            ceiling.Store(root.transform,side<0?"West lateral rafters and boards":"East lateral rafters and boards",lining);
            edge.Store(root.transform,side<0?"West longitudinal ledgers":"East longitudinal ledgers",timber);
        }

        var rear=new Assembly();
        foreach(float x in new[]{-3.5f,3.5f})
        {
            rear.Beam(new(x,11.88f,45.8f),new(x,11.88f,49.31f),.42f,.49f,.06f);
            rear.Beam(new(x,4.49f,49.17f),new(x,12.04f,49.17f),.23f,.28f,.028f);
        }
        rear.Beam(new(-3.61f,10.85f,49.12f),new(3.61f,10.85f,49.12f),.34f,.28f,.043f);
        rear.Beam(new(-3.61f,11.56f,49.12f),new(3.61f,11.56f,49.12f),.32f,.25f,.043f);
        for(int i=-5;i<=5;i++)
            rear.Beam(new(i*.53f,10.96f,49.16f),new(i*.53f,11.55f,49.16f),.12f,.18f,.015f);
        rear.Store(root.transform,"Rear bay wall frame and head rails",timber);

        var basework=new Assembly();
        // Flat architectural podium, with a stone nosing and recessed base, no ritual fittings.
        basework.Beam(new(0,Floor+.14f,47.12f),new(0,Floor+.14f,49.26f),5.28f,.28f,.045f);
        basework.Beam(new(0,Floor+.31f,47.06f),new(0,Floor+.31f,49.26f),5.48f,.10f,.033f);
        var platform=basework.Store(root.transform,"Rear architectural stone podium",stone);
        // The bevel is decorative, so keep the contact within its outside edge.
        var contact=platform.AddComponent<BoxCollider>();
        contact.center=new Vector3(0,Floor+.1775f,48.165f);
        contact.size=new Vector3(5.42f,.355f,2.20f);

        foreach(int side in new[]{-1,1})
        {
            var sideBase=new Assembly();
            foreach(var span in new[]{new Vector2(32f,35.4f),new Vector2(39.3f,43.4f)})
            {
                float x=side*23.99f;
                sideBase.Beam(new(x,3.76f,span.x),new(x,3.76f,span.y),.20f,.30f,.027f);
                sideBase.Beam(new(x,3.93f,span.x),new(x,3.93f,span.y),.24f,.095f,.024f);
            }
            var wall=sideBase.Store(root.transform,side<0?"West wall stone transition":"East wall stone transition",stone);
            wall.AddComponent<MeshCollider>().sharedMesh=wall.GetComponent<MeshFilter>().sharedMesh;
        }

        Study("CB1 Body").gameObject.SetActive(false);
        Study("CB1 Stand").gameObject.SetActive(false);
        var clearance=UnityEngine.Object.FindAnyObjectByType<SiteCameraClearance>();
        if(clearance)
            clearance.obstacles=clearance.obstacles.Where(m=>m&&m.name!="CB1 Body"&&m.name!="CB1 Stand")
                .Append(platform.GetComponent<MeshFilter>()).Distinct().ToArray();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new Exception("Save MP1Visit failed");
        File.WriteAllLines(Evidence+"interior-completion-geometry.txt",
            root.GetComponentsInChildren<MeshFilter>().Select(m=>$"{m.name} | {m.sharedMesh.triangles.Length/3} tris | {m.sharedMesh.bounds}"));
    }
}
