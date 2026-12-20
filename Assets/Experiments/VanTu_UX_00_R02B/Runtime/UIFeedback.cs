using UnityEngine;
using UnityEngine.EventSystems;
namespace VanTu.UX00R02B {
 public sealed class UIFeedback:MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IPointerExitHandler {
  public RectTransform Visual;bool down;
  public void OnPointerDown(PointerEventData e){down=true;}
  public void OnPointerUp(PointerEventData e){down=false;}
  public void OnPointerExit(PointerEventData e){down=false;}
  void OnDisable(){down=false;if(Visual)Visual.localScale=Vector3.one;}
  void Update(){if(Visual)Visual.localScale=Vector3.Lerp(Visual.localScale,Vector3.one*(down?.93f:1),1-Mathf.Exp(-24*Time.unscaledDeltaTime));}
 }
}
