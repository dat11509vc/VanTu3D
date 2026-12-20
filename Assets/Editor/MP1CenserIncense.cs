using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using VanTu.UX00R02B;

public static partial class MP1InteriorCompletion
{
    const string IncenseChild = "MP1 | Incense and ash in the tripod censer";
    const float AshHeight = .982f;

    public static void InstallCenserIncense()
    {
        var scene = EditorSceneManager.OpenScene(Scene);
        var altar = CurrentAltar();
        if (altar.Find(IncenseChild)) throw new InvalidOperationException("Incense dressing already exists.");
        var filter = altar.Find(YaleChild).GetComponentsInChildren<MeshFilter>()
            .Single(item => item.name.EndsWith("_LOD0", StringComparison.Ordinal));
        var renderer = filter.GetComponent<MeshRenderer>();
        int slot = Array.FindIndex(renderer.sharedMaterials, material => material.name == "SanctuaryYaleCenser");
        var rim = CenserSection(filter, altar, slot);
        Vector2 center = (new Vector2(rim.Min(p => p.x), rim.Min(p => p.y)) +
                          new Vector2(rim.Max(p => p.x), rim.Max(p => p.y))) * .5f;

        // Sample from the cavity outwards so the ash meets the inner wall of the scan.
        var vertices = new List<Vector3> { new(center.x, AshHeight, center.y) };
        var ash = new List<int>();
        const int points = 32;
        for (int index = 0; index < points; index++)
        {
            float angle = index * 2 * Mathf.PI / points;
            Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
            float wall = float.PositiveInfinity;
            for (int edge = 0; edge < rim.Count; edge += 2)
            {
                Vector2 segment = rim[edge+1] - rim[edge];
                Vector2 origin = rim[edge] - center;
                float cross = Cross(direction, segment);
                if (Mathf.Abs(cross) < .000001f) continue;
                float distance = Cross(origin, segment) / cross;
                float fraction = Cross(origin, direction) / cross;
                if (distance > .016f && fraction >= 0 && fraction <= 1)
                    wall = Mathf.Min(wall, distance);
            }
            if (wall < .025f || wall > .085f) throw new InvalidOperationException("Invalid ash opening radius.");
            Vector2 point = center + direction * (wall + .001f);
            vertices.Add(new Vector3(point.x, AshHeight, point.y));
            ash.AddRange(new[] { 0, 1+(index+1)%points, 1+index });
        }

        var sticks = new List<int>();
        var charred = new List<int>();
        foreach (var entry in new[] { (-.013f, .004f, .120f, -.018f, .001f),
                                      (.000f, -.009f, .159f, .005f, -.008f),
                                      (.015f, .008f, .102f, .014f, .007f) })
        {
            var foot = new Vector3(center.x+entry.Item1, AshHeight-.003f, center.y+entry.Item2);
            var crown = foot + new Vector3(entry.Item4, entry.Item3, entry.Item5);
            Vector3 burntStart = crown - (crown-foot).normalized * .012f;
            Cylinder(vertices, sticks, foot, burntStart, .00185f);
            Cylinder(vertices, charred, burntStart, crown, .00185f);
        }

        var mesh = new Mesh { name = "Tripod censer fitted ash and incense", subMeshCount = 3 };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(ash, 0);
        mesh.SetTriangles(sticks, 1);
        mesh.SetTriangles(charred, 2);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, FinalSanctuaryFolder + "CenserIncense.asset");
        var decoration = new GameObject(IncenseChild);
        decoration.transform.SetParent(altar, false);
        decoration.AddComponent<MeshFilter>().sharedMesh = mesh;
        var visuals = decoration.AddComponent<MeshRenderer>();
        visuals.sharedMaterials = new[] {
            CreateIncenseMaterial("CenserAsh", new Color(.16f, .14f, .12f)),
            CreateIncenseMaterial("CenserIncenseWood", new Color(.21f, .067f, .032f)),
            CreateIncenseMaterial("CenserIncenseChar", new Color(.080f, .070f, .059f))
        };
        visuals.shadowCastingMode = ShadowCastingMode.Off;
        ValidateCenserIncense(decoration);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save censer incense.");
    }

    static List<Vector2> CenserSection(MeshFilter filter, Transform altar, int slot)
    {
        using var snapshot = MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh);
        var data = snapshot[0];
        using var positions = new NativeArray<Vector3>(data.vertexCount, Allocator.Temp);
        using var indices = new NativeArray<int>(data.GetSubMesh(slot).indexCount, Allocator.Temp);
        data.GetVertices(positions);
        data.GetIndices(indices, slot, true);
        Matrix4x4 toAltar = altar.worldToLocalMatrix * filter.transform.localToWorldMatrix;
        var vertices = new Vector3[data.vertexCount];
        for (int i = 0; i < vertices.Length; i++) vertices[i] = toAltar.MultiplyPoint3x4(positions[i]);
        var cut = new List<Vector2>();
        for (int i=0; i<indices.Length; i+=3)
        {
            for (int side=0; side<3; side++)
            {
                Vector3 a=vertices[indices[i+side]], b=vertices[indices[i+(side+1)%3]];
                if ((a.y > AshHeight) == (b.y > AshHeight)) continue;
                var point = Vector3.Lerp(a,b,(AshHeight-a.y)/(b.y-a.y));
                cut.Add(new Vector2(point.x, point.z));
            }
        }
        if (cut.Count < 24 || cut.Count%2 != 0) throw new InvalidOperationException("No usable horizontal censer section.");
        return cut;
    }

    static float Cross(Vector2 a, Vector2 b) => a.x*b.y-a.y*b.x;

    static void Cylinder(List<Vector3> vertices, List<int> faces, Vector3 start, Vector3 end, float radius)
    {
        const int sides=8;
        int first=vertices.Count;
        Vector3 axis=(end-start).normalized;
        Vector3 x=Vector3.Cross(axis,Vector3.forward).normalized*radius;
        Vector3 z=Vector3.Cross(axis,x);
        for (int i=0;i<sides;i++)
        {
            float angle=i*2*Mathf.PI/sides;
            Vector3 offset=x*Mathf.Cos(angle)+z*Mathf.Sin(angle);
            vertices.Add(start+offset);
            vertices.Add(end+offset);
        }
        for (int i=0;i<sides;i++)
        {
            int a=first+i*2, b=first+((i+1)%sides)*2;
            faces.AddRange(new[]{a,b,b+1,a,b+1,a+1});
        }
        for (int i=1;i<sides-1;i++)
        {
            faces.AddRange(new[]{first,first+(i+1)*2,first+i*2,
                                 first+1,first+i*2+1,first+(i+1)*2+1});
        }
    }

    static Material CreateIncenseMaterial(string name, Color color)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", .09f);
        AssetDatabase.CreateAsset(material, FinalSanctuaryFolder + name + ".mat");
        return material;
    }

    static void ValidateCenserIncense(GameObject dressing)
    {
        var mesh = dressing.GetComponent<MeshFilter>().sharedMesh;
        if (mesh.vertexCount != 129 || mesh.subMeshCount != 3 || dressing.GetComponent<Collider>() ||
            Mathf.Abs(mesh.bounds.min.y - (AshHeight-.003f)) > .001f)
            throw new InvalidOperationException("Invalid incense or ash geometry.");
        Debug.Log("Censer incense: three static sticks fitted to the ash inside the licensed scan.");
    }

    public static void ReviewCenserIncense() => Review("censer-incense");

    static IEnumerator CompareCenserIncense(UXApp app)
    {
        var altar = CurrentAltar();
        var dressing = altar.Find(IncenseChild).gameObject;
        ValidateCenserIncense(dressing);
        var position = altar.TransformPoint(dressing.GetComponent<MeshFilter>().sharedMesh.bounds.center);
        var camera = app.view;
        foreach (bool visible in new[] { false, true })
        {
            dressing.SetActive(visible);
            yield return null;
            camera.transform.position = position + new Vector3(.42f,.33f,-.88f);
            camera.transform.LookAt(position);
            camera.fieldOfView = 36f;
            Picture(camera, "censer-incense-close-" + (visible ? "after" : "before"), 1440, 810);
        }

        var comparison = CompareSanctuaryFurnishing(app, dressing, "censer-incense");
        while (comparison.MoveNext()) yield return comparison.Current;
    }
}