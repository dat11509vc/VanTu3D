using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Profiling;
public static partial class PorchEditor {
    public static void Audit(){
        EditorSceneManager.OpenScene(Main);var lines=new List<string>();var texturePaths=new[]{"Facing","Away","Radiance"};foreach(var n in texturePaths){
            var t=AssetDatabase.LoadAssetAtPath<Texture>(Dir+n+".asset");lines.Add(n+" format="+t.graphicsFormat+" data_srgb="+t.isDataSRGB+" bytes_editor="+Profiler.GetRuntimeMemorySizeLong(t));
        }
        var methods=typeof(ShaderUtil).GetMethods(BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic);var code=methods.FirstOrDefault(m=>m.Name=="GetSRPBatcherCompatibilityCode"&&m.GetParameters().Length==2);
        var reason=methods.FirstOrDefault(m=>m.Name=="GetSRPBatcherCompatibilityIssueReason"&&m.GetParameters().Length==2);
        foreach(var sh in new[]{Shader.Find("Universal Render Pipeline/Lit"),Shader.Find("VanTu/MP1/Timber in reflected daylight")}){
            lines.Add(sh.name+" supported="+sh.isSupported+" errors="+ShaderUtil.ShaderHasError(sh)+" SRPBatcherCode="+(code?.Invoke(null,new object[]{sh,0})??"unavailable")+" reason="+(reason?.Invoke(null,new object[]{sh,0})??"unavailable"));
        }
        File.WriteAllLines(Path.Combine(Root,"Reports/shader.txt"),lines);
    }
}
