using UnityEngine;

// Attach only for Editor measurements.
public sealed class R30Probe:MonoBehaviour
{
    public int hits; public float largestUp; public string surface;
    public void Clear(){hits=0;largestUp=-1;surface="";}
    void OnControllerColliderHit(ControllerColliderHit hit){
        hits++;
        if(hit.normal.y>largestUp){largestUp=hit.normal.y;surface=hit.collider.name;}
    }
}

