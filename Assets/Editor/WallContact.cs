using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanTu.UX00R02B;

public static class WallContact {
    static readonly string root=Environment.GetEnvironmentVariable("WALL_PROOF");
    const string baseline="Assets/R36/Exterior.unity";
    const string candidate="Assets/ProgrammeProof/ExteriorContact.unity";
    static int Audit(string scene,string label){
        EditorSceneManager.OpenScene(scene);
        var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
        var cc=app.actor.GetComponent<CharacterController>();
        var stairs=cc.GetComponent<R32Stairs>();stairs.Select(stairs.method);
        Physics.IgnoreLayerCollision(cc.gameObject.layer,12,true);
        var rows=new List<string>{"station,approach,expected,end_across_plane_m,end_y,min_y,matches"};int failed=0;
        void Probe(string name,Vector2 center,Vector2 normal,bool open=false){
            foreach(int sign in new[]{1,-1}){
                var dir=normal*sign;var start=center-dir*1.20f;
                cc.enabled=false;cc.transform.position=new Vector3(start.x,3.665f,start.y);cc.enabled=true;
                Physics.SyncTransforms();var motor=new LocalMotor(cc);motor.SetIntent(dir,0);float low=cc.transform.position.y;
                for(int i=0;i<65;i++){motor.Tick(1f/60);low=Mathf.Min(low,cc.transform.position.y);}
                var end=cc.transform.position;float across=Vector2.Dot(new Vector2(end.x,end.z)-center,dir);
                bool match=(open?across>.60f:across<-.05f)&&low>3.3f;
                rows.Add(FormattableString.Invariant($"{name},{sign},{(open?"open":"closed")},{across:F3},{end.y:F3},{low:F3},{match}"));if(!match)failed++;
            }
        }
        foreach(float x in new[]{-22f,-21,-18,-16.8f,-15,-14,-13,-11.1f,-8,-7,-6,-4.2f,4.2f,6,7,8,11.1f,13,14,15,16.8f,18,21,22})Probe("front "+x.ToString(CultureInfo.InvariantCulture),new Vector2(x,25.2f),Vector2.up);
        foreach(int side in new[]{-1,1}){
            Probe("central pier "+side,new Vector2(side*3.05f,24.40f),Vector2.up);
            Probe("side return "+side,new Vector2(side*3.50f,24.80f),Vector2.right*side);
            Probe("angled leaf "+side,new Vector2(side*(2.46f-.56f),24.54f+.52f*.56f+.075f),new Vector2(.52f*side,1).normalized);
            Probe("diagonal secondary door "+side,new Vector2(side*14,24.89f),new Vector2(.38f*side,1).normalized);
        }
        foreach(float x in new[]{-1f,-.65f,0,.65f,1f})Probe("portal "+x.ToString(CultureInfo.InvariantCulture),new Vector2(x,24.4f),Vector2.up,true);
        foreach(float x in new[]{-21f,-14,-7,0,7,14,21})Probe("rear "+x,new Vector2(x,49.5f),Vector2.up);
        foreach(int side in new[]{-1,1})foreach(float z in new[]{27.8f,34,41.7f,47.8f})Probe("side "+side+" "+z.ToString(CultureInfo.InvariantCulture),new Vector2(24*side,z),Vector2.right*side);
        File.WriteAllLines(Path.Combine(root,label+".csv"),rows);return failed;
    }
    public static void Regression(){
        var rows=new List<string>{"scene,station,x,y,z,reached,min_y,max_y"};
        foreach(var scene in new[]{baseline,candidate}){
            EditorSceneManager.OpenScene(scene);var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();var cc=app.actor.GetComponent<CharacterController>();
            cc.enabled=false;cc.transform.position=new Vector3(0,.05f,-40);cc.enabled=true;var stairs=cc.GetComponent<R32Stairs>();stairs.Select(stairs.method);Physics.IgnoreLayerCollision(cc.gameObject.layer,12,true);Physics.SyncTransforms();
            var motor=new LocalMotor(cc);int j=0;
            foreach(var target in new Vector2[]{new(0,27),new(0,-40),new(33,-4),new(34,18),new(34,57),new(0,60),new(-34,57),new(-34,18),new(-33,-4),new(0,-40)}){
                float low=cc.transform.position.y,high=low;
                for(int i=0;i<1800;i++){var p=cc.transform.position;var delta=target-new Vector2(p.x,p.z);if(delta.magnitude<.12f)break;motor.SetIntent(delta.normalized,0);motor.Tick(1f/60);low=Mathf.Min(low,cc.transform.position.y);high=Mathf.Max(high,cc.transform.position.y);}
                motor.HardStop();var end=cc.transform.position;bool arrived=Vector2.Distance(target,new Vector2(end.x,end.z))<.12f;rows.Add(FormattableString.Invariant($"{scene},{j++},{end.x:F4},{end.y:F4},{end.z:F4},{arrived},{low:F4},{high:F4}"));
            }
        }
        File.WriteAllLines(Path.Combine(root,"regression.csv"),rows);
    }
    public static void Build(){
        var sc=EditorSceneManager.OpenScene(baseline);
        Directory.CreateDirectory("Assets/ProgrammeProof");
        var group=new GameObject("Facade contacts | exterior review");
        void Box(string name,Vector3 center,Vector3 size,float yaw=0){
            var g=new GameObject(name);g.layer=10;g.transform.SetParent(group.transform,false);
            g.transform.SetPositionAndRotation(center,Quaternion.Euler(0,yaw,0));g.AddComponent<BoxCollider>().size=size;
        }
        foreach(int side in new[]{-1,1}){
            void Masonry(string name,float lo,float hi,float z,float depth){
                Box(name+" "+side,new Vector3(side*(lo+hi)/2,8.10f,z),new Vector3(hi-lo,9,depth));
            }
            Masonry("outer closed bay and pier",16.2f,24,25.2f,.42f);
            Masonry("pier between secondary leaves",9.2f,11.8f,25.2f,.42f);
            Masonry("pier beside return",3.50f,4.8f,25.2f,.42f);
            Masonry("central pier",2.70f,3.50f,24.40f,.42f);
            Masonry("central return",3.29f,3.71f,24.80f,.80f);
            Box("closed four-leaf door "+side,new Vector3(side*14,3.77f+5.13f/2,24.89f),new Vector3(4.02f,5.13f,.080f));
        }
        if(!EditorSceneManager.SaveScene(sc,candidate))throw new IOException(candidate);
        int errors=Audit(candidate,"after");
        if(errors!=0)Debug.LogWarning("Review failed stations="+errors);
    }
    public static void Before(){Audit(baseline,"before");}
}


