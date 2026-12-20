using UnityEngine;
using UnityEngine.UI;
using VanTu.UX00R02B;
public sealed class CBChoice:MonoBehaviour {
 public GameObject referenceFloor,referenceGauge,proposal;
 public MeshFilter[] shells;public Mesh[] original,retained;
 public bool Active{get;private set;}RectTransform control;Text label;UXApp app;
 public void Select(bool on){Active=on;referenceFloor.SetActive(!on);referenceGauge.SetActive(!on);proposal.SetActive(on);
  for(int i=0;i<shells.Length;i++)shells[i].sharedMesh=on?retained[i]:original[i];Physics.SyncTransforms();if(label)label.text=on?"CB1   →   SB1":"SB1   →   CB1";}
 void Start(){app=FindAnyObjectByType<UXApp>();var o=new GameObject("Central bay comparison",typeof(RectTransform),typeof(Image),typeof(Button));control=o.GetComponent<RectTransform>();control.SetParent(app.Hud.Root,false);control.anchorMin=control.anchorMax=Vector2.zero;control.pivot=new Vector2(.5f,1);
  var bg=o.GetComponent<Image>();bg.color=new Color(.13f,.20f,.17f,.92f);var btn=o.GetComponent<Button>();btn.targetGraphic=bg;btn.onClick.AddListener(()=>Select(!Active));
  var text=new GameObject("State",typeof(RectTransform),typeof(Text));text.transform.SetParent(control,false);label=text.GetComponent<Text>();label.font=app.UIFont;label.color=Color.white;label.alignment=TextAnchor.MiddleCenter;label.raycastTarget=false;label.rectTransform.anchorMin=Vector2.zero;label.rectTransform.anchorMax=Vector2.one;label.rectTransform.offsetMin=label.rectTransform.offsetMax=Vector2.zero;Select(true);}
 void LateUpdate(){if(!control)return;bool see=app.Prefs.hud&&!app.SettingsOpen;control.gameObject.SetActive(see);if(see){float s=app.Scale;control.sizeDelta=new Vector2(116,46)*s;control.anchoredPosition=new Vector2(app.Usable.center.x,app.Usable.yMax-(app.Usable.width<350*s?52*s:0));label.fontSize=Mathf.RoundToInt(15*s);}}
}