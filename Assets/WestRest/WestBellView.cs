using UnityEngine;
using UnityEngine.Rendering;
using VanTu.UX00R02B;

// Use the existing Observe action at the two seats and south terrace.
// Only the player's render of a deliberately framed bell may omit the avatar.
public sealed class WestBellView : MonoBehaviour {
 public UXApp app;
 public RestPavilionCamera pavilion;
 public Renderer bronze;
 Renderer[] body;
 bool[] previous;
 bool drawing;
 void OnEnable(){
  body=app.actor.GetComponentsInChildren<Renderer>(true);previous=new bool[body.Length];
  RenderPipelineManager.beginCameraRendering+=Begin;RenderPipelineManager.endCameraRendering+=End;
 }
 void OnDisable(){RenderPipelineManager.beginCameraRendering-=Begin;RenderPipelineManager.endCameraRendering-=End;Restore();}
 void Begin(ScriptableRenderContext ctx,Camera cam){
  if(cam!=app.view||drawing||!app.Ready||!app.Observe||app.SettingsOpen||pavilion.Cutaway||app.Motor.Velocity.sqrMagnitude>.0144f)return;
  var pos=app.actor.transform.position;float y=pos.z+148;
  if(Mathf.Abs(pos.y-.485f)>.10f)return;
  bool atSeats=y>=147.35f&&y<=148.50f&&((pos.x>=-65.55f&&pos.x<=-61.45f)||(pos.x>=-60.55f&&pos.x<=-56.45f));
  bool atTerrace=y>=139.15f&&y<=141.65f&&pos.x>=-59.1f&&pos.x<=-57.2f;
  if(!atSeats&&!atTerrace)return;
  var bounds=bronze.bounds;var target=cam.WorldToViewportPoint(bounds.center);
  if(target.z<=0||target.x<.30f||target.x>.70f||target.y<.24f||target.y>.80f)return;
  foreach(var renderer in body){
   if(!renderer.enabled||renderer.forceRenderingOff)continue;
   for(int i=-1;i<=1;i++){
    var landmark=bounds.center+Vector3.up*(i*.76f*bounds.extents.y);var direction=landmark-cam.transform.position;
    if(!renderer.bounds.IntersectRay(new Ray(cam.transform.position,direction.normalized),out var t)||t>=direction.magnitude)continue;
    for(int j=0;j<body.Length;j++){previous[j]=body[j].forceRenderingOff;body[j].forceRenderingOff=true;}
    drawing=true;return;
   }
  }
 }
 void End(ScriptableRenderContext ctx,Camera cam){if(cam==app.view)Restore();}
 void Restore(){if(!drawing)return;for(int j=0;j<body.Length;j++)if(body[j])body[j].forceRenderingOff=previous[j];drawing=false;}
}
