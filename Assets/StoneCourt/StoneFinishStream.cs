using System;
using UnityEngine;
[DefaultExecutionOrder(250)]
public sealed class StoneFinishStream : MonoBehaviour {
    [Serializable] public class Surface {
        public MeshRenderer target;
        public Material[] low;
        public int[] highIndices;
        [NonSerialized] public Material[] high;
    }
    public Transform eye;
    public Surface[] surfaces;
    public bool Detailed=>palette;
    public bool Busy=>request!=null||release!=null;
    public int loads {get;private set;} public int drops {get;private set;}
    ResourceRequest request;
    AsyncOperation release;
    StonePalette palette;
    bool failed,quitting;
    public float Distance(Vector3 point){
        float best=float.MaxValue;foreach(var surface in surfaces)best=Mathf.Min(best,surface.target.bounds.SqrDistance(point));return Mathf.Sqrt(best);
    }
    Transform initialActor;Transform initialEye;float warmUntil;
    void Start(){var app=FindAnyObjectByType<VanTu.UX00R02B.UXApp>();if(app){initialActor=app.actor.transform;initialEye=app.view.transform;}warmUntil=Time.unscaledTime+2;}
    void LateUpdate(){
        if(!eye||failed||quitting)return;
        if(release!=null){if(!release.isDone)return;release=null;}
        Vector3 pos=eye.position;
        if(initialActor&&eye==initialEye&&Time.unscaledTime<warmUntil&&(pos-initialActor.position).sqrMagnitude>30*30)pos=initialActor.position;
        float gap=Distance(pos);
        if(request!=null){
            if(!request.isDone)return;
            palette=request.asset as StonePalette;request=null;
            if(!palette){failed=true;Debug.LogError("Missing stone finish library");return;}
            if(gap>30){Clear();return;}
            foreach(var s in surfaces){
                var set=new Material[s.highIndices.Length];for(int i=0;i<set.Length;i++)set[i]=palette.finishes[s.highIndices[i]];
                s.high=set;s.target.sharedMaterials=set;
            }
            loads++;return;
        }
        if(palette){if(gap>30)Clear();}
        else if(gap<17)request=Resources.LoadAsync<StonePalette>("StoneCourtDetail");
    }
    void Clear(){
        foreach(var s in surfaces){if(s.target)s.target.sharedMaterials=s.low;s.high=null;}
        if(palette){Resources.UnloadAsset(palette);palette=null;drops++;}
        release=Resources.UnloadUnusedAssets();
    }
    void OnDisable(){
        if(quitting||!Application.isPlaying||surfaces==null)return;
        if(request!=null){var pending=request;request=null;pending.completed+=_=>{if(!quitting&&this&&!isActiveAndEnabled&&pending.asset)Resources.UnloadUnusedAssets();};}
        if(palette)Clear();
    }
    void OnApplicationQuit(){quitting=true;}
}
