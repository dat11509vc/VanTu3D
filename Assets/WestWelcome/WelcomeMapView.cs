using UnityEngine;
using UnityEngine.Rendering;
using VanTu.UX00R02B;

// Hide the avatar only for the player's draw of the physical map, then restore
// its prior visibility so the follow camera remains the owner of zoom/clearance.
public sealed class WelcomeMapView : MonoBehaviour {
 public UXApp app;
 Renderer[] avatar; bool[] prior; bool applied;
 static readonly Vector3[] Landmarks={
  new(-55.48f,2.18f,26.4f-148),new(-55.48f,2.13f,26.86f-148),
  new(-55.59f,2.33f,25.92f-148)};
 void OnEnable(){
  avatar=app.actor.GetComponentsInChildren<Renderer>(true);prior=new bool[avatar.Length];
  RenderPipelineManager.beginCameraRendering+=Begin;RenderPipelineManager.endCameraRendering+=End;
 }
 void OnDisable(){RenderPipelineManager.beginCameraRendering-=Begin;RenderPipelineManager.endCameraRendering-=End;Restore();}
 void Begin(ScriptableRenderContext context,Camera cam){
  if(applied||cam!=app.view||!app.Ready)return;
  var p=app.actor.transform.position;float y=p.z+148;
  if(p.x< -55.20f||p.x> -52.6f||y<24.8f||y>27.7f||Mathf.Abs(p.y-.475f)>.2f)return;
  var center=cam.WorldToViewportPoint(Landmarks[0]);if(center.z<=0||center.x<.09f||center.x>.91f||center.y<.08f||center.y>.92f)return;
  foreach(var mark in Landmarks){
   var line=mark-cam.transform.position;var ray=new Ray(cam.transform.position,line.normalized);
   foreach(var ren in avatar){
    // The cached inventory includes inactive v62 bodies/hair/outfits. Their
    // retained bounds must not hide the avatar that is actually being drawn.
    if(!ren||!ren.gameObject.activeInHierarchy||!ren.enabled||ren.forceRenderingOff||!ren.bounds.IntersectRay(ray,out var hit)||hit>=line.magnitude)continue;
    for(int i=0;i<avatar.Length;i++){var rr=avatar[i];if(rr){prior[i]=rr.forceRenderingOff;rr.forceRenderingOff=true;}}
    applied=true;return;
   }
  }
 }
 void End(ScriptableRenderContext context,Camera cam){if(cam==app.view)Restore();}
 void Restore(){if(!applied)return;for(int i=0;i<avatar.Length;i++)if(avatar[i])avatar[i].forceRenderingOff=prior[i];applied=false;}
}
