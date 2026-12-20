using UnityEngine;
using UnityEngine.UI;
using VanTu.UX00R02B;

// Isolated review scene. All three sets of collision surfaces switch with their visuals.
public sealed class BellComparison : MonoBehaviour {
    public GameObject pavilion;
    public Renderer[] previousShell;
    public Collider[] previousContacts;
    public Renderer water;
    public Material blockWater,studyWater;
    public bool Detailed => pavilion.activeSelf;
    UXApp app;
    RectTransform control;
    Text label;
    public bool WithinStation(Vector3 p){
        return p.x>=-88 && p.x<=-37 && p.z>=-105 && p.z<=-20
            && (Mathf.Abs(p.x+59)>9 || Mathf.Abs(p.z+38)>9);
    }
    public bool ToggleAt(Vector3 player){
        if(!WithinStation(player))return false;
        SetDetailed(!Detailed);return true;
    }
    public void SetDetailed(bool detailed){
        foreach(var r in previousShell)r.enabled=!detailed;
        foreach(var c in previousContacts)c.enabled=!detailed;
        pavilion.SetActive(detailed);
        if(blockWater && studyWater)water.sharedMaterial=detailed?studyWater:blockWater;
        Physics.SyncTransforms();
        if(label)label.text=detailed?"GChu1  →  MP1":"MP1  →  GChu1";
    }
    void Start(){
        app=FindAnyObjectByType<UXApp>();
        var button=new GameObject("Bell comparison",typeof(RectTransform),typeof(Image),typeof(Button));
        control=button.GetComponent<RectTransform>();control.SetParent(app.Hud.Root,false);
        control.anchorMin=control.anchorMax=Vector2.zero;control.pivot=new Vector2(.5f,1);
        var graphic=button.GetComponent<Image>();graphic.color=new Color(.13f,.20f,.17f,.90f);
        var action=button.GetComponent<Button>();action.targetGraphic=graphic;
        action.onClick.AddListener(()=>ToggleAt(app.actor.transform.position));
        var caption=new GameObject("Variant",typeof(RectTransform),typeof(Text));caption.transform.SetParent(control,false);
        label=caption.GetComponent<Text>();label.font=app.UIFont;label.color=new Color(.96f,.92f,.80f);label.alignment=TextAnchor.MiddleCenter;label.raycastTarget=false;
        var rect=caption.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
        SetDetailed(Detailed);LateUpdate();
    }
    void LateUpdate(){
        if(!control)return;
        bool visible=app.Prefs.hud && !app.SettingsOpen && WithinStation(app.actor.transform.position);
        control.gameObject.SetActive(visible);
        if(!visible)return;
        float scale=app.Scale;control.sizeDelta=new Vector2(113,46)*scale;
        control.anchoredPosition=new Vector2(app.Usable.center.x,app.Usable.yMax-(app.Usable.width<350*scale?52*scale:0));
        label.fontSize=Mathf.RoundToInt(14*scale);
    }
}
