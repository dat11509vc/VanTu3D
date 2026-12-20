using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using Unity.Collections;
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using VanTu.UX00R02B;

public static partial class MP1InteriorCompletion
{
    const string PublicRoomFolder = "Assets/VisitorService/PublicRoom";
    const string GuestBuilding = "MP1 | eastern visitor service";
    const string GuestRoom = "VS | public reception room";
    const string GuestDoor = "VS | guest inner doors";
    const float DoorX = 60.79f, SouthJamb = -120.97f, NorthJamb = -118.95f, GuestFloor = .45f;
    const float GuestRear = 67.38f, RoomSouth = -126.86f, RoomNorth = -117.13f, GuestCeiling = 3.57f;

    public static void InstallAndReviewPublicGuestRoom()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var table = PrepareGuestFurniture("chinese_tea_table");
        var stool = PrepareGuestFurniture("chinese_stool");
        var scene = EditorSceneManager.OpenScene(Scene);
        var outer = GameObject.Find(GuestBuilding).transform;
        var facade = outer.Find("Rendered service walls and doors");
        var closed = outer.Find(GuestDoor).GetComponent<BoxCollider>();
        var app = UnityEngine.Object.FindAnyObjectByType<UXApp>();
        if (!facade || !closed || !app) throw new InvalidOperationException("Missing guest building.");
        var existing = outer.Find(GuestRoom);
        Bounds[] previous = existing ? existing.GetComponentsInChildren<BoxCollider>()
            .Where(c => c.name.StartsWith("Guest ") || c.name == "Reception staff boundary")
            .Select(c => c.bounds).ToArray() : Array.Empty<Bounds>();
        if (existing) UnityEngine.Object.DestroyImmediate(existing.gameObject);
        var room = new GameObject(GuestRoom).transform;
        room.SetParent(outer, false);
        room.position = Vector3.zero;
        var doorBounds = new Bounds(closed.transform.TransformPoint(closed.center),
            Vector3.Scale(closed.size,closed.transform.lossyScale));

        var facadeRenderer = facade.GetComponent<MeshRenderer>();
        var finishes = facadeRenderer.sharedMaterials;
        OpenGuestDoor(facade.GetComponent<MeshFilter>(), room, finishes, doorBounds);
        var architectureVolumes = BuildGuestRoom(room, finishes);
        Physics.SyncTransforms();
        var entranceVolumes = room.GetComponentsInChildren<BoxCollider>()
            .Where(c => c.name.StartsWith("Guest leaf ") || c.name.StartsWith("Guest jamb ")).Select(c => c.bounds);

        var guards = app.view.GetComponents<RestPavilionCamera>();
        var screen = outer.Find("VS | lobby screen").GetComponent<BoxCollider>().bounds;
        bool SameVolume(Bounds a, Bounds b) =>
            (a.center-b.center).sqrMagnitude < .001f && (a.size-b.size).sqrMagnitude < .001f;
        var guard = guards.Single(g => g.volumes.Any(v => SameVolume(v,screen)));
        guard.volumes = guard.volumes.Where(v => !SameVolume(v,doorBounds) &&
                !previous.Any(p => SameVolume(v,p)) && !architectureVolumes.Any(p => SameVolume(v,p)))
            .Concat(entranceVolumes).Concat(architectureVolumes).ToArray();
        guard.closeCutawayDistance = 1.45f;
        closed.enabled = false;

