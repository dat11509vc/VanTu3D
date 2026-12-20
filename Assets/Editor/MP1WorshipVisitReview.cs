using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using VanTu.UX00R02B;

public static partial class MP1InteriorCompletion
{
    const string WorshipMenu = "Vân Tự/Xem hệ thờ/";
    static readonly Vector3 NorthWorshipPreviewPoint = new(0, .49f, 80.65f);
    static readonly Vector3 EastWorshipPreviewPoint = new(55, .95f, -25.80f);
    static Vector3? beforeWorshipPreview;
    static Quaternion beforeWorshipRotation;
    static Vector2 beforeWorshipOrbit;

    [MenuItem(WorshipMenu+"Nhà Tổ NT1", false, 210)]
    static void ShowNorthWorship() => ShowWorship(NorthWorshipPreviewPoint);

    [MenuItem(WorshipMenu+"Điện Địa Tạng D2", false, 211)]
    static void ShowEastWorship() => ShowWorship(EastWorshipPreviewPoint);

    [MenuItem(WorshipMenu+"Về vị trí trước khi xem", false, 212)]
    static void ReturnFromWorship()
    {
        var app = WorshipPreviewApp();
        if (!app || !beforeWorshipPreview.HasValue) return;
        ResetWorshipMotion(app);
        Place(app, beforeWorshipPreview.Value);
        app.actor.transform.rotation = beforeWorshipRotation;
        app.Follow.Yaw = beforeWorshipOrbit.x;
        app.Follow.Pitch = beforeWorshipOrbit.y;
        beforeWorshipPreview = null;
    }

    [MenuItem(WorshipMenu+"Nhà Tổ NT1", true)]
    [MenuItem(WorshipMenu+"Điện Địa Tạng D2", true)]
    static bool CanShowWorship() => WorshipPreviewApp();

    [MenuItem(WorshipMenu+"Về vị trí trước khi xem", true)]
    static bool CanReturnFromWorship() => beforeWorshipPreview.HasValue && CanShowWorship();

    [InitializeOnEnterPlayMode]
    static void ResetWorshipPreviewState(EnterPlayModeOptions _) => beforeWorshipPreview = null;

    static UXApp WorshipPreviewApp()
    {
        if (!EditorApplication.isPlaying || !SceneManager.GetSceneByPath(Scene).isLoaded) return null;
        var app = UnityEngine.Object.FindAnyObjectByType<UXApp>();
        return app && app.Ready && !app.EntryGate && !app.SettingsOpen && !app.ExplorationOpen && !app.ActivityOpen ? app : null;
    }

    static void ResetWorshipMotion(UXApp app)
    {
        app.Router.Cancel("editor_worship_preview");
        app.Motor.HardStop();
    }

    static void ShowWorship(Vector3 point)
    {
        var app = WorshipPreviewApp();
        if (!app) return;
        if (!beforeWorshipPreview.HasValue)
        {
            beforeWorshipPreview = app.actor.transform.position;
            beforeWorshipRotation = app.actor.transform.rotation;
            beforeWorshipOrbit = new Vector2(app.Follow.Yaw, app.Follow.Pitch);
        }
        ResetWorshipMotion(app);
        Place(app, point);
        app.actor.transform.rotation = Quaternion.identity;
        app.Follow.Yaw = 0;
        app.Follow.Pitch = 4;
    }

    public static void ReviewApprovedWorshipAisles() => Review("approved-worship-aisles");
    public static void ReviewApprovedWorshipPorches() => Review("approved-worship-porches");

