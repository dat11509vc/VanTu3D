using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using UnityEngine;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using UnityEditor;using UnityEditor.SceneManagement;using VanTu.UX00R02B;
public static partial class MP1LoadReview {
 public static void ShadowRun(){if(File.Exists(Root+"current-shadow-frames.csv"))throw new Exception("Preserve shadow measurements");EditorSceneManager.OpenScene("Assets/NorthPorchStudy/MP1Visit.unity");SessionState.SetBool(Key+".shadow",true);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static IEnumerator ShadowGo(UXApp app){
  for(int k=0;k<30;k++)yield return null;FreezeReviewInput(app);var c=app.view;foreach(var cam in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))if(cam!=c)cam.enabled=false;foreach(var ren in app.actor.GetComponentsInChildren<Renderer>())ren.enabled=false;
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
  var frames=new List<string>{"station,aspect,mode,sample,draw_calls,setpass,triangles"};var shots=new List<string>{"station,aspect,mode,sha256,baseline_exact"};var inventory=new List<string>{"station,light,type,enabled,intensity,range,shadows,x,y,z"};
  int done=0;Action<ScriptableRenderContext,Camera> callback=(ctx,cam)=>{if(cam==c)done++;};RenderPipelineManager.endCameraRendering+=callback;
  try{foreach(var(id,eye,aim)in new(string,Vector3,Vector3)[]{("gate",new(0,1.65f,-130),new(0,13,34)),("porch",new(-24,5.265f,20.5f),new(1,9.7f,21.5f)),("north",new(0,1.65f,65),new(0,10,34))}){
   app.actor.enabled=false;app.actor.transform.position=eye-new Vector3(0,1.65f,0);app.actor.enabled=true;c.transform.position=eye;c.transform.LookAt(aim);
   foreach(bool portrait in new[]{false,true}){
    int w=portrait?540:960,h=portrait?960:540;c.aspect=(float)w/h;c.fieldOfView=portrait?58:55;var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.Default,RenderTextureReadWrite.Default,2);var resolved=RenderTexture.GetTemporary(w,h,0,rt.format);var image=new Texture2D(w,h,TextureFormat.RGB24,false);c.targetTexture=rt;c.enabled=true;
    int start=done;while(done-start<180)yield return null;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();while(stone&&stone.Busy)yield return null;
    var lights=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None);var old=lights.Select(l=>l.shadows).ToArray();if(!portrait)for(int k=0;k<lights.Length;k++){var l=lights[k];var p=l.transform.position;inventory.Add(FormattableString.Invariant($"{id},{Q(l.name)},{l.type},{l.enabled},{l.intensity},{l.range},{old[k]},{p.x},{p.y},{p.z}"));}File.WriteAllLines(Root+"current-shadow-lights.csv",inventory);
    string baseline=null;
    try{foreach(string mode in new[]{"baseline","no-main-shadow","no-additional-shadow","restored"}){
     for(int k=0;k<lights.Length;k++)lights[k].shadows=((mode=="no-main-shadow"&&lights[k].type==LightType.Directional)||(mode=="no-additional-shadow"&&lights[k].type!=LightType.Directional))?LightShadows.None:old[k];
     start=done;while(done-start<12)yield return null;for(int sample=0;sample<20;sample++){int last=done;while(done==last)yield return null;frames.Add($"{id},{(portrait?"P":"L")},{mode},{sample},{UnityStats.drawCalls},{UnityStats.setPassCalls},{UnityStats.triangles}");}File.WriteAllLines(Root+"current-shadow-frames.csv",frames);
     Graphics.Blit(rt,resolved);var previous=RenderTexture.active;RenderTexture.active=resolved;image.ReadPixels(new Rect(0,0,w,h),0,0);image.Apply();RenderTexture.active=previous;using var sha=System.Security.Cryptography.SHA256.Create();string hash=BitConverter.ToString(sha.ComputeHash(image.GetRawTextureData<byte>().ToArray())).Replace("-","");if(mode=="baseline")baseline=hash;
     if(mode=="baseline"||(mode!="restored"&&hash!=baseline))File.WriteAllBytes(Root+"current-shadow-"+id+(portrait?"-P":"-L")+"-"+mode+".png",image.EncodeToPNG());shots.Add($"{id},{(portrait?"P":"L")},{mode},{hash},{hash==baseline}");File.WriteAllLines(Root+"current-shadow-images.csv",shots);if(mode=="restored"&&hash!=baseline)throw new Exception("Shadow restore differs "+id);
    }}finally{for(int k=0;k<lights.Length;k++)lights[k].shadows=old[k];c.enabled=false;c.targetTexture=null;UnityEngine.Object.Destroy(image);RenderTexture.ReleaseTemporary(resolved);RenderTexture.ReleaseTemporary(rt);}
   }
  }}finally{RenderPipelineManager.endCameraRendering-=callback;ShaderUtil.allowAsyncCompilation=async;}
  for(int k=0;k<8;k++)yield return null;
 }
}
