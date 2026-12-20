using UnityEngine;
using UnityEngine.UI;
using VanTu.UX00R02B;
public sealed class TerraceChoice : MonoBehaviour {
 public MeshFilter[] receivers;public Mesh[] originals,retained;public GameObject skin,edge;public int Mode{get;private set;}
 public Transform eye;public Light daylight;public MeshRenderer[] additions;public bool Occluded{get;private set;}
 // The plaster side walls and the closed back wall enclose this cross-section above the solid plinth.
 // The shadow of each bound on the site datum must fit too. A camera beside, behind or above the hall keeps the mesh.
 static bool InsideSection(Vector3 eye,Vector3 target){
  const float plane=25.26f; // site y=173.26, inside the two closed side walls
  float t=(plane-eye.z)/(target.z-eye.z);
  if(t<=0||t>=1)return false;var q=Vector3.LerpUnclamped(eye,target,t);
  return Mathf.Abs(q.x)<23.77f&&q.y>.02f&&q.y<12.57f;
 }
 static bool Behind(Vector3 eye,Vector3 ray,float minX,float maxX,float minZ,float maxZ,float lo,float hi){
  for(int i=0;i<8;i++){
   var p=new Vector3((i&1)==0?minX:maxX,(i&2)==0?lo:hi,(i&4)==0?minZ:maxZ);
   if(!InsideSection(eye,p)||!InsideSection(eye,p+ray*((-.02f-p.y)/ray.y)))return false;
  }
  return true;
 }
 public void Inspect(){
  if(!eye||!daylight||additions==null)return;var p=eye.position;var d=daylight.transform.forward;
  bool hide=p.z<25.23f&&d.y<-.5f&&d.z>.25f
       &&Behind(p,d,-24.26f,24.26f,49.714f,50.08f,3.61f,12.05f)
       &&Behind(p,d,-27.88f,27.88f,51.42f,51.88f,3.60f,4.72f)
       &&Behind(p,d,-27.88f,-27.42f,48.82f,51.88f,3.60f,4.72f)
       &&Behind(p,d,27.42f,27.88f,48.82f,51.88f,3.60f,4.72f);
  if(hide==Occluded)return;Occluded=hide;foreach(var mr in additions)mr.enabled=!hide;
 }
 UXApp app;RectTransform control;Text caption;
 public void Select(int mode){Mode=mode;for(int i=0;i<receivers.Length;i++)receivers[i].sharedMesh=mode==0?originals[i]:retained[i];skin.SetActive(mode!=0);edge.SetActive(mode==2);Physics.SyncTransforms();if(caption)caption.text=new[]{"v17　›","RT1 · B　›","RT1 · C　›"}[mode];}
 public static bool InCourt(Vector3 pos)=>Mathf.Abs(pos.x)<35&&pos.z+148>201.2f&&pos.z+148<227.4f;
 public bool Next(Vector3 pos){if(!InCourt(pos))return false;Select((Mode+1)%3);return true;}
 System.Collections.IEnumerator Start(){
  app=FindAnyObjectByType<UXApp>();while(!app.Ready)yield return null;app.Follow.Yaw=180;app.Follow.Pitch=-9;var o=new GameObject("Rear terrace comparison",typeof(RectTransform),typeof(Image),typeof(Button));control=o.GetComponent<RectTransform>();control.SetParent(app.Hud.Root,false);control.anchorMin=control.anchorMax=Vector2.zero;control.pivot=new(.5f,1);
  var bg=o.GetComponent<Image>();bg.color=new(.14f,.20f,.17f,.90f);var b=o.GetComponent<Button>();b.targetGraphic=bg;b.onClick.AddListener(()=>Next(app.actor.transform.position));
  var t=new GameObject("Mode",typeof(RectTransform),typeof(Text));t.transform.SetParent(control,false);caption=t.GetComponent<Text>();caption.raycastTarget=false;caption.color=Color.white;caption.font=app.UIFont;caption.alignment=TextAnchor.MiddleCenter;caption.rectTransform.anchorMin=Vector2.zero;caption.rectTransform.anchorMax=Vector2.one;caption.rectTransform.offsetMin=caption.rectTransform.offsetMax=Vector2.zero;Select(2);
 }
 void LateUpdate(){Inspect();if(!control)return;bool show=app.Prefs.hud&&!app.SettingsOpen&&InCourt(app.actor.transform.position);control.gameObject.SetActive(show);if(show){float s=app.Scale;control.sizeDelta=new Vector2(108,46)*s;control.anchoredPosition=new Vector2(app.Usable.center.x,app.Usable.yMax-(app.Usable.width<360*s?52*s:0));caption.fontSize=Mathf.RoundToInt(14*s);}}
}
