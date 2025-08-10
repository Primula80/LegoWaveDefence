namespace YourCo.AI.Runner
{
using UnityEngine;

public class TrackSpawner : MonoBehaviour {
    public GameObject segmentPrefab;
    public Transform player;
    public int initialSegments = 6;
    public float segmentLength = 20f;

    void Start(){
        for (int i = 0; i < initialSegments; i++) SpawnSegment(i);
    }

    void SpawnSegment(int index){
        GameObject g;
        if (segmentPrefab != null) g = Instantiate(segmentPrefab, transform);
        else g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.transform.localScale = new Vector3(6, 1, segmentLength);
        g.transform.position = new Vector3(0, -0.5f, index * segmentLength);
        g.name = "Segment_" + index;
        g.transform.parent = transform;
    }
}

}
