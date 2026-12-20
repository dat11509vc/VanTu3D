using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using VanTu.MP1;
using VanTu.UX00R02B;
public static partial class MP1InteriorAudio {
 const string Root="D:/SOURCE/VanTu3D/Docs/Programme/MP1Production/", Scene="Assets/GableApproach/MP1Visit.unity";
 static string PathOf(Transform t)=>t.parent?PathOf(t.parent)+"/"+t.name:t.name;
 public static void Inventory(){
  EditorSceneManager.OpenScene(Scene);Physics.SyncTransforms();
  var rows=new List<string>{"kind\tpath\tasset\tmin\tmax\tmaterials"};
  foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
   var r=f.GetComponent<Renderer>();if(!r||!f.sharedMesh)continue;var b=r.bounds;
   if(b.max.x< -26||b.min.x>26||b.max.z<25||b.min.z>52||b.min.y>10||b.max.y<3.6)continue;
   rows.Add($"mesh:{r.enabled}:{f.gameObject.activeInHierarchy}\t{PathOf(f.transform)}\t{AssetDatabase.GetAssetPath(f.sharedMesh)}\t{b.min:F4}\t{b.max:F4}\t{string.Join("|",r.sharedMaterials.Select(AssetDatabase.GetAssetPath))}");
  }
  foreach(var c in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
   var b=c.bounds;if(b.max.x< -26||b.min.x>26||b.max.z<25||b.min.z>52||b.min.y>10||b.max.y<3.6)continue;
   rows.Add($"collider:{c.GetType().Name}:{c.enabled}\t{PathOf(c.transform)}\t\t{b.min:F4}\t{b.max:F4}");
  }
  File.WriteAllLines(Root+"interior-v65-inventory.tsv",rows);
  var a=UnityEngine.Object.FindAnyObjectByType<MP1Journey>();var audio=new List<string>();
  foreach(var clip in new[]{a.wind,a.water,a.bird,a.step,a.discovery,a.bellSound}){
   clip.LoadAudioData();var data=new float[clip.samples*clip.channels];bool ok=clip.GetData(data,0);double rms=Math.Sqrt(data.Select(x=>(double)x*x).Average());
   audio.Add($"{clip.name} path={AssetDatabase.GetAssetPath(clip)} samples={clip.samples} channels={clip.channels} load={clip.loadState} getData={ok} peak={data.Max(x=>Mathf.Abs(x))} rms={rms} loadType={clip.loadType}");
  }
  foreach(var l in UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include,FindObjectsSortMode.None))audio.Add($"Listener {PathOf(l.transform)} enabled={l.enabled} active={l.gameObject.activeInHierarchy}");
  File.WriteAllLines(Root+"audio-v65-static.txt",audio);
 }
}
