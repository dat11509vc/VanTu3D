using System;
using System.Collections.Generic;
using UnityEngine;

namespace VanTu.UX00R02B {
public enum PointerRole { Ignored, UI, Move, Look, Pinch, Pending }
public sealed class PointerRouter {
    const int None=-999;
    sealed class Finger { public PointerRole role; public Vector2 start,last; public bool dragged,paired; }
    readonly Dictionary<int,Finger> fingers=new();
    readonly HashSet<int> blockedUntilLift=new();
    readonly List<int> missing=new();
    readonly UXApp app;
    int first=None,second=None;bool locked,independent,split;
    struct Sample {public Vector2 a,b;public double time;}
    readonly Queue<Sample> recent=new();
    Vector2 refA,refB,orbit;float span;double since;
    public int MoveId=None,LookId=None;
    public float Radius,DeadZone=.13f;
    public Vector2 Origin,Knob,Value;
    public float BasisYaw=>app.Follow.ViewYaw;
    public string LastCancellation="";
    public bool Pinching=>locked;
    public event Action<int,Vector2,string> Traced;
    public PointerRouter(UXApp owner){app=owner;}
    public bool HasPointer(int id)=>fingers.ContainsKey(id);
    public PointerRole Role(int id)=>fingers.TryGetValue(id,out var f)?f.role:PointerRole.Ignored;
    public string PairState=>first==None?"solo":locked?"pinch":independent?"dual-watch":"candidate";
    void Emit(int id,string name){if(Traced!=null)Traced(id,fingers.TryGetValue(id,out var f)?f.last:Vector2.zero,name);}
    public void Begin(int id,Vector2 p){
        if(fingers.ContainsKey(id)||blockedUntilLift.Contains(id))return;
        var f=new Finger{start=p,last=p};fingers.Add(id,f);
        if(app.SettingsOpen || app.Hud.HitTest(p)){f.role=PointerRole.UI;Emit(id,"began-ui");return;}
        if(!app.Usable.Contains(p)||locked){Emit(id,"began-excluded");return;}
        int priorMove=MoveId,priorLook=LookId;
        bool zone=!app.Observe && app.MoveRegion.Contains(p);
        if(zone && MoveId==None && (!app.IsPortrait || LookId==None)){
            f.role=PointerRole.Move;MoveId=id;Origin=Knob=p;Value=Vector2.zero;
        }else if(!zone && LookId==None && (!app.IsPortrait || MoveId==None)){
            f.role=PointerRole.Look;LookId=id;
        }else f.role=PointerRole.Pending;
        Emit(id,"began");
        int partner=priorLook!=None && !zone?priorLook:priorMove!=None?priorMove:priorLook;
        if(partner==None)return;
        if(first!=None){
            // Third contact can pair with the existing observation finger during dual control.
            if(!independent || zone || priorLook==None || !split)return;
            partner=priorLook;
        }
        first=partner;second=id;
        split=(MoveId==first && LookId==second)||(LookId==first && MoveId==second);
        independent=(fingers[first].dragged && MoveId==first) || (split && Vector2.Distance(fingers[first].last,p)>.34f*Mathf.Min(app.Width,app.Height));
        fingers[first].paired=f.paired=true;recent.Clear();Rebase();Emit(id,"watch-pair");
    }
    void Rebase(){
        refA=fingers[first].last;refB=fingers[second].last;span=(refB-refA).magnitude;
        since=Time.realtimeSinceStartupAsDouble;
    }
    public void Drag(int id,Vector2 p){
        if(!fingers.TryGetValue(id,out var f))return;
        Vector2 delta=p-f.last;f.last=p;if((p-f.start).magnitude>5*app.Scale)f.dragged=true;
        if(f.role==PointerRole.Move){
            var raw=Vector2.ClampMagnitude((p-Origin)/Radius,1);
            Value=raw.magnitude<=DeadZone?Vector2.zero:raw.normalized*((raw.magnitude-DeadZone)/(1-DeadZone));Knob=Origin+raw*Radius;
        }else if(f.role==PointerRole.Look && f.dragged)orbit+=delta;
        if(delta!=Vector2.zero)Emit(id,"moved");
    }
    public void Flush(){
        if(first!=None){
            var a=fingers[first];var b=fingers[second];Vector2 axis=b.last-a.last;
            float current=axis.magnitude,change=current-span,edge=Mathf.Min(app.Width,app.Height),slop=.016f*edge;
            if(locked){
                app.Follow.Pinch(change,edge);span=current;orbit=Vector2.zero;
                if(Mathf.Abs(change)>.001f)Emit(second,"zoom");
            }else{
                var da=a.last-refA;var db=b.last-refB;
                bool radial=Mathf.Abs(change)>slop && Mathf.Abs(change)>.65f*(db-da).magnitude;
                Vector2 signed=axis.normalized*Mathf.Sign(change);
                bool both=Vector2.Dot(da,signed)<-.22f*slop && Vector2.Dot(db,signed)>.22f*slop;
                // Split or already moving thumbs need bilateral evidence. The observer stays
                // attached even after one-sided/tangential travel: later pinch can still win.
                bool movingStick=(MoveId==first || MoveId==second) && (split || independent);
                // EnhancedTouch can report the two moving fingers on different updates.
                // Also compare synchronized positions from the recent quarter second, so a
                // single tangential sample cannot erase the evidence from the other finger.
                double now=Time.realtimeSinceStartupAsDouble;
                while(recent.Count>0 && now-recent.Peek().time>.25)recent.Dequeue();
                if(!(radial && (both || !movingStick))){
                    foreach(var sample in recent){
                        float delta=current-Vector2.Distance(sample.a,sample.b);
                        var u=a.last-sample.a;var v=b.last-sample.b;
                        var outward=axis.normalized*Mathf.Sign(delta);
                        if(Mathf.Abs(delta)>slop && Mathf.Abs(delta)>.65f*(v-u).magnitude &&
                           Vector2.Dot(u,outward)<-.22f*slop && Vector2.Dot(v,outward)>.22f*slop){
                            radial=both=true;change=delta;break;
                        }
                    }
                }
                recent.Enqueue(new Sample{a=a.last,b=b.last,time=now});
                if(radial && (both || !movingStick)){
                    if(MoveId==first||MoveId==second){MoveId=None;Value=Vector2.zero;Knob=Origin;app.Motor.HardStop();}
                    if(LookId==first||LookId==second)LookId=None;
                    a.role=b.role=PointerRole.Pinch;locked=true;orbit=Vector2.zero;
                    app.Follow.Pinch(change-Mathf.Sign(change)*slop,edge);span=current;Emit(first,"transfer");Emit(second,"transfer");
                }else{
                    float travel=Mathf.Max(da.magnitude,db.magnitude);
                    if(!independent && travel>3*slop && !both)independent=true;
                    if(!independent || both)orbit=Vector2.zero;
                    if((travel>3*slop && !both) || (Time.realtimeSinceStartupAsDouble-since>.25 && travel>slop*.5f && !both))Rebase();
                }
            }
        }
        if(orbit!=Vector2.zero)app.Follow.Orbit(orbit,app.Prefs.lookSensitivity,app.Scale);
        orbit=Vector2.zero;
    }
    void ClearPair(){recent.Clear();first=second=None;locked=independent=split=false;orbit=Vector2.zero;}
    public void End(int id,Vector2 pos,bool canceled=false){
        blockedUntilLift.Remove(id);
        if(!fingers.TryGetValue(id,out var f))return;
        f.last=pos;
        if(id==first||id==second){
            if(locked){var remaining=id==first?second:first;fingers[remaining].role=PointerRole.Ignored;Emit(remaining,"await-lift");}
            ClearPair();
        }
        if(id==MoveId){MoveId=None;Value=Vector2.zero;Knob=Origin;if(canceled)app.Motor.HardStop();}
        if(id==LookId)LookId=None;Emit(id,canceled?"canceled":"ended");fingers.Remove(id);
        if(!canceled&&!f.dragged&&!f.paired&&!app.SettingsOpen&&(f.role==PointerRole.Look||f.role==PointerRole.Move))app.TryWorldTap(pos);
    }
    public void BlockHeld(int id){blockedUntilLift.Add(id);}
    public void Cancel(string reason){
        LastCancellation=reason;
        foreach(var id in fingers.Keys){blockedUntilLift.Add(id);Emit(id,"cancel-"+reason);}
        fingers.Clear();ClearPair();MoveId=LookId=None;Value=Vector2.zero;app.Motor?.HardStop();
    }
    public void CancelMissing(HashSet<int> active){
        missing.Clear();
        foreach(int id in fingers.Keys)
            if(id!=-1&&!active.Contains(id))missing.Add(id);
        foreach(int id in missing)End(id,fingers[id].last,true);

        missing.Clear();
        foreach(int id in blockedUntilLift)
            if(id!=-1&&!active.Contains(id))missing.Add(id);
        foreach(int id in missing)blockedUntilLift.Remove(id);
    }
}}

