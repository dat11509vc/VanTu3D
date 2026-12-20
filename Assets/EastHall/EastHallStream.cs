using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// The main scene owns collision and the far silhouette. The additive scene owns the mobile authored surfaces only.
public sealed class EastHallStream : MonoBehaviour {
    public const string DetailScene="D2Craft";
    public Transform observer;
    public Renderer[] proxy;
    public LODGroup display;
    public int loads {get; private set;}
    public int releases {get; private set;}
    public bool Bound {get; private set;}
    public float Distance {get; private set;}
    AsyncOperation pending;
    bool cleaning,quitting,failed;
    float retryTime;
    public static float PlanDistance(Vector3 point){
        float x=Mathf.Max(0,Mathf.Max(43-point.x,point.x-67)),z=Mathf.Max(0,Mathf.Max(-32-point.z,point.z+17));
        return Mathf.Sqrt(x*x+z*z);
    }
    void Update(){
        if(!observer)return;
        Distance=PlanDistance(observer.position);
        if(pending!=null){
            if(!pending.isDone)return;
            pending=null;
            if(cleaning){cleaning=false;pending=Resources.UnloadUnusedAssets();return;}
        }
        var scene=SceneManager.GetSceneByName(DetailScene);
        if(scene.isLoaded){
            if(Distance>=46){RestoreProxy();pending=SceneManager.UnloadSceneAsync(scene);cleaning=true;releases++;return;}
            if(!Bound){
                var roots=scene.GetRootGameObjects();
                bool hasAltar=roots.Length==2 && roots[0].name=="A1-03 | mobile to MP1" &&
                    roots[1].name=="D2 | Địa Tạng altar";
                if(roots.Length!=1 && !hasAltar){Debug.LogError("Unexpected deputy hall contents");return;}
                var detailed=roots[0].GetComponentsInChildren<MeshRenderer>(true);
                if(detailed.Length==0){Debug.LogError("Deputy hall has no renderers");return;}
                // The authored frame stays invisible until the LOD group can choose a complete level.
                display.SetLODs(new[]{new LOD(.215f,detailed),new LOD(.0001f,proxy)});
                display.localReferencePoint=new Vector3(55,4.5f,-24.5f);
                display.size=8;display.enabled=true;roots[0].SetActive(true);Bound=true;
            }
        }else if(Distance<=35 && Time.unscaledTime>=retryTime){
            if(!Application.CanStreamedLevelBeLoaded(DetailScene)){
                if(!failed)Debug.LogError("Missing deputy hall scene; retaining proxy.");failed=true;retryTime=Time.unscaledTime+10;return;
            }
            pending=SceneManager.LoadSceneAsync(DetailScene,LoadSceneMode.Additive);
            loads++;retryTime=Time.unscaledTime+1;
        }
    }
    void RestoreProxy(){
        if(display){display.enabled=false;display.SetLODs(Array.Empty<LOD>());}
        if(proxy!=null)foreach(var r in proxy)if(r)r.enabled=true;
        var s=SceneManager.GetSceneByName(DetailScene);
        if(s.isLoaded)foreach(var root in s.GetRootGameObjects())root.SetActive(false);
        Bound=false;
    }
    void OnApplicationQuit(){quitting=true;}
    void OnDisable(){
        if(!Application.isPlaying||quitting)return;
        RestoreProxy();var s=SceneManager.GetSceneByName(DetailScene);
        if(s.isLoaded && !cleaning){pending=SceneManager.UnloadSceneAsync(s);cleaning=true;}
        else if(pending!=null&&!pending.isDone&&!cleaning){pending.completed+=_=>{
            if(this && isActiveAndEnabled)return;
            var late=SceneManager.GetSceneByName(DetailScene);
            if(Application.isPlaying && late.isLoaded && SceneManager.sceneCount>1)SceneManager.UnloadSceneAsync(late);
        };}
    }
}

