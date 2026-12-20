using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace VanTu.UX00R02B {
 public enum ControlLayout { Left,Right }
 public enum RotationMode { Auto,Portrait,Landscape }
 [Serializable] public class Preferences {
  public int version=1;public string locale="vi";public ControlLayout layout=ControlLayout.Left;public RotationMode rotation=RotationMode.Auto;public float movementSpeed=4.8f,lookSensitivity=1;public bool hud=true;
 }
 public sealed class SettingsStore {
  const int SupportedVersion=1;
  static readonly object SaveGate=new object();
  bool saveWarning;
  public string PathName;public SettingsStore(string path){PathName=path;}
  public Preferences Load(){try{var p=Read();if(p==null||p.version!=SupportedVersion)return new Preferences();if(!new[]{"vi","en","zh-Hans"}.Contains(p.locale))p.locale="vi";if(!Enum.IsDefined(typeof(ControlLayout),p.layout))p.layout=ControlLayout.Left;if(!Enum.IsDefined(typeof(RotationMode),p.rotation))p.rotation=RotationMode.Auto;if(!float.IsFinite(p.movementSpeed)||p.movementSpeed<=0)p.movementSpeed=4.8f;if(float.IsNaN(p.lookSensitivity)||float.IsInfinity(p.lookSensitivity))p.lookSensitivity=1;p.movementSpeed=Mathf.Clamp(p.movementSpeed,3.2f,6.4f);p.lookSensitivity=Mathf.Clamp(p.lookSensitivity,.5f,2);return p;}catch{return new Preferences();}}
  Preferences Read()=>JsonUtility.FromJson<Preferences>(File.ReadAllText(PathName));

  bool HasNewerVersion()
  {
   try{return Read()?.version>SupportedVersion;}
   catch(FileNotFoundException){return false;}
   catch(DirectoryNotFoundException){return false;}
   catch(ArgumentException){return false;}
  }

  public void Save(Preferences p)
  {
   lock(SaveGate)
   {
    string temp=PathName+".tmp";
    bool ownsTemp=false;
    try
    {
     // A downgraded client may use defaults in memory without overwriting a newer file.
     if(HasNewerVersion())return;
     Directory.CreateDirectory(Path.GetDirectoryName(PathName));
     byte[] bytes=System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(p,true));
     using(var stream=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None))
     {
      ownsTemp=true;
      stream.Write(bytes,0,bytes.Length);
      stream.Flush(true);
     }
     if(File.Exists(PathName))File.Replace(temp,PathName,null);
     else File.Move(temp,PathName);
     ownsTemp=false;
     saveWarning=false;
    }
    catch(Exception error)when(error is IOException||error is UnauthorizedAccessException)
    {
     if(!saveWarning)Debug.LogWarning("Settings save deferred ("+error.GetType().Name+").");
     saveWarning=true;
    }
    finally
    {
     if(ownsTemp)
     {
      try{File.Delete(temp);}
      catch(IOException){}
      catch(UnauthorizedAccessException){}
     }
    }
   }
  }
 }
 [Serializable] public class LocaleEntry {public string key,value;}
 [Serializable] public class LocaleTable {public string locale;public LocaleEntry[] entries;}
 public sealed class Localizer {
  public readonly Dictionary<string,Dictionary<string,string>> Tables=new();public string Locale="vi";
  public Localizer(TextAsset[] assets){foreach(var asset in assets){var table=JsonUtility.FromJson<LocaleTable>(asset.text);Tables.Add(table.locale,table.entries.ToDictionary(e=>e.key,e=>e.value));}}
  public string T(string key,params object[] args){if(!Tables.TryGetValue(Locale,out var table)||!table.TryGetValue(key,out var s))s=Tables["en"].TryGetValue(key,out var fallback)?fallback:key;return args.Length==0?s:string.Format(System.Globalization.CultureInfo.InvariantCulture,s,args);}
 }
 public static class SystemFonts {
  public static string[] Requested;public static Font Create(){var installed=Font.GetOSInstalledFontNames();var wanted=new[]{"Microsoft YaHei","Microsoft YaHei UI","Noto Sans CJK SC","Noto Sans CJK","Droid Sans Fallback","Noto Sans","Roboto","Segoe UI","Arial","sans-serif"};Requested=wanted.Where(n=>installed.Contains(n)).Concat(installed.Where(n=>n.IndexOf("CJK",StringComparison.OrdinalIgnoreCase)>=0)).Concat(wanted).Distinct().ToArray();return Font.CreateDynamicFontFromOSFont(Requested,24);}
 }
 public struct InputCommand {public Vector2 move,orbit;}
 public interface IAvatarMotor {void SetIntent(Vector2 intent,float basisYaw);void HardStop();void Tick(float dt);Vector3 Velocity{get;}}
 // This module has no UI, locale, network or scene loading dependency.
 public sealed class LocalMotor:IAvatarMotor {
  readonly CharacterController controller;readonly R30Contact stairContact;readonly R32Stairs stairs;public Vector3 Velocity{get;private set;}Vector2 intent;float basis;public float Speed=3.2f;
  public LocalMotor(CharacterController cc){controller=cc;stairs=cc.GetComponent<R32Stairs>();stairContact=cc.GetComponent<R30Contact>();}
  public void SetIntent(Vector2 value,float yaw){intent=Vector2.ClampMagnitude(value,1);basis=yaw;}
  public void HardStop(){intent=Vector2.zero;Velocity=Vector3.zero;}
  bool OverSteps(Vector3 point){
      var proxy=stairs.proxy;
      var b=proxy.bounds;
      if(point.x<b.min.x || point.x>b.max.x || point.z<b.min.z || point.z>b.max.z)return false;
      var origin=new Vector3(point.x,b.max.y+1,point.z);
      return proxy.Raycast(new Ray(origin,Vector3.down),out var hit,b.size.y+2) && Mathf.Abs(point.y-hit.point.y)<.75f;
  }
  public void Tick(float dt){
      Vector3 direction=Quaternion.Euler(0,basis,0)*new Vector3(intent.x,0,intent.y);
      float cap=Speed;
      if(stairs && stairs.method==R32Stairs.Method.Proxy && Speed>3.2f){
          Vector3 p=controller.transform.position;
          // Allow braking before the first or last lip, never change the walking surface.
          float lead=(Speed*Speed-3.2f*3.2f)/48f+controller.radius+.12f;
          if(OverSteps(p) || OverSteps(p+direction.normalized*lead) || OverSteps(p-direction.normalized*(controller.radius+.12f)))cap=3.2f;
      }
      Vector3 target=Vector3.ClampMagnitude(direction*Speed,cap);
      float changeRate=(intent.sqrMagnitude>.001f?16:24)*(cap/3.2f);
      if(cap<Speed && Velocity.magnitude>cap)changeRate=24;
      Velocity=Vector3.MoveTowards(Velocity,target,changeRate*dt);
      if(!(stairs && stairs.Move(Velocity,dt)) && !(stairContact && stairContact.enabled && stairContact.useR31 && stairContact.AdvanceDown(controller,Velocity,dt))){
          bool supported=controller.isGrounded;
          controller.Move((Velocity+Vector3.down*2)*dt);
          if(stairContact && stairContact.enabled)stairContact.Settle(controller,supported,Velocity);
      }
      if(Velocity.sqrMagnitude>.01f)controller.transform.rotation=Quaternion.Slerp(controller.transform.rotation,Quaternion.LookRotation(Velocity),1-Mathf.Exp(-12*dt));
  }
 }
}
