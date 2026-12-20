using UnityEngine;
using UnityEngine.UI;
using VanTu.UX00R02B;

public sealed class RearGardenChoice : MonoBehaviour {
    public GameObject house,garden;
    public int Mode{get;private set;}=0;
    UXApp app;RectTransform control;Text label;
    public static bool AtCourt(Vector3 p)=>Mathf.Abs(p.x)<=14.8f && p.z>=62.4f && p.z<=67.6f;
    public bool Advance(Vector3 position){if(!AtCourt(position))return false;SetMode((Mode+1)%4);return true;}
    public void SetMode(int mode){
        Mode=mode;house.SetActive(mode==0||mode==1);garden.SetActive(mode==0||mode==3);Physics.SyncTransforms();
        if(label)label.text=new[]{"HC1 + NT1   ›","NT1   ›","MP1 · L   ›","HC1   ›"}[Mode];
    }
    void Start(){
        app=FindAnyObjectByType<UXApp>();var obj=new GameObject("Rear court comparison",typeof(RectTransform),typeof(Image),typeof(Button));
        control=obj.GetComponent<RectTransform>();control.SetParent(app.Hud.Root,false);control.anchorMin=control.anchorMax=Vector2.zero;control.pivot=new Vector2(.5f,1);
        var bg=obj.GetComponent<Image>();bg.color=new Color(.12f,.20f,.16f,.90f);var b=obj.GetComponent<Button>();b.targetGraphic=bg;b.onClick.AddListener(()=>Advance(app.actor.transform.position));
        var caption=new GameObject("Mode",typeof(RectTransform),typeof(Text));caption.transform.SetParent(control,false);label=caption.GetComponent<Text>();label.raycastTarget=false;label.color=Color.white;label.font=app.UIFont;label.alignment=TextAnchor.MiddleCenter;
        var rect=caption.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;SetMode(0);
    }
    void LateUpdate(){
        if(!control)return;bool show=app.Prefs.hud&&!app.SettingsOpen&&AtCourt(app.actor.transform.position);control.gameObject.SetActive(show);if(!show)return;
        float scale=app.Scale;control.sizeDelta=new Vector2(122,46)*scale;control.anchoredPosition=new Vector2(app.Usable.center.x,app.Usable.yMax-(app.Usable.width<350*scale?52*scale:0));label.fontSize=Mathf.RoundToInt(14*scale);
    }
}