    static IEnumerator ReviewWorshipPorchViews(UXApp app)
    {
        var north = UnityEngine.Object.FindAnyObjectByType<NorthHallResidency>();
        var east = UnityEngine.Object.FindAnyObjectByType<EastHallStream>();
        var motor = new LocalMotor(app.actor) { Speed = 2 };
        app.OverrideViewport(1440, 810, new Rect(0, 0, 1440, 810));
        app.Follow.Pinch(810, 810);
        var rows = new List<string> { "site,view,actor_x,actor_y,actor_z,camera_x,camera_y,camera_z,boom_m" };

        foreach (bool isNorth in new[] { true, false })
        {
            float center = isNorth ? 0 : 55;
            float foot = isNorth ? .485f : .935f;
            float z = isNorth ? 78.08f : -28.48f;
            var aim = isNorth ? new Vector3(0, 2.12f, 83.32f) : new Vector3(55, 2.74f, -20.42f);
            string site = isNorth ? "nt1" : "d2";
            Place(app, new Vector3(center, foot+.014f, z));
            float deadline = Time.realtimeSinceStartup+24;
            while (!(isNorth ? north.Bound : east.Bound) && Time.realtimeSinceStartup < deadline) yield return null;
            if (!(isNorth ? north.Bound : east.Bound) || !GameObject.Find(isNorth ? ApprovedTablet : ApprovedEast))
                throw new InvalidOperationException($"Worship art is not loaded at the {site} porch.");
            foreach (var (offset, label) in new[] { (0f, "center"), (.67f, "east"), (-.67f, "west") })
            {
                var move = WalkWorshipAisle(app, motor, new Vector2(center+offset,z), foot);
                while (move.MoveNext()) yield return null;
                var actor = app.actor.transform.position;
                var gaze = aim - (actor+Vector3.up*1.65f);
                app.Follow.Yaw = Mathf.Atan2(gaze.x, gaze.z)*Mathf.Rad2Deg;
                app.Follow.Pitch = -Mathf.Atan2(gaze.y, new Vector2(gaze.x, gaze.z).magnitude)*Mathf.Rad2Deg;
                for (int i=0; i<30; i++) yield return null;
                var camera = app.view.transform.position;
                if (camera.z > (isNorth ? 78.8f : -27.72f))
                    throw new InvalidOperationException($"Expected the player camera outside the {site} door, saw {camera:F3}.");
                rows.Add(FormattableString.Invariant($"{site},{label},{actor.x:F3},{actor.y:F3},{actor.z:F3},{camera.x:F3},{camera.y:F3},{camera.z:F3},{app.Follow.ActualDistance:F3}"));
                Picture(app.view, $"worship-public-{site}-{label}", 1440, 810);
            }
        }
        File.WriteAllLines(Evidence+"approved-worship-porches.csv", rows);
        Debug.Log("WORSHIP PORCH REVIEW COMPLETE. Six through-door views using the player camera.");
    }

