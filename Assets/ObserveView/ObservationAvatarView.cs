using UnityEngine;
using UnityEngine.Rendering;
using VanTu.UX00R02B;

// Presentation only: the existing Observe button still owns input mode.
// Use enabled, leaving the camera-clearance owners' forceRenderingOff untouched.
// Visibility is scoped to the player camera render and restored afterwards.
public sealed class ObservationAvatarView : MonoBehaviour {
 public UXApp app;
 Renderer[] avatar;
 bool[] prior;
 bool applied;
 void OnEnable(){
  RenderPipelineManager.beginCameraRendering+=Begin;
  RenderPipelineManager.endCameraRendering+=End;
 }
 void OnDisable(){
  RenderPipelineManager.beginCameraRendering-=Begin;
  RenderPipelineManager.endCameraRendering-=End;
  Restore();
 }
 void Begin(ScriptableRenderContext context,Camera camera){
  if(applied||!app||!app.Ready||camera!=app.view||!app.Observe)return;
  if(avatar==null){avatar=app.actor.GetComponentsInChildren<Renderer>(true);prior=new bool[avatar.Length];}
  for(int i=0;i<avatar.Length;i++)if(avatar[i]){prior[i]=avatar[i].enabled;avatar[i].enabled=false;}
  applied=true;
 }
 void End(ScriptableRenderContext context,Camera camera){if(app&&camera==app.view)Restore();}
 void Restore(){
  if(!applied)return;
  for(int i=0;i<avatar.Length;i++)if(avatar[i])avatar[i].enabled=prior[i];
  applied=false;
 }
}
