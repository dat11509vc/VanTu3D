using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using VanTu.UX00R02B;

public static partial class MP1InteriorCompletion
{
    const string WorshipDoorRoom = "Assets/NorthHall/Worship";

    readonly struct TempleDoor
    {
        public readonly string name, scene;
        public readonly float x, z, low, high, span, pitch, edge;
        public readonly int leaves;
        public TempleDoor(string name, string scene, float x, float z, float low, float high, float span,
            float pitch, float edge, int leaves)
        {
            this.name=name; this.scene=scene; this.x=x; this.z=z; this.low=low; this.high=high; this.span=span;
            this.pitch=pitch; this.edge=edge; this.leaves=leaves;
        }
        public float ClosedX(int index) => x-span*.5f+edge+(index+.5f)*pitch;
        public float OpenX(int index)
        {
            bool left=index<leaves/2;
            int fromJamb=left?index:leaves-1-index;
            return x+(left?-1:1)*(span*.5f-.16f-.16f*fromJamb);
        }
        public Quaternion Rotation(int index)
        {
            bool left=index<leaves/2;
            int fromJamb=left?index:leaves-1-index;
            return Quaternion.Euler(0,(left?-1:1)*(fromJamb%2==0?89:91),0);
        }
    }

    static readonly TempleDoor NorthMiddle = new("NT1",NorthDetail,0,78.96f,.660f,3.531f,4.62f,(4.62f-.17f)/6f,.085f,6);
    static readonly TempleDoor EastMiddle = new("D2",EastWorshipScene,55,-27.70f,.949f,3.581f,3f,.743f,.014f,4);

    public static void OpenAndReviewWorship()
    {
        var main = EditorSceneManager.OpenScene(Scene);
        var north = EditorSceneManager.OpenScene(NorthDetail, OpenSceneMode.Additive);
        var east = EditorSceneManager.OpenScene(EastWorshipScene, OpenSceneMode.Additive);
        var nt = main.GetRootGameObjects().Single(o=>o.name=="MP1 | NT1 north hall and approaches");
        var dt = main.GetRootGameObjects().Single(o=>o.name=="D2-R1 | distance shell");
        PrepareOpenWorshipLeaves(NorthMiddle,nt.transform.Find("House distant").gameObject,"far");
        PrepareOpenWorshipLeaves(NorthMiddle,north.GetRootGameObjects().First(),"close");
        PrepareOpenWorshipLeaves(EastMiddle,dt,"far");
        PrepareOpenWorshipLeaves(EastMiddle,east.GetRootGameObjects().First(),"close");

        var clearance = UnityEngine.Object.FindAnyObjectByType<SiteCameraClearance>();
        OpenWorshipCollision(NorthMiddle,nt.transform.Find("Front doors and wall").GetComponent<BoxCollider>(),
            nt.transform.Find("NT1 front wall camera bound").GetComponent<MeshFilter>(),clearance);
        var d2Door = main.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<BoxCollider>(true))
            .Single(o=>o.name=="D2 exterior | closed leaves 12");
        OpenWorshipCollision(EastMiddle,d2Door,null,clearance);
        AddWorshipRoomCameraLimits(main.GetRootGameObjects(),nt.transform,clearance);

