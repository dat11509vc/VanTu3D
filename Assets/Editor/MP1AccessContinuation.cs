using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanTu.UX00R02B;

// Continuation of MP1 Production: inspect new perimeter coverage, not old character proofs.
public static class MP1AccessContinuation
{
    public const string ScenePath = "Assets/GableApproach/MP1Visit.unity";
    public const string ReportRoot = "D:/SOURCE/VanTu3D/Docs/Programme/MP1Production/";
    [Serializable] public class Item
    {
        public string path, type; public bool active, enabled, trigger;
        public int layer; public Vector3 center, size;
    }
    [Serializable] public class Survey
    {
        public string scene, scope; public string[] roots; public Item[] colliders, targetRenderers;
    }
    static string PathOf(Transform t) => t.parent ? PathOf(t.parent) + "/" + t.name : t.name;
    static bool Target(string path) => new[] { "HB1", "HG1", "GChu1", "NT1" }.Any(path.Contains);
    public static void Inventory()
    {
        try
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            Physics.SyncTransforms();
            var survey = new Survey
            {
                scene = ScenePath,
                scope = "Serialized main-scene access inventory; not runtime streaming or Android verification",
                roots = scene.GetRootGameObjects().Select(o => o.name).OrderBy(n => n).ToArray(),
                colliders = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Where(c => c.gameObject.scene == scene).Select(c => new Item
                    {
                        path = PathOf(c.transform), type = c.GetType().Name, active = c.gameObject.activeInHierarchy,
                        enabled = c.enabled, trigger = c.isTrigger, layer = c.gameObject.layer,
                        center = c.bounds.center, size = c.bounds.size
                    }).OrderBy(c => c.path).ToArray(),
                targetRenderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Where(r => r.gameObject.scene == scene && Target(PathOf(r.transform))).Select(r => new Item
                    {
                        path = PathOf(r.transform), type = r.GetType().Name, active = r.gameObject.activeInHierarchy,
                        enabled = r.enabled, layer = r.gameObject.layer, center = r.bounds.center, size = r.bounds.size
                    }).OrderBy(r => r.path).ToArray()
            };
            File.WriteAllText(ReportRoot + "access-resume-inventory.json", JsonUtility.ToJson(survey, true));
            Debug.Log($"MP1 access inventory complete: {survey.colliders.Length} colliders; scene not saved.");
        }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(8); }
    }

    public static void GuestDoorEdges()
    {
        try
        {
            EditorSceneManager.OpenScene(ScenePath);
            var app = UnityEngine.Object.FindAnyObjectByType<UXApp>();
            var actor = app.actor;
            var stair = actor.GetComponent<R32Stairs>();
            if (stair) stair.Select(stair.method);
            var rows = new List<string> { "door,offset_z,angle_deg,approach_sign,speed,start_x,start_z,end_x,end_z,end_y,min_y,across_plane,door_span_crossings,facade_across,blocked" };
            int failed = 0;
            foreach (var name in new[] { "VS | guest inner doors", "VS | staff doors" })
            {
                var door = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)
                    .Single(c => c.name == name && c.transform.root.name == "MP1 | eastern visitor service");
                Vector3 center = door.bounds.center;
                // The staff leaf is recessed. Sliding beyond its infinite plane
                // inside the room is legal; distinguish that from crossing the
                // finite closed leaf or passing through the enclosing facade.
                float facadeX = name == "VS | staff doors"
                    ? UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)
                        .First(c => c.name == "VS | east pier" && c.transform.root.name == "MP1 | eastern visitor service").bounds.center.x
                    : center.x;
                foreach (float offset in new[] { -.65f, 0f, .65f })
                foreach (float angle in new[] { -25f, 0f, 25f })
                foreach (int sign in new[] { -1, 1 })
                foreach (float speed in new[] { 3.2f, 6.4f })
                {
                    var direction = new Vector2(sign * Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                    var target = new Vector2(center.x, center.z + offset);
                    var start = target - direction * 1.2f;
                    actor.enabled = false; actor.transform.position = new Vector3(start.x,.475f,start.y);actor.enabled = true;
                    Physics.SyncTransforms();
                    var motor = new LocalMotor(actor) { Speed = speed };
                    for (int k = 0; k < 30; k++) motor.Tick(1f / 60);
                    float minimum = actor.transform.position.y;
                    int doorCrossings = 0;
                    motor.SetIntent(direction,0);
                    for (int k = 0; k < 100; k++)
                    {
                        Vector3 prior = actor.transform.position;
                        motor.Tick(1f / 60);
                        Vector3 next = actor.transform.position;
                        minimum = Mathf.Min(minimum,next.y);
                        if (sign*(prior.x-center.x) <= 0 && sign*(next.x-center.x) > 0)
                        {
                            float t = (center.x-prior.x)/(next.x-prior.x);
                            float z = Mathf.Lerp(prior.z,next.z,t);
                            if (z >= door.bounds.min.z && z <= door.bounds.max.z) doorCrossings++;
                        }
                    }
                    Vector3 end = actor.transform.position;
                    float across = sign * (end.x - center.x);
                    float facadeAcross = sign * (end.x-facadeX);
                    // Inward travel may enter the recess before reaching the leaf.
                    // Outward diagonal travel may slide past the leaf's finite span,
                    // but must remain inside the enclosing facade.
                    float boundaryAcross = sign < 0 ? across : facadeAcross;
                    bool blocked = doorCrossings == 0 && boundaryAcross < -.05f && minimum > .30f;
                    if (!blocked) failed++;
                    rows.Add(FormattableString.Invariant($"{name},{offset:F2},{angle:F0},{sign},{speed:F1},{start.x:F4},{start.y:F4},{end.x:F4},{end.z:F4},{end.y:F4},{minimum:F4},{across:F4},{doorCrossings},{facadeAcross:F4},{blocked}"));
                }
            }
            File.WriteAllLines(ReportRoot+"access-guest-door-edges.csv",rows);
            File.WriteAllText(ReportRoot+"access-guest-door-edges.txt",$"samples={rows.Count-1}\nfailed={failed}\nscope=Editor CharacterController/LocalMotor, closed-door edge approaches; no scene save or Android claim\n");
            if (failed != 0) throw new Exception($"Guest door edge coverage found {failed} unexpected crossings/height failures");
            Debug.Log($"MP1 guest door edge coverage: {rows.Count-1} blocked as expected.");
        }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(8); }
    }
}
