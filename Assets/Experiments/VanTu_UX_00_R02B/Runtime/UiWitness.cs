#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
public sealed class UiWitness:MonoBehaviour,IPointerDownHandler,IPointerUpHandler {
    public static Action<int,int,Vector2,string> Record;
    void Log(PointerEventData e,string phase){Record?.Invoke(e.pointerId,(e as ExtendedPointerEventData)?.touchId??-1,e.position,phase+" "+name);}
    public void OnPointerDown(PointerEventData e){Log(e,"ui-down");}
    public void OnPointerUp(PointerEventData e){Log(e,"ui-up");}
}
#endif
