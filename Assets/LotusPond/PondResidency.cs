using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
public sealed class PondResidency : MonoBehaviour {
    public const string Addon="LotusDetail";
    public Transform observer;
    public bool animateLotus;
    static readonly int LotusWind = Shader.PropertyToID("_VT_LotusWind");
    public MeshRenderer[] distant; public MeshRenderer[] reflected;
    public int loads {get;private set;} public int releases {get;private set;}
    public bool Bound=>close!=null;
    MeshRenderer[] close;AsyncOperation operation;bool clean,quitting;float retry;
    void OnEnable(){if(animateLotus)Shader.SetGlobalFloat(LotusWind,1);}
    public void Evaluate(Vector3 eye){
        for(int i=0;i<reflected.Length;i++)reflected[i].enabled=distant[i].bounds.SqrDistance(eye)<46*46;
        if(close==null)return;
        for(int i=0;i<distant.Length;i++){
            float d=distant[i].bounds.SqrDistance(eye);bool use=d<(close[i].enabled?16*16:12*12);
            close[i].enabled=use;distant[i].enabled=!use;
        }
    }
    void Restore(){foreach(var r in distant)if(r)r.enabled=true;if(close!=null)foreach(var r in close)if(r)r.enabled=false;close=null;}
    void Update(){
        if(!observer||quitting)return;
        if(operation!=null){if(!operation.isDone)return;operation=null;if(clean){clean=false;operation=Resources.UnloadUnusedAssets();return;}}
        Evaluate(observer.position);float min=float.MaxValue;foreach(var r in distant)min=Mathf.Min(min,r.bounds.SqrDistance(observer.position));
        var scene=SceneManager.GetSceneByName(Addon);
        if(scene.isLoaded){
            if(min>40*40){Restore();operation=SceneManager.UnloadSceneAsync(scene);clean=true;releases++;return;}
            if(close==null){
                var detail=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>(true)).ToDictionary(r=>r.name);
                if(distant.Any(r=>!detail.ContainsKey(r.name))){Debug.LogError("Incomplete lotus detail scene");enabled=false;return;}
                close=distant.Select(r=>detail[r.name]).ToArray();Evaluate(observer.position);
            }

        }else if(min<22*22&&Time.unscaledTime>=retry){
            retry=Time.unscaledTime+2;
            if(Application.CanStreamedLevelBeLoaded(Addon)){operation=SceneManager.LoadSceneAsync(Addon,LoadSceneMode.Additive);loads++;}
            else Debug.LogError("Lotus detail scene is missing");
        }
    }
    void OnApplicationQuit(){quitting=true;}
    void OnDisable(){if(animateLotus)Shader.SetGlobalFloat(LotusWind,0);if(!quitting&&distant!=null){Restore();if(reflected!=null)foreach(var renderer in reflected)if(renderer)renderer.enabled=false;}}
}
