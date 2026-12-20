using UnityEngine;
public sealed class CourseVisibility : MonoBehaviour {
    public Camera eye;
    public MeshRenderer[] patches;
    static readonly int SurveyEye=Shader.PropertyToID("_VT_CourseEye");
    void OnEnable(){if(eye)Inspect(eye.transform.position);}
    void LateUpdate(){if(eye)Inspect(eye.transform.position);}
    public void Inspect(Vector3 location){
        Shader.SetGlobalVector(SurveyEye,new Vector4(location.x,location.y,location.z,1));
        foreach(var patch in patches)patch.enabled=patch.bounds.SqrDistance(location)<35f*35f;
    }
}
