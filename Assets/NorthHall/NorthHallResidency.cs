using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// Colliders and the distant exterior live in the main scene. Only the close visual kit streams.
public sealed class NorthHallResidency : MonoBehaviour {
 public const string DetailScene="NT1Close";
 public Transform visitor; public LODGroup group; public Renderer[] far;
 public bool Bound { get; private set; }
 public int Loads { get; private set; }
 public int Drops { get; private set; }
 AsyncOperation operation;bool releaseAssets,quitting,missing;
 static float Edge(Vector3 p){
  float x=Mathf.Max(0,Mathf.Abs(p.x)-13);float z=Mathf.Max(0,Mathf.Abs(p.z-80)-5);
  return Mathf.Sqrt(x*x+z*z);
 }
 void Bind(Scene scene){
  var root=scene.GetRootGameObjects()[0];
  var near=root.GetComponentsInChildren<MeshRenderer>(true);if(near.Length!=10)throw new InvalidOperationException("NT1 close renderer set");
  group.SetLODs(new[]{new LOD(.26f,near),new LOD(0,far)});group.localReferencePoint=new Vector3(0,5,80);group.size=10;group.enabled=true;root.SetActive(true);Bound=true;
 }
 void Proxy(){
  if(group){group.enabled=false;group.SetLODs(Array.Empty<LOD>());}foreach(var item in far)item.enabled=true;Bound=false;
 }
 void Unload(Scene scene){
  Proxy();foreach(var root in scene.GetRootGameObjects())root.SetActive(false);
  operation=SceneManager.UnloadSceneAsync(scene);releaseAssets=true;Drops++;
 }
 void Update(){
  if(!visitor||quitting)return;
  if(operation!=null){if(!operation.isDone)return;operation=null;if(releaseAssets){releaseAssets=false;operation=Resources.UnloadUnusedAssets();return;}}
  var s=SceneManager.GetSceneByName(DetailScene);float gap=Edge(visitor.position);
  if(s.isLoaded){
   if(gap>=54){Unload(s);return;}if(!Bound)Bind(s);
  }else if(gap<=43&&!missing){
   if(!Application.CanStreamedLevelBeLoaded(DetailScene)){missing=true;Debug.LogError("NT1 close scene missing");return;}
   operation=SceneManager.LoadSceneAsync(DetailScene,LoadSceneMode.Additive);Loads++;
  }
 }
 void OnApplicationQuit(){quitting=true;}
 void OnDisable(){
  if(!Application.isPlaying||quitting)return;
  Proxy();
  if(releaseAssets)return;
  var s=SceneManager.GetSceneByName(DetailScene);
  if(s.isLoaded&&sceneCountSafe()){Unload(s);return;}
  if(operation!=null&&!operation.isDone)operation.completed+=_=>{
   if(!Application.isPlaying||(this&&isActiveAndEnabled))return;
   var delayed=SceneManager.GetSceneByName(DetailScene);if(delayed.isLoaded&&sceneCountSafe())SceneManager.UnloadSceneAsync(delayed);
  };
 }
 static bool sceneCountSafe()=>SceneManager.sceneCount>1;
}
