using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
public static class R36Receiver {
    public static void Install(GameObject hall,string root){
        const string dir="Assets/R36/";string texPath=dir+"EnvelopeVisibility.png";
        File.Copy(Path.Combine(root,"Modules/EnvelopeVisibility.png"),texPath,true);AssetDatabase.ImportAsset(texPath);
        var importer=(TextureImporter)AssetImporter.GetAtPath(texPath);importer.sRGBTexture=false;importer.wrapMode=TextureWrapMode.Clamp;importer.mipmapEnabled=true;importer.SaveAndReimport();
        var obj=hall.transform.Find("Hall__Plaster");var mf=obj.GetComponent<MeshFilter>();var mr=obj.GetComponent<MeshRenderer>();
        Mesh old=mf.sharedMesh;var indices=old.triangles;var v=old.vertices;var inner=new List<int>();var rest=new List<int>();
        for(int i=0;i<indices.Length;i+=3){var a=v[indices[i]];var b=v[indices[i+1]];var c=v[indices[i+2]];
            bool match=Mathf.Abs(a.z-49.29f)<.001f&&Mathf.Abs(b.z-49.29f)<.001f&&Mathf.Abs(c.z-49.29f)<.001f;
            var list=match?inner:rest;list.Add(indices[i]);list.Add(indices[i+1]);list.Add(indices[i+2]);}
        if(inner.Count==0)throw new Exception("Rear receiver missing");
        var mesh=UnityEngine.Object.Instantiate(old);mesh.name="Envelope receiver";mesh.subMeshCount=2;mesh.SetTriangles(rest,0);mesh.SetTriangles(inner,1);
        AssetDatabase.CreateAsset(mesh,dir+"Envelope receiver.asset");mf.sharedMesh=mesh;
        var shader=Shader.Find("VanTu/R36/Daylit enclosure");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Invalid receiver shader");
        var material=new Material(shader);material.SetTexture("_BaseMap",mr.sharedMaterial.GetTexture("_BaseMap"));material.SetColor("_BaseColor",mr.sharedMaterial.GetColor("_BaseColor"));material.SetTexture("_Visibility",AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));AssetDatabase.CreateAsset(material,dir+"Inside plaster.mat");mr.sharedMaterials=new[]{mr.sharedMaterial,material};
        File.WriteAllText(Path.Combine(root,"Reports/receiver.txt"),"Existing north wall: "+inner.Count/3+" triangles assigned; position and UV unchanged. Fixed daylight sky and sun visibility.");
    }
}

