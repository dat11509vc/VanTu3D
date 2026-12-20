using UnityEngine;
using UnityEngine.Rendering.Universal;

// Near the R36 review station retain the original 90 m shadow budget. Use the extra
// range only while the player is on the long MP1 entrance walk.
public sealed class ArrivalShadow : MonoBehaviour {
    public Camera eye;
    public UniversalRenderPipelineAsset settings;
    public static void Apply(UniversalRenderPipelineAsset pipeline,float cameraZ){
        float range=Mathf.Clamp(90f+Mathf.Max(0,-40f-cameraZ),90f,210f);
        pipeline.shadowDistance=range;
        pipeline.cascade2Split=22.5f/range;
    }
    UniversalRenderPipelineAsset runtime;
    void Start(){
        runtime=Instantiate(settings);runtime.name="MP1 shadow range";QualitySettings.renderPipeline=runtime;
    }
    void LateUpdate(){if(runtime && eye)Apply(runtime,eye.transform.position.z);}
    void OnDestroy(){if(runtime){if(QualitySettings.renderPipeline==runtime)QualitySettings.renderPipeline=settings;Destroy(runtime);}}
}
