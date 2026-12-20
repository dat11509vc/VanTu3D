using UnityEngine;
using UnityEngine.UI;
using VanTu.UX00R02B;
public class SLChoice:MonoBehaviour {
 public MeshFilter[] shells;public Mesh[] closed,opened;public GameObject liner;
 public Renderer[] receivers;public int[] materialIndex;public Texture2D[] dark,lit,accent; public Light practical;
 public int Mode{get;private set;} public bool Opened=>Mode!=0; RectTransform control;Text label;UXApp app;
 public void Select(int mode){if(mode<0||mode>2)throw new System.ArgumentOutOfRangeException(nameof(mode));bool value=mode!=0;
  Mode=mode;practical.enabled=mode==2;for(int i=0;i<shells.Length;i++)shells[i].sharedMesh=value?opened[i]:closed[i];
  liner.SetActive(value);var block=new MaterialPropertyBlock();for(int i=0;i<receivers.Length;i++){block.Clear();receivers[i].GetPropertyBlock(block,materialIndex[i]);block.SetTexture("_Transfer",mode==2?accent[i]:(value?lit[i]:dark[i]));receivers[i].SetPropertyBlock(block,materialIndex[i]);}
  if(label)label.text=new[]{"A   →   B","B   →   C","C   →   A"}[mode];
 }
 void Start(){
  app=FindAnyObjectByType<UXApp>();var o=new GameObject("Side light comparison",typeof(RectTransform),typeof(Image),typeof(Button));control=o.GetComponent<RectTransform>();control.SetParent(app.Hud.Root,false);control.anchorMin=control.anchorMax=Vector2.zero;control.pivot=new Vector2(.5f,1);
  var bg=o.GetComponent<Image>();bg.color=new Color(.12f,.20f,.17f,.92f);var b=o.GetComponent<Button>();b.targetGraphic=bg;b.onClick.AddListener(()=>Select((Mode+1)%3));
  var caption=new GameObject("State",typeof(RectTransform),typeof(Text));caption.transform.SetParent(control,false);label=caption.GetComponent<Text>();label.font=app.UIFont;label.raycastTarget=false;label.color=Color.white;label.alignment=TextAnchor.MiddleCenter;
  label.rectTransform.anchorMin=Vector2.zero;label.rectTransform.anchorMax=Vector2.one;label.rectTransform.offsetMin=label.rectTransform.offsetMax=Vector2.zero;Select(0);
 }
 void LateUpdate(){if(!control)return;bool show=app.Prefs.hud&&!app.SettingsOpen;control.gameObject.SetActive(show);if(show){float s=app.Scale;control.sizeDelta=new Vector2(92,46)*s;control.anchoredPosition=new Vector2(app.Usable.center.x,app.Usable.yMax-(app.Usable.width<350*s?52*s:0));label.fontSize=Mathf.RoundToInt(15*s);}}
}