using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace VanTu.UX00R02B {
// Only the thumb's hit target owns this handler. The track and labels pass drags to ScrollRect.
public sealed class ThumbDrag : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler {
    public RectTransform rail;
    public ScrollRect scroll;
    public float min,max,value,slop;
    public Action<float> Preview,Commit;
    int? owner;
    Vector2 start;float initial;
    enum Axis {Undecided, Horizontal, Vertical}
    Axis axis;
    Vector2 Local(PointerEventData e){RectTransformUtility.ScreenPointToLocalPointInRectangle(rail,e.position,e.pressEventCamera,out var p);return p;}
    public void OnPointerDown(PointerEventData e){
        if(owner.HasValue||e.button!=PointerEventData.InputButton.Left)return;
        owner=e.pointerId;start=Local(e);initial=value;axis=Axis.Undecided;
    }
    public void OnInitializePotentialDrag(PointerEventData e){if(owner==e.pointerId)scroll.OnInitializePotentialDrag(e);}
    public void OnBeginDrag(PointerEventData e){}
    public void OnDrag(PointerEventData e){
        if(owner!=e.pointerId)return;
        var delta=Local(e)-start;
        if(axis==Axis.Undecided){
            if(delta.magnitude<slop)return;
            axis=Mathf.Abs(delta.x)>1.25f*Mathf.Abs(delta.y)?Axis.Horizontal:Axis.Vertical;
            if(axis==Axis.Vertical)scroll.OnBeginDrag(e);
        }
        if(axis==Axis.Vertical){scroll.OnDrag(e);return;}
        value=Mathf.Clamp(initial+(max-min)*delta.x/Mathf.Max(1,rail.rect.width),min,max);
        Preview(value);
    }
    public void OnPointerUp(PointerEventData e){
        if(owner!=e.pointerId)return;
        if(axis==Axis.Horizontal&&value!=initial)Commit(value);
        if(axis==Axis.Vertical)scroll.OnEndDrag(e);
        owner=null;axis=Axis.Undecided;
    }
    public void OnEndDrag(PointerEventData e){}
    void OnDisable(){owner=null;axis=Axis.Undecided;}
}}

