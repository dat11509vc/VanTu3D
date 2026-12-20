using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using VanTu.UX00R02B;
public static class EastDoorCheck{
    public static void Add(Transform parent){
        void Solid(string name,float x,float z,float y,float w,float depth,float h){
            var o=new GameObject("D2 exterior | "+name);o.transform.SetParent(parent,false);o.layer=10;
            o.transform.position=new Vector3(43+x,y,-32+z);o.AddComponent<BoxCollider>().size=new Vector3(w,h,depth);
        }
        foreach(float x in new[]{7.8f,12,16.2f})Solid("closed leaves "+x,x,4.30f,2.27f,3,.075f,2.62f);
        foreach(var span in new (float a,float b)[]{(1.5f,6.3f),(9.3f,10.5f),(13.5f,14.7f),(17.7f,22.5f)})
            Solid("front pier "+span.a,(span.a+span.b)/2,4.5f,2.5f,span.b-span.a,.24f,3.2f);
    }
    public static void Probe(string tag){
        var cc=UnityEngine.Object.FindAnyObjectByType<UXApp>().actor;var stairs=cc.GetComponent<R32Stairs>();stairs.Select(stairs.method);Physics.IgnoreLayerCollision(cc.gameObject.layer,12,true);
        var rows=new List<string>{"local_x,direction,end_across_plane_m,blocked"};
        foreach(var p in new (float x,float z)[]{(4,4.50f),(7.8f,4.30f),(9.6f,4.50f),(12,4.30f),(14.1f,4.50f),(16.2f,4.30f),(20,4.50f)})foreach(int sign in new[]{-1,1}){
            cc.enabled=false;cc.transform.position=new Vector3(43+p.x,.94f,p.z-32-sign*1.15f);cc.enabled=true;Physics.SyncTransforms();var motor=new LocalMotor(cc);motor.SetIntent(Vector2.up*sign,0);
            for(int i=0;i<68;i++)motor.Tick(1f/60);
            var end=(cc.transform.position.z-(p.z-32))*sign;rows.Add(FormattableString.Invariant($"{p.x},{sign},{end:F3},{end<-.04f}"));}
        File.WriteAllLines(Path.Combine(EastEditor.Root,"Reports/door-"+tag+".csv"),rows);
    }
}