        PlaceGuestFurniture(room, table, "Bàn trà", 2508, new Vector3(64.68f,GuestFloor,-123.40f), 1f, 0f);
        PlaceGuestFurniture(room, stool, "Đôn gỗ phía Nam", 1090, new Vector3(64.68f,GuestFloor,-124.16f), .52f, 0f);
        PlaceGuestFurniture(room, stool, "Đôn gỗ phía Bắc", 1090, new Vector3(64.68f,GuestFloor,-122.64f), .52f, 180f);
        PlaceGuestFurniture(room, table, "Bàn trà bên cửa sổ Bắc", 2508, new Vector3(64.2f,GuestFloor,-118.13f), 1f, 90f);
        PlaceGuestFurniture(room, stool, "Đôn gỗ tây cửa sổ Bắc", 1090, new Vector3(63.42f,GuestFloor,-118.13f), .52f, 90f);
        PlaceGuestFurniture(room, stool, "Đôn gỗ đông cửa sổ Bắc", 1090, new Vector3(64.98f,GuestFloor,-118.13f), .52f, 270f);
        AddGuestDaylight(room);
        CheckGuestVolume(room);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save public reception room.");
        WriteGuestFurnitureNotice();
        Review("public-guest-room");
    }

    public static void ReviewPublicGuestRoom() => Review("public-guest-room");

    static void OpenGuestDoor(MeshFilter filter, Transform room, Material[] materials, Bounds closed)
    {
        const string oldPath = "Assets/VisitorService/Rendered service walls and doors.asset";
        var source = AssetDatabase.LoadAssetAtPath<Mesh>(oldPath);
        using var snapshot = MeshUtility.AcquireReadOnlyMeshData(source);
        var data = snapshot[0];
        if (materials.Length != 7 || source.subMeshCount != materials.Length || !materials[2].name.Contains("Deepwood"))
            throw new InvalidOperationException("Unexpected facade source materials.");
        using var vertices = new NativeArray<Vector3>(data.vertexCount,Allocator.Temp);
        using var normals = new NativeArray<Vector3>(data.vertexCount,Allocator.Temp);
        using var uv = new NativeArray<Vector2>(data.vertexCount,Allocator.Temp);
        data.GetVertices(vertices);
        data.GetNormals(normals);
        data.GetUVs(0,uv);
        Matrix4x4 basis = filter.transform.localToWorldMatrix;
        Vector3[] world = vertices.ToArray().Select(p=>basis.MultiplyPoint3x4(p)).ToArray();
        var retain = new List<int>[source.subMeshCount];
        var opened = new List<int>[2, source.subMeshCount];
        int removed=0;
        bool InLeaf(Vector3 p) => p.x >= 60.608f && p.x <= 60.902f &&
            p.y >= GuestFloor-.001f && p.y <= 3.081f && p.z >= SouthJamb-.001f && p.z <= NorthJamb+.001f;
        for (int slot=0;slot<source.subMeshCount;slot++)
        {
            retain[slot]=new List<int>();
            for (int side=0;side<2;side++) opened[side,slot]=new List<int>();
            using var indices=new NativeArray<int>(data.GetSubMesh(slot).indexCount,Allocator.Temp);
            data.GetIndices(indices,slot,true);
            for(int i=0;i<indices.Length;i+=3)
            {
                int a=indices[i], b=indices[i+1], c=indices[i+2];
                if (!InLeaf(world[a]) || !InLeaf(world[b]) || !InLeaf(world[c]))
                {
                    retain[slot].Add(a); retain[slot].Add(b); retain[slot].Add(c);
                    continue;
                }
                removed++;
                // The closed pair uses a single slab behind the decorated
                // leaf faces. Build two slabs to back those same face panels.
                if (slot==2) continue;
                float mid=(world[a].z+world[b].z+world[c].z)/3f;
                var sideIndices=opened[mid < (SouthJamb+NorthJamb)*.5f ? 0 : 1,slot];
                sideIndices.Add(a); sideIndices.Add(b); sideIndices.Add(c);
            }
        }
        if (removed<70 || removed>450) throw new InvalidOperationException("Unexpected guest leaf triangle set: " + removed);
        var facade = new Mesh { name="Visitor service wall with open guest doorway", indexFormat=IndexFormat.UInt32 };
        facade.SetVertices(vertices);
        facade.SetNormals(normals);
        facade.SetUVs(0,uv);
        facade.subMeshCount=retain.Length;
        for(int slot=0;slot<retain.Length;slot++) facade.SetTriangles(retain[slot],slot,false);
        facade.bounds=source.bounds;
        filter.sharedMesh=StoreGuestMesh(facade,"GuestFacadeOpen");

        var jamb = new Assembly();
        foreach(float z in new[] {SouthJamb,NorthJamb})
            jamb.Beam(new Vector3(DoorX,GuestFloor,z),new Vector3(DoorX,3.045f,z),.32f,.11f,.012f);
        jamb.Beam(new Vector3(DoorX,3.037f,SouthJamb-.065f),new Vector3(DoorX,3.037f,NorthJamb+.065f),.32f,.10f,.011f);
        jamb.Store(room,"Guest doorway timber frame",materials[5],PublicRoomFolder);

        for(int side=0;side<2;side++)
        {
            float edge=side==0 ? SouthJamb : NorthJamb;
            float hingeZ=edge+(side==0 ? .011f : -.011f);
            Vector3 hinge = new Vector3(DoorX,0,hingeZ);
            Quaternion turn = Quaternion.Euler(0,side==0 ? 90f : -90f,0);
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<Vector2>();
            var triangleGroups = new List<int>[source.subMeshCount];
            for(int slot=0;slot<source.subMeshCount;slot++)
            {
                var result = triangleGroups[slot] = new List<int>();
                foreach(int index in opened[side,slot])
                {
                    result.Add(v.Count);
                    v.Add(turn*(world[index]-hinge)+hinge-room.position);
                    n.Add(turn*basis.MultiplyVector(normals[index]).normalized);
                    t.Add(uv[index]);
                }
            }
            if(v.Count<110) throw new InvalidOperationException("Missing leaf trim " + side);
            var leaf = new Mesh { name="Open guest leaf panel "+side };
            leaf.SetVertices(v); leaf.SetNormals(n); leaf.SetUVs(0,t);
            leaf.subMeshCount=source.subMeshCount;
            for(int slot=0;slot<triangleGroups.Length;slot++) leaf.SetTriangles(triangleGroups[slot],slot,true);
            var details = new GameObject("Open leaf original panels "+side);
            details.transform.SetParent(room,false);
            details.AddComponent<MeshFilter>().sharedMesh=StoreGuestMesh(leaf,"GuestLeafPanels"+side);
            details.AddComponent<MeshRenderer>().sharedMaterials=materials;
            var core = new Assembly();
            core.Beam(new Vector3(DoorX+.007f,1.755f,hingeZ),new Vector3(DoorX+.997f,1.755f,hingeZ),.18f,2.61f,.009f);
            core.Store(room,"Open guest leaf timber backing "+side,materials[2],PublicRoomFolder);
            RoomContact(room,"Guest leaf "+side,new Bounds(new Vector3(DoorX+.499f,1.755f,hingeZ),new Vector3(1.012f,2.62f,.202f)));
            RoomContact(room,"Guest jamb "+side,new Bounds(new Vector3(DoorX,1.747f,edge),new Vector3(.32f,2.595f,.11f)));
        }
        Debug.Log($"PUBLIC ROOM: opened both timber leaves, retained original frame and facade, extracted {removed} door triangles.");
        if (Mathf.Abs(closed.size.z - 2.02f) > .02f)
            throw new InvalidOperationException("Wrong doorway collider.");
    }

    static Mesh StoreGuestMesh(Mesh mesh,string name)
    {
        string path=$"{PublicRoomFolder}/{name}.asset";
        var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!old)
        {
            AssetDatabase.CreateAsset(mesh,path);
            return mesh;
        }
        EditorUtility.CopySerialized(mesh,old);
        UnityEngine.Object.DestroyImmediate(mesh);
        return old;
    }

    static Bounds[] BuildGuestRoom(Transform room,Material[] materials)
    {
        const float end=67.40f, begin=60.86f;
        var wall = new Assembly();
        wall.Beam(new Vector3(GuestRear,2.005f,RoomSouth-.015f),new Vector3(GuestRear,2.005f,RoomNorth+.015f),.22f,3.11f,.009f);
        wall.Store(room,"Reception plaster partition",materials[4],PublicRoomFolder);
        var timber = new Assembly();
        // Three timber bays on the reception side. The timber separates the
        // public room from the service bay without adding an extra entrance.
        for(int i=0;i<=3;i++)
        {
            float z = Mathf.Lerp(RoomSouth+.13f,RoomNorth-.13f,i/3f);
            timber.Beam(new Vector3(GuestRear-.141f,GuestFloor,z),new Vector3(GuestRear-.141f,GuestCeiling,z),.19f,.23f,.016f);
        }
        foreach(float y in new[] {.62f,2.65f,3.36f})
            timber.Beam(new Vector3(GuestRear-.147f,y,RoomSouth),new Vector3(GuestRear-.147f,y,RoomNorth),.18f,.13f,.012f);
        foreach(float x in new[] {61.02f,63.10f,65.21f,67.24f})
            timber.Beam(new Vector3(x,3.44f,RoomSouth),new Vector3(x,3.44f,RoomNorth),.26f,.27f,.016f);
        timber.Store(room,"Reception timber ties and lining",materials[5],PublicRoomFolder);
        var wood = new Assembly();
        // Boards sit above ties. The underside is flush across the guest bay.
        for(int row=0;row<16;row++)
        {
            float x=Mathf.Lerp(begin,end,(row+.5f)/16);
            wood.Beam(new Vector3(x,GuestCeiling+.046f,RoomSouth),new Vector3(x,GuestCeiling+.046f,RoomNorth),
                (end-begin)/16-.004f,.12f,.008f);
        }
        for(int i=0;i<3;i++)
        for(int slat=1;slat<13;slat++)
        {
            float z=Mathf.Lerp(RoomSouth+.13f,RoomNorth-.13f,(i+slat/13f)/3f);
            wood.Beam(new Vector3(GuestRear-.151f,2.71f,z),new Vector3(GuestRear-.151f,3.32f,z),.047f,.065f,.006f);
        }
        wood.Store(room,"Reception wood ceiling and transom",materials[6],PublicRoomFolder);

        var partition=new Bounds(new Vector3(GuestRear-.05f,2.011f,(RoomSouth+RoomNorth)*.5f),
            new Vector3(.36f,3.142f,RoomNorth-RoomSouth+.032f));
        var ceiling=new Bounds(new Vector3((begin+end)*.5f,4.74f,(RoomSouth+RoomNorth)*.5f),
            new Vector3(end-begin,2.8f,RoomNorth-RoomSouth));
        RoomContact(room,"Reception staff boundary",partition);
        RoomContact(room,"Reception overhead timber",new Bounds(new Vector3((begin+end)*.5f,3.53f,(RoomSouth+RoomNorth)*.5f),
            new Vector3(end-begin,.44f,RoomNorth-RoomSouth)));
        return new[] { partition,ceiling };
    }

    static BoxCollider RoomContact(Transform parent,string name,Bounds bounds)
    {
        var ob=new GameObject(name);
        ob.transform.SetParent(parent,false);
        ob.transform.position=bounds.center;
        ob.layer=10;
        var trigger=ob.AddComponent<BoxCollider>();
        trigger.size=bounds.size;
        return trigger;
    }

    static void AddGuestDaylight(Transform room)
    {
        var source = new GameObject("Guest room | reflected afternoon light").AddComponent<Light>();
        source.transform.SetParent(room,false);
        source.transform.position = new Vector3(59.0f,2.64f,-119.92f);
        source.transform.LookAt(new Vector3(64.0f,1.42f,-121.20f));
        source.type = LightType.Spot;
        source.range = 9.5f;
        source.spotAngle = 113f;
        source.innerSpotAngle = 79f;
        source.color = new Color(1f,.982f,.95f);
        source.intensity = 7.2f;
        source.shadows = LightShadows.None;
    }

    static GameObject PrepareGuestFurniture(string id)
    {
        string stem=PublicRoomFolder+"/"+id;
        var importer=(ModelImporter)AssetImporter.GetAtPath(stem+".fbx");
        if(!importer) throw new InvalidOperationException("Missing selected furniture: "+id);
        if(importer.importAnimation || importer.importCameras || importer.weldVertices)
        {
            importer.importAnimation=false;
            importer.importCameras=false;
            importer.importLights=false;
            importer.weldVertices=false;
            importer.importNormals=ModelImporterNormals.Import;
            importer.SaveAndReimport();
        }

        string normalPath=stem+"_nor_gl_1k.jpg";
        string packedPath=stem+"_unity_arm.png";
        var normal=(TextureImporter)AssetImporter.GetAtPath(normalPath);
        var packed=(TextureImporter)AssetImporter.GetAtPath(packedPath);
        if(normal.textureType!=TextureImporterType.NormalMap)
        {
            normal.textureType=TextureImporterType.NormalMap;
            normal.SaveAndReimport();
        }
        if(packed.sRGBTexture)
        {
            packed.sRGBTexture=false;
            packed.SaveAndReimport();
        }
        var material=AssetDatabase.LoadAssetAtPath<Material>(stem+".mat");
        if(!material)
        {
            material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=id};
            AssetDatabase.CreateAsset(material,stem+".mat");
        }
        var map=AssetDatabase.LoadAssetAtPath<Texture2D>(packedPath);
        material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(stem+"_diff_1k.jpg"));
        material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
        material.SetTexture("_MetallicGlossMap",map);
        material.SetTexture("_OcclusionMap",null);
        material.EnableKeyword("_NORMALMAP");
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        material.DisableKeyword("_OCCLUSIONMAP");
        material.SetFloat("_Smoothness",1f);
        material.SetFloat("_Cull",0);
        EditorUtility.SetDirty(material);
        return AssetDatabase.LoadAssetAtPath<GameObject>(stem+".fbx");
    }

    static void PlaceGuestFurniture(Transform room,GameObject source,string name,int triangles,Vector3 foot,float scale,float yaw)
    {
        var instance=(GameObject)PrefabUtility.InstantiatePrefab(source,room);
        instance.name=name;
        instance.transform.localScale *= scale;
        instance.transform.rotation=Quaternion.Euler(0,yaw,0)*instance.transform.rotation;
        instance.transform.position=foot;
        var renderer=instance.GetComponentsInChildren<MeshRenderer>().Single();
        var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;
        if(mesh.GetIndexCount(0)/3!=triangles)throw new InvalidOperationException("Furniture mesh did not retain its triangle count.");
        renderer.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(PublicRoomFolder+"/"+source.name+".mat");
        var b=renderer.bounds;
        instance.transform.position+=new Vector3(foot.x-b.center.x,foot.y-b.min.y,foot.z-b.center.z);
        b=renderer.bounds;
        if(Mathf.Abs(b.min.y-GuestFloor)>.002f || b.size.y<.29f || b.size.y>.54f)
            throw new InvalidOperationException("Furniture did not land on the reception floor: "+b);
        RoomContact(room,"Contact "+name,b);
        Debug.Log($"PUBLIC ROOM {name}: {triangles} original triangles, bounds {b.size:F3}, floor {b.min.y:F3} m.");
    }

    static void CheckGuestVolume(Transform room)
    {
        Physics.SyncTransforms();
        var doorway=new Ray(new Vector3(60.1f,1.35f,-119.96f),Vector3.right);
        if(Physics.Raycast(doorway,out var hit,2f,1<<10,QueryTriggerInteraction.Ignore))
            throw new InvalidOperationException("Guest opening still has an obstruction: "+hit.collider.name);
        var boundary=room.Find("Reception staff boundary").GetComponent<BoxCollider>();
        if(!boundary.Raycast(new Ray(new Vector3(66f,1.30f,-119.96f),Vector3.right),out _,2f))
            throw new InvalidOperationException("Staff side is accessible from the guest room.");
    }

    static void WriteGuestFurnitureNotice()
    {
        const string notices="Assets/StreamingAssets/ThirdPartyNotices.txt";
        const string heading="Chinese Tea Table and Chinese Stool — Kirill Sannikov / Poly Haven";
        if(File.ReadAllText(notices).Contains(heading))return;
        File.AppendAllText(notices,"\n"+heading+"\nhttps://polyhaven.com/a/chinese_tea_table\n"+
            "https://polyhaven.com/a/chinese_stool\nCC0 1.0 https://creativecommons.org/publicdomain/zero/1.0/\n"+
            "Original forms, UVs and surfaces imported from the 1K glTF releases. Instance transforms and Unity PBR channel encoding.\n");
    }

    static IEnumerator ComparePublicGuestRoom(UXApp app)
    {
        var outer=GameObject.Find(GuestBuilding).transform;
        var room=outer.Find(GuestRoom);
        if(!room || outer.Find(GuestDoor).GetComponent<BoxCollider>().enabled || !outer.Find("VS | staff doors").GetComponent<BoxCollider>().enabled)
            throw new InvalidOperationException("Saved scene did not preserve guest and staff access roles.");
        string PathOf(string name)=>AssetDatabase.GetAssetPath(room.Find(name).GetComponentInChildren<MeshFilter>().sharedMesh);
        if(new[] {"Bàn trà","Bàn trà bên cửa sổ Bắc"}.Any(n=>PathOf(n)!=PublicRoomFolder+"/chinese_tea_table.fbx") ||
            new[] {"Đôn gỗ phía Nam","Đôn gỗ phía Bắc","Đôn gỗ tây cửa sổ Bắc","Đôn gỗ đông cửa sổ Bắc"}
                .Any(n=>PathOf(n)!=PublicRoomFolder+"/chinese_stool.fbx"))
            throw new InvalidOperationException("Saved room did not reference the selected assets.");

        app.TestMode=true;
        app.Prefs.movementSpeed=3.2f;
        app.Prefs.hud=true;
        app.OverrideViewport(1440,810,new Rect(0,0,1440,810));
        var actor=app.actor.transform;
        Place(app,new Vector3(47f,.253f,26.45f-148));
        actor.rotation=Quaternion.LookRotation(Vector3.right);
        app.Follow.Yaw=90; app.Follow.Pitch=10;
        yield return null;

        var target=RenderTexture.GetTemporary(1440,810,24);
        app.view.targetTexture=target;
        var marks=new List<string>{"stage,x,site_z,y,metres"};
        float distance=0;
        Vector3 last=actor.position;
        float cameraGap=float.PositiveInfinity;
        int cameraSamples=0;
        var contacts=room.GetComponentsInChildren<BoxCollider>().Select(c=>c.bounds).ToArray();
        var nearCorners=new[]{new Vector2(.01f,.01f),new Vector2(.01f,.99f),new Vector2(.99f,.01f),new Vector2(.99f,.99f)};
        void RecordFrame()
        {
            float step=Vector3.Distance(last,actor.position);
            if(step>.37f)throw new InvalidOperationException("Discontinuous guest route.");
            distance+=step;
            last=actor.position;
            var camera=app.view;
            if(actor.position.x<60.15f || actor.position.x>GuestRear) return;
            foreach(var uv in nearCorners)
            {
                var point=camera.ViewportToWorldPoint(new Vector3(uv.x,uv.y,camera.nearClipPlane));
                cameraGap=Mathf.Min(cameraGap,Mathf.Sqrt(contacts.Min(b=>b.SqrDistance(point))));
                cameraSamples++;
            }
        }
        Vector2 center=new Vector2(app.MoveRegion.xMin+app.MoveRegion.width*.45f,app.Usable.yMin+app.Usable.height*.25f);
        int finger=822;
        app.Router.Begin(finger,center);
        if(app.Router.Role(finger)!=PointerRole.Move)throw new InvalidOperationException("Review joystick was not engaged.");
        try
        {
            foreach(var stage in new (string name,float x,float z,float yaw,bool photo)[]{
                ("west-porch",54.5f,26.3f,90,true),("lobby",57.6f,26.3f,0,false),
                ("turn-screen",57.6f,29.78f,85,false),("inside-screen",59.75f,29.78f,140,false),
                ("doorway",60.24f,28.10f,90,true),("crossed",62.72f,28.10f,167,true),
                ("reception",65.55f,26.64f,178,true),("staff-divider",66.32f,28.46f,90,false),
                ("turn-around",65.83f,28.46f,270,true),
                ("back-door",62.1f,28.10f,270,false),("back-lobby",59.84f,28.10f,270,false),
                ("back-screen",59.75f,29.78f,270,false),("outside-screen",57.6f,29.78f,180,false),
                ("back-porch",57.6f,26.3f,270,false),("exit",54.45f,26.3f,270,true),
                ("north-steps",54.74f,32.75f,8,false),("north-link",54.75f,39.58f,8,true)
            })
            {
                var goal=new Vector2(stage.x,stage.z-148);
                Vector2 Delta()=>goal-new Vector2(actor.position.x,actor.position.z);
                float deadline=Time.unscaledTime+9f;
                while(Delta().magnitude>.085f && Time.unscaledTime<deadline)
                {
                    var direction=Delta().normalized;
                    var heading=Quaternion.Euler(0,-app.Follow.ViewYaw,0)*new Vector3(direction.x,0,direction.y);
                    float effort=Mathf.Clamp(Delta().magnitude/.46f,.21f,1f);
                    float raw=app.Router.DeadZone+(1-app.Router.DeadZone)*effort;
                    app.Router.Drag(finger,center+new Vector2(heading.x,heading.z)*app.Router.Radius*raw);
                    app.Router.Flush();
                    yield return null;
                    RecordFrame();
                }
                if(Delta().magnitude>.10f)throw new InvalidOperationException($"Blocked at {stage.name}; standing at {actor.position}.");
                if(stage.name=="staff-divider")
                {
                    float until=Time.unscaledTime+.85f;
                    while(Time.unscaledTime<until)
                    {
                        var heading=Quaternion.Euler(0,-app.Follow.ViewYaw,0)*Vector3.right;
                        app.Router.Drag(finger,center+new Vector2(heading.x,heading.z)*app.Router.Radius);
                        app.Router.Flush();
                        yield return null;
                        RecordFrame();
                    }
                    if(actor.position.x<66.6f || actor.position.x>67.12f)
                        throw new InvalidOperationException("Staff partition did not stop the actor at its near surface.");
                    Debug.Log($"PUBLIC ROOM STAFF PARTITION stopped at x={actor.position.x:F3}.");
                }
                app.Router.Drag(finger,center);
                app.Router.Flush();
                app.Motor.HardStop();
                marks.Add(FormattableString.Invariant($"{stage.name},{actor.position.x:F3},{actor.position.z+148:F3},{actor.position.y:F3},{distance:F3}"));
                if(!stage.photo)continue;
                app.Follow.Yaw+=Mathf.DeltaAngle(app.Follow.Yaw,stage.yaw);
                app.Follow.Pitch=stage.name=="reception" ? 19 : 10;
                float settle=Time.unscaledTime+.8f;
                while(Time.unscaledTime<settle)yield return null;
                SaveGuestFrame(target,stage.name);
            }
            if(distance < 40f || actor.position.x>55f || actor.position.z<39.44f-148)
                throw new InvalidOperationException("Did not return to the open public porch and north path.");
            if(cameraSamples<40 || cameraGap<.004f)
                throw new InvalidOperationException($"Camera near plane met a room collider. {cameraSamples} samples, min {cameraGap:F3} m.");
            Debug.Log($"PUBLIC ROOM CAMERA: {cameraSamples} near-plane corner samples, minimum room contact clearance {cameraGap:F3} m.");
        }
        finally
        {
            app.Router.End(finger,center,true);
            app.view.targetTexture=null;
            RenderTexture.ReleaseTemporary(target);
        }
        File.WriteAllLines(Evidence+"public-guest-room-route.csv",marks);
        Debug.Log($"PUBLIC ROOM ROUTE COMPLETE {distance:F2} m, both directions across the public threshold and out to the north path.");
        yield return null;
        var eye=app.view;
        eye.transform.position=new Vector3(62.06f,2.1f,-120.58f);
        eye.transform.LookAt(new Vector3(65.31f,1.36f,-122.58f));
        eye.fieldOfView=51f;
        Picture(eye,"public-guest-room-furniture",1440,810);
    }

    static void SaveGuestFrame(RenderTexture target,string label)
    {
        var previous=RenderTexture.active;
        var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
        try
        {
            RenderTexture.active=target;
            image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
            image.Apply();
            File.WriteAllBytes(Evidence+"Views/public-guest-room-"+label+".jpg",image.EncodeToJPG(92));
        }
        finally
        {
            RenderTexture.active=previous;
            UnityEngine.Object.Destroy(image);
        }
    }
}
