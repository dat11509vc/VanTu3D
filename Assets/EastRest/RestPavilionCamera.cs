using UnityEngine;
using UnityEngine.Rendering;
using VanTu.MP1;
using VanTu.UX00R02B;

// All volumes are local to REST_E. Resolve after the established site camera.
[DefaultExecutionOrder(950)]
public sealed class RestPavilionCamera : MonoBehaviour {
 public UXApp app;
 public Bounds[] volumes;
 [Min(0)] public float closeCutawayDistance;
 public bool Cutaway {get;private set;}
 public float Length {get;private set;}
 Bounds region;
 R32ViewSettings settings;
 Renderer[] avatar;
 Transform cutawayAvatar;
 bool[] saved;
 bool drawing,returning;
 float previous;
 void Awake(){
  settings=app.actor.GetComponent<R32ViewSettings>();region=volumes[0];
  foreach(var box in volumes)region.Encapsulate(box);
  avatar=app.actor.GetComponentsInChildren<Renderer>(true);saved=new bool[avatar.Length];
 }
 void OnEnable(){RenderPipelineManager.beginCameraRendering+=Begin;RenderPipelineManager.endCameraRendering+=End;}
 void OnDisable(){RenderPipelineManager.beginCameraRendering-=Begin;RenderPipelineManager.endCameraRendering-=End;Restore();returning=false;Cutaway=false;}
 void LateUpdate(){if(app.Ready&&app.isActiveAndEnabled&&!app.ExplorationOpen)Resolve(Mathf.Min(Time.unscaledDeltaTime,.05f));}
 public void Resolve(float dt){
  var cam=app.view;var orbit=app.Follow;
  var pivot=orbit.Pivot;
  var offset=cam.transform.position-pivot;float granted=offset.magnitude;
  Cutaway=false;Length=granted;
  if(granted<.001f||region.SqrDistance(pivot)>(granted+.5f)*(granted+.5f)){returning=false;return;}
  var back=offset/granted;var ray=new Ray(pivot,back);
  float half=cam.nearClipPlane*Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad);
  float pad=.024f+Mathf.Sqrt(cam.nearClipPlane*cam.nearClipPlane+half*half*(1+cam.aspect*cam.aspect));
  foreach(var source in volumes){
   var box=source;box.Expand(pad*2);
   if(box.Contains(pivot)){Length=0;break;}
   if(box.IntersectRay(ray,out float hit)&&hit<Length)Length=Mathf.Max(0,hit-.01f);
  }
  if(returning)Length=Mathf.Min(Length,previous+settings.boomSpeed*dt);
  returning=Length<granted-.001f;previous=Length;
  if(returning)cam.transform.position=pivot+back*Length;
  bool inside=region.SqrDistance(app.actor.transform.position)<.5f;
  float viewWidth=2*Mathf.Max(.01f,Length)*Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad)*cam.aspect;
  Cutaway=inside&&Length+.08f<orbit.ActualDistance&&
   (2*app.actor.radius>viewWidth*.62f||Length<closeCutawayDistance);
 }
 void Begin(ScriptableRenderContext ctx,Camera cam){
  if(!Cutaway||drawing||cam!=app.view)return;
  if(closeCutawayDistance>0){
   var current=app.actor.GetComponentInChildren<VisitorAppearance>();
   var root=current?current.transform:app.actor.transform;
   if(cutawayAvatar!=root){
    cutawayAvatar=root;avatar=root.GetComponentsInChildren<Renderer>(true);saved=new bool[avatar.Length];
   }
  }
  for(int i=0;i<avatar.Length;i++)if(avatar[i]){saved[i]=avatar[i].forceRenderingOff;avatar[i].forceRenderingOff=true;}drawing=true;
 }
 void End(ScriptableRenderContext ctx,Camera cam){if(cam==app.view)Restore();}
 void Restore(){if(!drawing)return;for(int i=0;i<avatar.Length;i++)if(avatar[i])avatar[i].forceRenderingOff=saved[i];drawing=false;}
}
