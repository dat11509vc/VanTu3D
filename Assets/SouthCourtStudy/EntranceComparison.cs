using UnityEngine;
using UnityEngine.UI;
using VanTu.UX00R02B;
public sealed class EntranceComparison:MonoBehaviour {
    public GameObject wings,alternativeGate;
    public Renderer[] originalGate;
    public Collider[] originalPiers;
    public int mode;
    UXApp app; RectTransform button;Text label;
    public void Select(int value){
        if(value<0||value>2)throw new System.ArgumentOutOfRangeException(nameof(value));
        mode=value;wings.SetActive(value!=0);alternativeGate.SetActive(value==2);
        foreach(var r in originalGate)r.enabled=value!=2;foreach(var c in originalPiers)c.enabled=value!=2;
        Physics.SyncTransforms();if(label)label.text=new[]{"A   →   B","B   →   C","C   →   A"}[value];
    }
    public bool SafeStation(Vector3 p){float y=p.z+148;return Mathf.Abs(p.x)<76 && ((y>=0&&y<14)||(y>26&&y<49));}
    public bool Next(Vector3 p){if(!SafeStation(p))return false;Select((mode+1)%3);return true;}
    void Start(){
        app=FindAnyObjectByType<UXApp>();
        var o=new GameObject("Entrance comparison",typeof(RectTransform),typeof(Image),typeof(Button));button=o.GetComponent<RectTransform>();
        button.SetParent(app.Hud.Root,false);button.anchorMin=button.anchorMax=Vector2.zero;button.pivot=new(.5f,1);var bg=o.GetComponent<Image>();bg.color=new Color(.13f,.20f,.16f,.93f);
        var b=o.GetComponent<Button>();b.targetGraphic=bg;b.onClick.AddListener(()=>Next(app.actor.transform.position));
        var l=new GameObject("State",typeof(RectTransform),typeof(Text));l.transform.SetParent(button,false);label=l.GetComponent<Text>();label.font=app.UIFont;label.alignment=TextAnchor.MiddleCenter;label.color=new Color(.96f,.93f,.81f);label.raycastTarget=false;var rt=l.GetComponent<RectTransform>();rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;Select(mode);LateUpdate();
    }
    void LateUpdate(){if(!button)return;bool on=app.Prefs.hud&&!app.SettingsOpen&&SafeStation(app.actor.transform.position);button.gameObject.SetActive(on);if(!on)return;float s=app.Scale;button.sizeDelta=new Vector2(92,46)*s;button.anchoredPosition=new Vector2(app.Usable.center.x,app.Usable.yMax-(app.Usable.width<350*s?52*s:0));label.fontSize=Mathf.RoundToInt(15*s);}
}
