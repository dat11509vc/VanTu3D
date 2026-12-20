using UnityEngine;
using UnityEngine.SceneManagement;
using System;
public sealed class WestBayStream:MonoBehaviour {
 public const string Detail="W1Frame";public Transform visitor;public Renderer[] distant;public LODGroup display;
 public bool Bound{get;private set;}public int Loads{get;private set;}public int Drops{get;private set;}
 AsyncOperation pending;bool clean,quitting,failed;
 public static float Gap(Vector3 p){float x=Mathf.Max(0,Mathf.Abs(p.x+48)-3f),z=Mathf.Max(0,Mathf.Abs(p.z+17.5f)-7.5f);return Mathf.Sqrt(x*x+z*z);}
 void Proxy(){if(display){display.enabled=false;display.SetLODs(Array.Empty<LOD>());}foreach(var r in distant)if(r)r.enabled=true;Bound=false;}
 void Drop(Scene scene){Proxy();foreach(var o in scene.GetRootGameObjects())o.SetActive(false);pending=SceneManager.UnloadSceneAsync(scene);clean=true;Drops++;}
 void Update(){
  if(!visitor||quitting||failed)return;
  if(pending!=null){if(!pending.isDone)return;pending=null;if(clean){clean=false;pending=Resources.UnloadUnusedAssets();return;}}
  var scene=SceneManager.GetSceneByName(Detail);float gap=Gap(visitor.position);
  if(scene.isLoaded){
   if(gap>65){Drop(scene);return;}
   if(!Bound){var roots=scene.GetRootGameObjects();if(roots.Length!=1){Debug.LogError("W1 detail root missing");Proxy();failed=true;return;}
    var near=roots[0].GetComponentsInChildren<MeshRenderer>(true);if(near.Length!=11){Debug.LogError("W1 missing a finish group");Proxy();failed=true;return;}
    display.SetLODs(new[]{new LOD(.135f,near),new LOD(0,distant)});display.localReferencePoint=new Vector3(-48,2.4f,-17.5f);display.size=8;display.enabled=true;roots[0].SetActive(true);Bound=true;
   }
  }else if(gap<48){if(!Application.CanStreamedLevelBeLoaded(Detail)){Debug.LogError("W1 detail scene not in build");failed=true;return;}pending=SceneManager.LoadSceneAsync(Detail,LoadSceneMode.Additive);Loads++;}
 }
 void OnApplicationQuit(){quitting=true;}
 void OnDisable(){
  if(!Application.isPlaying||quitting)return;Proxy();if(clean)return;
  var s=SceneManager.GetSceneByName(Detail);if(s.isLoaded&&SceneManager.sceneCount>1){Drop(s);return;}
  if(pending!=null&&!pending.isDone)pending.completed+=_=>{if(!Application.isPlaying||this&&isActiveAndEnabled)return;var late=SceneManager.GetSceneByName(Detail);if(late.isLoaded&&SceneManager.sceneCount>1)SceneManager.UnloadSceneAsync(late);};
 }
}
