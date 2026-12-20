using UnityEngine;
using UnityEngine.UI;
using VanTu.UX00R02B;
public sealed class HallLightSwitch:MonoBehaviour {
    public Renderer[] gauge;
    public Material native, measured;
    public Light sideLight;
    public int mode;
    UXApp app; RectTransform button; Text label;
    public void Select(int index){
        if(index<0||index>2)throw new System.ArgumentOutOfRangeException(nameof(index));
        mode=index;foreach(var r in gauge)r.sharedMaterial=index==0?native:measured;sideLight.enabled=index==2;
        if(label)label.text=new[]{"A   →   B","B   →   C","C   →   A"}[mode];
    }
    void Start(){
        app=FindAnyObjectByType<UXApp>();
        var o=new GameObject("Lighting comparison",typeof(RectTransform),typeof(Image),typeof(Button));
        button=o.GetComponent<RectTransform>();button.SetParent(app.Hud.Root,false);button.anchorMin=button.anchorMax=Vector2.zero;button.pivot=new(.5f,1);
        var bg=o.GetComponent<Image>();bg.color=new Color(.12f,.18f,.15f,.92f);var b=o.GetComponent<Button>();b.targetGraphic=bg;b.onClick.AddListener(()=>Select((mode+1)%3));
        var text=new GameObject("State",typeof(RectTransform),typeof(Text));text.transform.SetParent(button,false);
        label=text.GetComponent<Text>();label.font=app.UIFont;label.color=new Color(.96f,.92f,.80f);label.alignment=TextAnchor.MiddleCenter;label.raycastTarget=false;
        var rt=text.GetComponent<RectTransform>();rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMax=rt.offsetMin=Vector2.zero;Select(mode);LateUpdate();
    }
    void LateUpdate(){
        if(!button)return;var pos=app.actor.transform.position;
        bool active=app.Prefs.hud&&!app.SettingsOpen&&Mathf.Abs(pos.x)<24&&pos.z>-10&&pos.z<51;
        button.gameObject.SetActive(active);if(!active)return;
        float s=app.Scale;button.sizeDelta=new Vector2(92,46)*s;button.anchoredPosition=new Vector2(app.Usable.center.x,app.Usable.yMax-(app.Usable.width<350*s?52*s:0));
        label.fontSize=Mathf.RoundToInt(15*s);
    }
}