    static IEnumerator ReviewApprovedWorshipAisles(UXApp app)
    {
        var rows = new List<string> { "site,checkpoint,x,y,z" };
        var motor = new LocalMotor(app.actor) { Speed = 2.0f };
        var north = UnityEngine.Object.FindAnyObjectByType<NorthHallResidency>();
        var east = UnityEngine.Object.FindAnyObjectByType<EastHallStream>();
        if (!CanShowWorship()) throw new InvalidOperationException("The Editor worship menu was unavailable in MP1Visit.");
        var outside = app.actor.transform.position;
        var orbit = new Vector2(app.Follow.Yaw, app.Follow.Pitch);
        ShowNorthWorship();
        if (Vector3.Distance(app.actor.transform.position, NorthWorshipPreviewPoint) > .01f)
            throw new InvalidOperationException("The NT1 Editor menu did not move the visitor to the preview.");
        float end = Time.realtimeSinceStartup + 22;
        while (!north.Bound && Time.realtimeSinceStartup < end) yield return null;
        var tablet = GameObject.Find(ApprovedTablet);
        if (!north.Bound || !tablet || tablet.scene.path != NorthDetail)
            throw new InvalidOperationException("NT1 interior preview did not stream.");
        RecordWorshipPoint(rows, app, "NT1", "preview_start");
        var move = ProbeWorshipStop(app, motor, 82.39f, "NT1 front table");
        while (move.MoveNext()) yield return null;
        RecordWorshipPoint(rows, app, "NT1", "front_table_contact");
        var northRoute = new Vector2[] { new(0, 81.45f), new(1.59f, 81.45f), new(1.59f, 83.22f), new(1.59f, 80.65f), new(0, 80.65f) };
        foreach (var point in northRoute)
        {
            move = WalkWorshipAisle(app, motor, point, .475f);
            while (move.MoveNext()) yield return null;
            RecordWorshipPoint(rows, app, "NT1", "walk");
        }
        ShowEastWorship();
        if (Vector3.Distance(app.actor.transform.position, EastWorshipPreviewPoint) > .01f)
            throw new InvalidOperationException("The D2 Editor menu did not move the visitor to the preview.");
        end = Time.realtimeSinceStartup + 24;
        while (!east.Bound && Time.realtimeSinceStartup < end) yield return null;
        var altar = GameObject.Find(ApprovedEast);
        if (!east.Bound || !altar || altar.scene.path != EastWorshipScene)
            throw new InvalidOperationException("D2 interior preview did not stream.");
        RecordWorshipPoint(rows, app, "D2", "preview_start");
        move = ProbeWorshipStop(app, motor, -22.857f, "D2 front table");
        while (move.MoveNext()) yield return null;
        RecordWorshipPoint(rows, app, "D2", "front_table_contact");
        var eastApproach = new Vector2[] { new(55, -24.25f), new(56.52f, -24.25f), new(56.52f, -21.60f), new(55, -21.60f) };
        foreach (var point in eastApproach)
        {
            move = WalkWorshipAisle(app, motor, point, .925f);
            while (move.MoveNext()) yield return null;
            RecordWorshipPoint(rows, app, "D2", "walk");
        }
        move = ProbeWorshipStop(app, motor, -20.885f, "D2 stone platform");
        while (move.MoveNext()) yield return null;
        RecordWorshipPoint(rows, app, "D2", "stone_platform_contact");
        var eastReturn = new Vector2[] { new(55, -21.63f), new(56.52f, -21.63f), new(56.52f, -25.80f), new(55, -25.80f) };
        foreach (var point in eastReturn)
        {
            move = WalkWorshipAisle(app, motor, point, .925f);
            while (move.MoveNext()) yield return null;
            RecordWorshipPoint(rows, app, "D2", "return");
        }
        ReturnFromWorship();
        if (Vector3.Distance(app.actor.transform.position, outside) > .01f ||
            Vector2.Distance(new Vector2(app.Follow.Yaw, app.Follow.Pitch), orbit) > .01f)
            throw new InvalidOperationException("The Editor menu did not restore the starting position and camera.");
        RecordWorshipPoint(rows, app, "MP1", "editor_return");
        File.WriteAllLines(Evidence+"approved-worship-aisles.csv", rows);
        Debug.Log("APPROVED WORSHIP AISLES COMPLETE. Editor preview and return, two circuits, three physical stops verified.");
    }

    static void RecordWorshipPoint(List<string> rows, UXApp app, string site, string checkpoint)
    {
        var at = app.actor.transform.position;
        rows.Add(FormattableString.Invariant($"{site},{checkpoint},{at.x:F3},{at.y:F3},{at.z:F3}"));
    }

    static IEnumerator ProbeWorshipStop(UXApp app, LocalMotor motor, float front, string label)
    {
        for (int i = 0; i < 140; i++)
        {
            motor.SetIntent(Vector2.up, 0);
            motor.Tick(1f/60);
            if (i % 8 == 0) yield return null;
        }
        motor.HardStop();
        float distance = front-app.actor.transform.position.z;
        if (distance < .05f || distance > app.actor.radius + .18f)
            throw new InvalidOperationException($"{label}: stop {distance:F3} m from the front surface.");
    }

    static IEnumerator WalkWorshipAisle(UXApp app, LocalMotor motor, Vector2 goal, float height)
    {
        for (int i = 0; i < 230; i++)
        {
            var at = app.actor.transform.position;
            var offset = goal - new Vector2(at.x, at.z);
            if (offset.magnitude < .064f && Mathf.Abs(at.y-height) < .08f)
            {
                motor.HardStop();
                yield break;
            }
            motor.SetIntent(Vector2.ClampMagnitude(offset*2.9f, 1), 0);
            motor.Tick(1f/60);
            if (i % 8 == 0) yield return null;
        }
        throw new InvalidOperationException($"Interior route could not reach {goal:F2} from {app.actor.transform.position:F3}.");
    }
}
