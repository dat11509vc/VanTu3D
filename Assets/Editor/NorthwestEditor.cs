using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VanTu.UX00R02B;

public static class NorthwestEditor {
 public const string Dir="Assets/NorthwestStudy/",Main=Dir+"WestWalk.unity",Module="NW1 | closed northwest house";
 public static string Root=>Environment.GetEnvironmentVariable("VT_NORTHWEST");
 public static readonly string[] Scenes={Main,HallPostsEditor.East,HallPostsEditor.Pond};
 public static void Prepare(){
  Directory.CreateDirectory(Dir);AssetDatabase.Refresh();
  var sc=EditorSceneManager.OpenScene(HallPostsEditor.Main);
  if(!EditorSceneManager.SaveScene(sc,Main,true))throw new IOException("scene copy");sc=EditorSceneManager.OpenScene(Main);
  var study=EditorSceneManager.OpenScene(ToEditor.Main,OpenSceneMode.Additive);
  var house=study.GetRootGameObjects().Single(o=>o.name=="NT1 | rear court proposal");
  SceneManager.MoveGameObjectToScene(house,sc);EditorSceneManager.CloseScene(study,true);
  var root=new GameObject(Module);
  using(var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Models/nw1.bin")))){
   int groups=rd.ReadInt32();
   for(int k=0;k<groups;k++){
    string name=Encoding.UTF8.GetString(rd.ReadBytes(rd.ReadInt32()));
    int nv=rd.ReadInt32(),ni=rd.ReadInt32();var v=new Vector3[nv];var n=new Vector3[nv];var uv=new Vector2[nv];var ix=new int[ni];
    for(int i=0;i<nv;i++){
     float x=rd.ReadSingle(),y=rd.ReadSingle(),z=rd.ReadSingle(),a=rd.ReadSingle(),b=rd.ReadSingle(),c=rd.ReadSingle();v[i]=new(x,z,y-148);n[i]=new(a,c,b);uv[i]=new(rd.ReadSingle(),rd.ReadSingle());
    }
    for(int i=0;i<ni;i+=3){ix[i]=rd.ReadInt32();ix[i+2]=rd.ReadInt32();ix[i+1]=rd.ReadInt32();}
    var mesh=new Mesh{name="NW1 "+name,vertices=v,normals=n,uv=uv,triangles=ix};mesh.RecalculateBounds();mesh.RecalculateTangents();
    if(mesh.tangents.Any(t=>!float.IsFinite(t.x+t.y+t.z+t.w)))throw new Exception("basis "+name);
    string path=Dir+name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
    if(old){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);mesh=old;}else AssetDatabase.CreateAsset(mesh,path);
    string mat=name switch{"Roof"=>"R36/Roof field","Soffit"=>"RoofCourses/Lining","Stone"=>"R36/Ashlar","Wood"=>"R36/Redwood","Frame"=>"R36/Honey","Shutters"=>"R36/Deepwood","Lime"=>"AncestorStudy/Limewash","Tile"=>"AncestorStudy/Court brick",_=>throw new Exception(name)};
    var o=new GameObject("NW1 "+name);o.transform.SetParent(root.transform,false);o.layer=10;
    o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshCollider>().sharedMesh=mesh;
    o.AddComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/"+mat+".mat");
    if(!o.GetComponent<MeshRenderer>().sharedMaterial)throw new IOException(mat);
   }
   if(rd.BaseStream.Position!=rd.BaseStream.Length)throw new IOException("stream");
  }
  var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();app.actor.enabled=false;app.actor.transform.position=new(-40,.05f,39);app.actor.enabled=true;
  EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();
  File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true));
 }
 public static void Build(){
  var t=NamedBuildTarget.Android;var id=PlayerSettings.GetApplicationIdentifier(t);var label=PlayerSettings.productName;int code=PlayerSettings.Android.bundleVersionCode;
  try{PlayerSettings.SetApplicationIdentifier(t,"com.vantu.mp1.northwest");PlayerSettings.productName="Vân Tự · Tây Bắc";PlayerSettings.Android.bundleVersionCode=1;
   if(PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("ABI");
   var res=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_Northwest_NW1_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),res.result+" errors="+res.totalErrors+" warnings="+res.totalWarnings);
   if(res.result!=BuildResult.Succeeded||res.totalErrors!=0)throw new Exception("build");
  }finally{PlayerSettings.SetApplicationIdentifier(t,id);PlayerSettings.productName=label;PlayerSettings.Android.bundleVersionCode=code;AssetDatabase.SaveAssets();}
 }
}
