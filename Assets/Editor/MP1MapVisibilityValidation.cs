using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using VanTu.UX00R02B;

// New regression coverage for inactive v62 options at WP1, not a rerun of creation/UI proofs.
public static class MP1MapVisibilityValidation
{
    [Serializable] class Report
    {
        public string phase, scope;
        public bool inactiveBoundIntersects, inactiveDoesNotHideVisible, activeOccluderHides,
            endRestoresVisible, endPreservesAlreadyHidden, otherCameraDoesNotHide, disableRestoresVisible;
    }
    static void Call(WelcomeMapView map, string method, params object[] args) =>
        typeof(WelcomeMapView).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(map, args);
    static void Require(bool value, string message) { if (!value) throw new Exception(message); }
    public static void Before() => Run(false);
    public static void After() => Run(true);
    static void Run(bool fixedVersion)
    {
        GameObject root = null; WelcomeMapView map = null; bool subscribed = false;
        try
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            root = new GameObject("MP1 map regression fixture");
            var appObject = new GameObject("Inactive app fixture");appObject.transform.SetParent(root.transform);appObject.SetActive(false);
            var app = appObject.AddComponent<UXApp>();
            var actor = new GameObject("Actor fixture");actor.transform.SetParent(root.transform);
            actor.transform.position = new Vector3(-54, .475f, -121.6f);
            app.actor = actor.AddComponent<CharacterController>();app.Ready = true;
            var viewObject = new GameObject("Player camera fixture");viewObject.transform.SetParent(root.transform);
            app.view = viewObject.AddComponent<Camera>();app.view.aspect = 16f / 9;app.view.fieldOfView = 55;
            app.view.transform.position = new Vector3(-51, 2.3f, -121.6f);
            Vector3 target = new Vector3(-55.48f, 2.18f, -121.6f);app.view.transform.LookAt(target);
            Renderer Part(string name, Vector3 position)
            {
                var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);obj.name = name;
                obj.transform.SetParent(actor.transform);obj.transform.position = position;obj.transform.localScale = Vector3.one * .6f;
                return obj.GetComponent<Renderer>();
            }
            var visible = Part("Visible nonblocking avatar part", new Vector3(-54, 1.2f, -125));
            var hidden = Part("Already hidden by zoom", new Vector3(-54, 1.2f, -124));hidden.forceRenderingOff = true;
            var dormant = Part("Inactive body or hair option", Vector3.Lerp(app.view.transform.position, target, .5f));
            Physics.SyncTransforms();
            var ray = new Ray(app.view.transform.position, (target-app.view.transform.position).normalized);
            Require(dormant.bounds.IntersectRay(ray), "fixture must intersect the map sightline");
            dormant.gameObject.SetActive(false);
            bool inactiveBoundIntersects = dormant.bounds.IntersectRay(ray);
            Require(inactiveBoundIntersects && dormant.enabled && !dormant.gameObject.activeInHierarchy, "inactive renderer reproduces retained bounds");
            var mapObject = new GameObject("Inactive callback fixture");mapObject.transform.SetParent(root.transform);mapObject.SetActive(false);
            map = mapObject.AddComponent<WelcomeMapView>();map.app = app;
            Call(map,"OnEnable");subscribed = true;
            object[] player = {default(ScriptableRenderContext),app.view};
            Call(map,"Begin",player);
            bool inactiveDoesNotHide = !visible.forceRenderingOff;
            Call(map,"End",player);
            dormant.gameObject.SetActive(true);
            Call(map,"Begin",player);bool activeHides = visible.forceRenderingOff;
            Call(map,"End",player);bool restored = !visible.forceRenderingOff, preserved = hidden.forceRenderingOff;
            var otherObject = new GameObject("Other camera fixture");otherObject.transform.SetParent(root.transform);
            var other = otherObject.AddComponent<Camera>();Call(map,"Begin",default(ScriptableRenderContext),other);
            bool otherIgnored = !visible.forceRenderingOff;
            Call(map,"Begin",player);Call(map,"OnDisable");subscribed = false;
            var report = new Report {phase=fixedVersion?"after":"before", scope="Editor callback/renderer-bounds regression, no profile IO, no render pixels or Android claim",
                inactiveBoundIntersects=inactiveBoundIntersects,inactiveDoesNotHideVisible=inactiveDoesNotHide,
                activeOccluderHides=activeHides,endRestoresVisible=restored,endPreservesAlreadyHidden=preserved,
                otherCameraDoesNotHide=otherIgnored,disableRestoresVisible=!visible.forceRenderingOff};
            File.WriteAllText(MP1AccessContinuation.ReportRoot+"map-visibility-"+report.phase+".json",JsonUtility.ToJson(report,true));
            Require(inactiveDoesNotHide==fixedVersion,"inactive option behavior must reproduce before and resolve after");
            Require(activeHides&&restored&&preserved&&otherIgnored&&report.disableRestoresVisible,"visibility ownership regression");
            Debug.Log("MP1 map visibility "+report.phase+" confirmed.");
        }
        catch(Exception e){Debug.LogException(e);EditorApplication.Exit(8);}
        finally
        {
            if(subscribed&&map)Call(map,"OnDisable");
            if(root)UnityEngine.Object.DestroyImmediate(root);
        }
    }
}