        var northAltar = north.GetRootGameObjects().Single(o=>o.name==NorthWorshipRoot);
        var eastAltar = east.GetRootGameObjects().Single(o=>o.name==ApprovedEast);
        AddWorshipVisitorBoundary(northAltar.transform,NorthMiddle,.45f,81.98f,1.82f);
        AddWorshipVisitorBoundary(eastAltar.transform,EastMiddle,.90f,-23.26f,1.88f);
        SaveWorshipDetail(north);
        SaveWorshipDetail(east);
        EditorSceneManager.MarkSceneDirty(main);
        if(!EditorSceneManager.SaveScene(main)) throw new InvalidOperationException("Could not save open worship access.");
        Review("worship-open");
    }

    static void PrepareOpenWorshipLeaves(TempleDoor door, GameObject root, string lod)
    {
        var moved=new int[door.leaves];
        foreach(var filter in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if(!filter.sharedMesh || !filter.GetComponent<MeshRenderer>()) continue;
            string file=$"{WorshipDoorRoom}/{door.name} middle open {lod} {filter.name}.asset";
            if(AssetDatabase.GetAssetPath(filter.sharedMesh)==file)
                throw new InvalidOperationException("Authoring expects the closed source mesh. Use the separate review method after installation.");
            Mesh mesh=RotateWorshipLeaves(filter,door,moved);
            if(!mesh) continue;
            mesh.name=filter.name+" | center doors open";
            var existing=AssetDatabase.LoadAssetAtPath<Mesh>(file);
            if(existing)
            {
                EditorUtility.CopySerialized(mesh,existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                filter.sharedMesh=existing;
            }
            else
            {
                AssetDatabase.CreateAsset(mesh,file);
                filter.sharedMesh=mesh;
            }
        }
        if(moved.Any(n=>n<20)) throw new InvalidOperationException($"{door.name} {lod}: lost leaf triangles {string.Join(",",moved)}");
        Debug.Log($"WORSHIP OPEN {door.name} {lod} moved triangles per original leaf: {string.Join(",",moved)}");
    }

    static Mesh RotateWorshipLeaves(MeshFilter filter, TempleDoor door, int[] moved)
    {
        var original=filter.sharedMesh;
        using var snapshot=MeshUtility.AcquireReadOnlyMeshData(original);
        var data=snapshot[0];
        using var positions=new NativeArray<Vector3>(data.vertexCount,Allocator.Temp);
        data.GetVertices(positions);
        var world = positions.ToArray();
        for(int i=0;i<world.Length;i++) world[i]=filter.transform.TransformPoint(world[i]);
        var leafAt=world.Select(p=>WorshipLeafIndex(p,door)).ToArray();
        var chosen=new int[world.Length];
        Array.Fill(chosen,-2);
        var allIndices=new int[data.subMeshCount][];
        int total=0;
        for(int sub=0;sub<data.subMeshCount;sub++)
        {
            var structure=data.GetSubMesh(sub);
            if(structure.topology!=MeshTopology.Triangles) throw new InvalidOperationException("Unexpected door mesh topology.");
            using var indices=new NativeArray<int>(structure.indexCount,Allocator.Temp);
            data.GetIndices(indices,sub,true);
            allIndices[sub]=indices.ToArray();
            for(int j=0;j<indices.Length;j+=3)
            {
                int a=indices[j],b=indices[j+1],c=indices[j+2];
                int id=leafAt[a]>=0 && leafAt[a]==leafAt[b] && leafAt[a]==leafAt[c] ? leafAt[a] : -1;
                Record(a); Record(b); Record(c);
                if(id>=0){moved[id]++;total++;}
                void Record(int i)
                {
                    if(chosen[i]!=-2 && chosen[i]!=id)
                        throw new InvalidOperationException($"{filter.name} has a vertex shared between a leaf and frame at {world[i]:F4}.");
                    chosen[i]=id;
                }
            }
        }
        if(total==0) return null;
        var mesh=new Mesh{indexFormat=original.indexFormat};
        mesh.SetVertexBufferParams(data.vertexCount,original.GetVertexAttributes());
        foreach(int stream in Enumerable.Range(0,data.vertexBufferCount))
        {
            var bytes=data.GetVertexData<byte>(stream).ToArray();
            int stride=original.GetVertexBufferStride(stream);
            foreach(var attribute in new[]{VertexAttribute.Position,VertexAttribute.Normal,VertexAttribute.Tangent})
            {
                if(!original.HasVertexAttribute(attribute) || original.GetVertexAttributeStream(attribute)!=stream) continue;
                if(original.GetVertexAttributeFormat(attribute)!=VertexAttributeFormat.Float32)
                    throw new InvalidOperationException("Expected float door position/normal/tangent streams.");
                int start=original.GetVertexAttributeOffset(attribute);
                for(int i=0;i<chosen.Length;i++)
                {
                    int index=chosen[i];
                    if(index<0) continue;
                    int at=i*stride+start;
                    var turn=door.Rotation(index);
                    Vector3 vector;
                    if(attribute==VertexAttribute.Position)
                    {
                        var pivot=new Vector3(door.ClosedX(index),0,door.z);
                        var parked=new Vector3(door.OpenX(index),0,door.z+door.pitch*.53f);
                        vector=filter.transform.InverseTransformPoint(parked+turn*(world[i]-pivot));
                    }
                    else
                    {
                        var source=new Vector3(BitConverter.ToSingle(bytes,at),BitConverter.ToSingle(bytes,at+4),BitConverter.ToSingle(bytes,at+8));
                        vector=filter.transform.InverseTransformDirection(turn*filter.transform.TransformDirection(source));
                    }
                    Buffer.BlockCopy(new[]{vector.x,vector.y,vector.z},0,bytes,at,12);
                }
            }
            mesh.SetVertexBufferData(bytes,0,0,bytes.Length,stream,MeshUpdateFlags.DontRecalculateBounds);
        }
        mesh.subMeshCount=allIndices.Length;
        for(int sub=0;sub<allIndices.Length;sub++) mesh.SetIndices(allIndices[sub],MeshTopology.Triangles,sub,false);
        mesh.RecalculateBounds();
        return mesh;
    }

    static int WorshipLeafIndex(Vector3 point, TempleDoor door)
    {
        if(point.y<door.low || point.y>door.high || point.z<door.z-.121f || point.z>door.z+.123f) return -1;
        float half=door.pitch*.5f-(door.leaves==6?.0045f:0);
        for(int i=0;i<door.leaves;i++) if(Mathf.Abs(point.x-door.ClosedX(i))<=half) return i;
        return -1;
    }

    static void OpenWorshipCollision(TempleDoor door, BoxCollider old, MeshFilter cameraWall, SiteCameraClearance clearance)
    {
        var bounds=old.bounds;
        float half=door.leaves==6?1.62f:.95f;
        // Move the two collision blocks to the jambs. Their depth encloses the folded leaves.
        float y=(bounds.min.y+bounds.max.y)*.5f;
        var obstacles=clearance.obstacles.Where(filter=>filter!=cameraWall).ToList();
        var holder=old.transform.parent;
        foreach(float side in new[]{-1f,1f})
        {
            float inner=door.x+side*half;
            float outer=side<0?bounds.min.x:bounds.max.x;
            Vector3 position=new((inner+outer)*.5f,y,door.z+.28f);
            var size=new Vector3(Mathf.Abs(outer-inner),bounds.size.y,.85f);
            AddWorshipVisitorBox(holder,door.name+" | closed side and folded doors",position,size,old.gameObject.layer);
            obstacles.Add(WorshipCameraBox(holder,door.name+" | jamb camera bound",position,size));
        }
        if(cameraWall) UnityEngine.Object.DestroyImmediate(cameraWall.gameObject);
        UnityEngine.Object.DestroyImmediate(old.gameObject);
        clearance.obstacles=obstacles.ToArray();
    }

    static MeshFilter WorshipCameraBox(Transform parent,string title,Vector3 position,Vector3 size)
    {
        var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name=title;
        cube.transform.SetParent(parent,false);
        cube.transform.position=position;
        cube.transform.localScale=size;
        UnityEngine.Object.DestroyImmediate(cube.GetComponent<Collider>());
        cube.GetComponent<MeshRenderer>().enabled=false;
        return cube.GetComponent<MeshFilter>();
    }

    static void AddWorshipVisitorBox(Transform parent,string title,Vector3 position,Vector3 size,int layer=10)
    {
        var box=new GameObject(title);
        box.layer=layer;
        box.transform.SetParent(parent,false);
        box.transform.position=position;
        box.AddComponent<BoxCollider>().size=size;
    }

    static void AddWorshipVisitorBoundary(Transform parent,TempleDoor door,float floor,float stop,float half)
    {
        var holder=new GameObject(door.name+" | visitor boundary");
        holder.transform.SetParent(parent,false);
        holder.transform.position=new Vector3(door.x,floor,stop);
        float start=door.z+.42f;
        float length=stop-start;
        var wood=AssetDatabase.LoadAssetAtPath<Material>("Assets/R36/Deepwood.mat");
        if(!wood) throw new InvalidOperationException("Missing temple rail timber.");
        var rail=new Assembly((_,_)=>Color.white);
        rail.Beam(new Vector3(-half,.71f,0),new Vector3(half,.71f,0),.055f,.06f,.008f);
        AddWorshipVisitorBox(holder.transform,door.name+" | worship line",new Vector3(door.x,floor+1.08f,stop),new Vector3(half*2+.12f,2.16f,.15f));
        foreach(float side in new[]{-1f,1f})
        {
            float x=side*half;
            rail.Beam(new Vector3(x,.71f,-length),new Vector3(x,.71f,0),.055f,.06f,.008f);
            AddWorshipVisitorBox(holder.transform,door.name+" | side boundary",new Vector3(door.x+x,floor+1.08f,(start+stop)*.5f),new Vector3(.15f,2.16f,length+.12f));
            foreach(float z in new[]{-length,0})
                rail.Beam(new Vector3(x,-.012f,z),new Vector3(x,.80f,z),.10f,.10f,.012f);
        }
        rail.Store(holder.transform,door.name+" visitor rail",wood,WorshipDoorRoom);
    }

    public static void ReviewOnlyOpenWorship()=>Review("worship-open");

    public static void FinishOpenWorshipCamera()
    {
        var main=EditorSceneManager.OpenScene(Scene);
        var roots=main.GetRootGameObjects();
        var north=roots.Single(o=>o.name=="MP1 | NT1 north hall and approaches");
        var clearance=UnityEngine.Object.FindAnyObjectByType<SiteCameraClearance>();
        AddWorshipRoomCameraLimits(roots,north.transform,clearance);
        EditorSceneManager.MarkSceneDirty(main);
        if(!EditorSceneManager.SaveScene(main)) throw new InvalidOperationException("Could not save the room-specific camera bounds.");
        Review("worship-open");
    }

    static void AddWorshipRoomCameraLimits(GameObject[] roots,Transform north,SiteCameraClearance clearance)
    {
        var obstacles=clearance.obstacles.Where(filter=>filter && !filter.name.Contains(" | worship camera ")).ToList();
        foreach(var old in clearance.obstacles.Where(filter=>filter && filter.name.Contains(" | worship camera ")))
            UnityEngine.Object.DestroyImmediate(old.gameObject);
        Physics.SyncTransforms();
        var nt=north.GetComponentsInChildren<BoxCollider>(true)
            .Where(box=>box.name=="Rear wall" || box.name=="Gable inner wall").ToArray();
        var d2=roots.SelectMany(o=>o.GetComponentsInChildren<BoxCollider>(true))
            .Where(box=>box.name=="contact D2-R1_WallRear" || box.name=="contact D2-R1_WallEast" ||
                box.name=="contact D2-R1_WallWest").ToArray();
        foreach(var (walls,door) in new[]{(nt,NorthMiddle),(d2,EastMiddle)})
        {
            if(walls.Length!=3) throw new InvalidOperationException($"{door.name} missing room walls.");
            foreach(var wall in walls)
                obstacles.Add(WorshipCameraBox(wall.transform.parent,door.name+" | worship camera "+wall.name,
                    wall.bounds.center,wall.bounds.size));
            float headTop=door.leaves==6?4.45f:4.12f;
            obstacles.Add(WorshipCameraBox(walls[0].transform.parent,door.name+" | worship camera lintel",
                new Vector3(door.x,(door.high+headTop)*.5f,door.z),
                new Vector3(door.span,headTop-door.high,.30f)));
            float railZ=door.leaves==6?81.98f:-23.26f;
            float railWidth=door.leaves==6?3.76f:3.88f;
            obstacles.Add(WorshipCameraBox(walls[0].transform.parent,door.name+" | worship camera altar clearance",
                new Vector3(door.x,2.0f,railZ+.08f),new Vector3(railWidth,3.80f,.17f)));
        }
        clearance.obstacles=obstacles.ToArray();
    }

    static IEnumerator ReviewOpenWorship(UXApp app)
    {
        var north=UnityEngine.Object.FindAnyObjectByType<NorthHallResidency>();
        var east=UnityEngine.Object.FindAnyObjectByType<EastHallStream>();
        var motor=new LocalMotor(app.actor){Speed=2.5f};
        var points=new List<string>{"site,stage,actor_x,actor_y,actor_z,camera_x,camera_y,camera_z,clearance"};
        var clearance=app.view.GetComponent<SiteCameraClearance>();
        app.OverrideViewport(1440,810,new Rect(0,0,1440,810));
        foreach(bool nt in new[]{true,false})
        {
            TempleDoor door=nt?NorthMiddle:EastMiddle;
            float floor=nt?.485f:.935f;
            float start=nt?76.4f:-30.25f;
            float entry=nt?80.65f:-25.36f;
            float limit=nt?81.98f:-23.26f;
            Place(app,new Vector3(door.x,floor+.02f,start));
            float deadline=Time.realtimeSinceStartup+24;
            while(!(nt?north.Bound:east.Bound)&&Time.realtimeSinceStartup<deadline) yield return null;
            if(!(nt?north.Bound:east.Bound)) throw new InvalidOperationException(door.name+" did not stream.");
            var jambs=UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None)
                .Where(box=>box.name==door.name+" | closed side and folded doors").Select(box=>box.bounds).ToArray();
            if(jambs.Length!=2) throw new InvalidOperationException("Missing open door jamb bounds.");
            var roomBounds=clearance.obstacles.Where(filter=>filter.name.StartsWith(door.name+" | worship camera "))
                .Select(filter=>filter.GetComponent<Renderer>().bounds).ToArray();
            if(roomBounds.Length!=5) throw new InvalidOperationException("Missing room or altar camera bounds.");
            var cameraBounds=jambs.Concat(roomBounds).ToArray();
            foreach(float side in new[]{-1,1})
            {
                var from=new Vector3(door.x+side*(nt?4.80f:4.20f),floor+1.25f,door.z-1.06f);
                if(!Physics.Raycast(from,Vector3.forward,out _,2.06f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    throw new InvalidOperationException(door.name+" side door allowed passage.");
            }
            var settle=TurnWorshipCamera(app,clearance,cameraBounds,0,3);
            while(settle.MoveNext()) yield return null;
            Picture(app.view,$"worship-open-{door.name.ToLowerInvariant()}-entrance",1440,810);
            var run=WalkWorshipThreshold(app,motor,clearance,new Vector2(door.x,entry),floor,door,points,"enter");
            while(run.MoveNext()) yield return null;
            var probe=ProbeWorshipStop(app,motor,limit-.075f,door.name+" visitor boundary");
            while(probe.MoveNext()) yield return null;
            float zoom=app.Follow.ZoomGoal;
            app.Follow.Pinch(810,810);
            settle=TurnWorshipCamera(app,clearance,cameraBounds,0,1);
            while(settle.MoveNext()) yield return null;
            Picture(app.view,$"worship-open-{door.name.ToLowerInvariant()}-altar",1440,810);
            app.OverrideViewport(900,1100,new Rect(0,0,900,1100));
            settle=TurnWorshipCamera(app,clearance,cameraBounds,0,1);
            while(settle.MoveNext()) yield return null;
            Picture(app.view,$"worship-open-{door.name.ToLowerInvariant()}-portrait",900,1100);
            app.OverrideViewport(1440,810,new Rect(0,0,1440,810));
            // Restore the ordinary boom range to exercise the turn and exit on the long camera.
            var settings=app.actor.GetComponent<R32ViewSettings>();
            app.Follow.Pinch(-(zoom-app.Follow.ZoomGoal)*810/(settings.farDistance*1.7f),810);
            foreach(float yaw in new[]{90f,180f})
            {
                settle=TurnWorshipCamera(app,clearance,cameraBounds,yaw,3);
                while(settle.MoveNext()) yield return null;
            }
            if(app.view.transform.position.z>limit+.08f)
                throw new InvalidOperationException("The returning camera passed behind the visitor boundary.");
            if(Vector3.Distance(app.view.transform.position,app.actor.transform.position+Vector3.up*1.55f)<.54f &&
                app.actor.GetComponentsInChildren<Renderer>().Any(renderer=>renderer.enabled&&!renderer.forceRenderingOff))
                throw new InvalidOperationException("A close returning camera could see inside the avatar.");
            Picture(app.view,$"worship-open-{door.name.ToLowerInvariant()}-return",1440,810);
            run=WalkWorshipThreshold(app,motor,clearance,new Vector2(door.x,start),floor,door,points,"return");
            while(run.MoveNext()) yield return null;
            Debug.Log($"WORSHIP OPEN ROUTE {door.name}: entered, stopped at rail, turned and exited at {app.actor.transform.position:F3}.");
        }
        File.WriteAllLines(Evidence+"approved-worship-open-route.csv",points);
    }

    static IEnumerator TurnWorshipCamera(UXApp app,SiteCameraClearance clearance,Bounds[] obstacles,float yaw,float pitch)
    {
        app.Follow.Yaw=yaw;
        app.Follow.Pitch=pitch;
        var camera=app.view;
        var corners=new Vector3[4];
        for(int i=0;i<80;i++)
        {
            app.Follow.Tick(1f/60,app.IsPortrait,false,Vector3.zero);
            clearance.Resolve(1f/60);
            camera.CalculateFrustumCorners(new Rect(0,0,1,1),camera.nearClipPlane,Camera.MonoOrStereoscopicEye.Mono,corners);
            foreach(var corner in corners)
            {
                var at=camera.transform.TransformPoint(corner);
                if(obstacles.Any(bounds=>bounds.Contains(at)))
                    throw new InvalidOperationException($"Camera's near plane entered architecture at {at:F3}.");
            }
            if(i%8==0) yield return null;
        }
    }

    static IEnumerator WalkWorshipThreshold(UXApp app,LocalMotor motor,SiteCameraClearance clearance,Vector2 goal,
        float floor,TempleDoor door,List<string> points,string stage)
    {
        for(int i=0;i<260;i++)
        {
            var actor=app.actor.transform.position;
            var delta=goal-new Vector2(actor.x,actor.z);
            if(delta.magnitude<.078f && Mathf.Abs(actor.y-floor)<.09f){motor.HardStop();yield break;}
            if(Mathf.Abs(actor.x-door.x)>.17f || actor.y<floor-.09f || actor.y>floor+.29f)
                throw new InvalidOperationException($"{door.name} threshold drifted at {actor:F3}.");
            motor.SetIntent(Vector2.ClampMagnitude(delta*2.9f,1),0);
            motor.Tick(1f/60);
            app.Follow.Tick(1f/60,false,false,motor.Velocity);
            clearance.Resolve(1f/60);
            var camera=app.view.transform.position;
            if(Mathf.Abs(camera.z-door.z)<.45f && Mathf.Abs(camera.x-door.x)>.62f)
                throw new InvalidOperationException($"{door.name} camera crossed a jamb: {camera:F3}.");
            if(i%8==0)
            {
                points.Add(FormattableString.Invariant($"{door.name},{stage},{actor.x:F3},{actor.y:F3},{actor.z:F3},{camera.x:F3},{camera.y:F3},{camera.z:F3},{clearance.ObservedLength:F3}"));
                yield return null;
            }
        }
        throw new InvalidOperationException($"{door.name} {stage} stopped at {app.actor.transform.position:F3}, expected {goal:F3}.");
    }
}
