using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanTu.UX00R02B;
public static class WestTurnEditor{
 public const string Dir="Assets/WestTurnLab/",Main=Dir+"Study.unity";
 public static string Root=>Environment.GetEnvironmentVariable("VT_WEST_TURN");
 public static readonly string[] Scenes={Main,HallPostsEditor.East,HallPostsEditor.Pond,NorthHallEditor.Close,WestBaysEditor.Close};
 public static void Prepare(){
  var sc=EditorSceneManager.OpenScene(WestBaysEditor.Main);if(!EditorSceneManager.SaveScene(sc,Main,true))throw new IOException("v19 scene copy");sc=EditorSceneManager.OpenScene(Main);
  var root=new GameObject("WJ1 | north path study");
  foreach(string key in new[]{"Brick","Trim"}){
   using var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Models",key+".bin")));int nv=rd.ReadInt32(),ni=rd.ReadInt32();var v=new Vector3[nv];var n=new Vector3[nv];var uv=new Vector2[nv];var ix=new int[ni];
   for(int i=0;i<nv;i++){float x=rd.ReadSingle(),y=rd.ReadSingle(),z=rd.ReadSingle(),a=rd.ReadSingle(),b=rd.ReadSingle(),c=rd.ReadSingle();v[i]=new(x,z,y-148);n[i]=new(a,c,b);uv[i]=new(rd.ReadSingle(),rd.ReadSingle());}
   for(int i=0;i<ni;i+=3){ix[i]=rd.ReadInt32();ix[i+2]=rd.ReadInt32();ix[i+1]=rd.ReadInt32();}
   var m=new Mesh{name="WJ1 "+key,vertices=v,normals=n,uv=uv,triangles=ix};m.RecalculateBounds();m.RecalculateTangents();if(m.tangents.Any(t=>!float.IsFinite(t.x+t.y+t.z+t.w)))throw new Exception(key);
   string path=Dir+key+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old){EditorUtility.CopySerialized(m,old);UnityEngine.Object.DestroyImmediate(m);m=old;}else AssetDatabase.CreateAsset(m,path);
   var ob=new GameObject("WJ1 "+key);ob.transform.SetParent(root.transform,false);ob.layer=10;ob.AddComponent<MeshFilter>().sharedMesh=m;ob.AddComponent<MeshCollider>().sharedMesh=m;
   ob.AddComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(key=="Brick"?"Assets/WestBays/W1 fired floor.mat":"Assets/StoneCourt/Trim.mat");
  }
  var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();app.actor.enabled=false;app.actor.transform.position=new(-48,.19f,3);app.actor.enabled=true;EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();
  File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true));
 }
 public static void Build(){
  var t=NamedBuildTarget.Android;var id=PlayerSettings.GetApplicationIdentifier(t);var label=PlayerSettings.productName;int code=PlayerSettings.Android.bundleVersionCode;
  try{PlayerSettings.SetApplicationIdentifier(t,"com.vantu.mp1.westturn");PlayerSettings.productName="Vân Tự · Lối Tây Bắc hành lang";PlayerSettings.Android.bundleVersionCode=1;
   if(PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("ABI");var rep=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_WestTurn_WJ1_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),rep.result+" errors="+rep.totalErrors+" warnings="+rep.totalWarnings);if(rep.result!=BuildResult.Succeeded||rep.totalErrors!=0)throw new Exception("APK");
  }finally{PlayerSettings.SetApplicationIdentifier(t,id);PlayerSettings.productName=label;PlayerSettings.Android.bundleVersionCode=code;AssetDatabase.SaveAssets();}
 }
}
