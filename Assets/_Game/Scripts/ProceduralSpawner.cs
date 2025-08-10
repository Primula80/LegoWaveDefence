using UnityEngine;

public class ProceduralSpawner : MonoBehaviour {
    public GameObject coinPrefab;
    public GameObject obstaclePrefab;
    public Transform player;
    public float segmentLength = 10f;
    public int initialSegments = 6;

    private float lastZ = 0f;

    void Start(){
        if (player == null){
            var p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
        }
        for (int i = 0; i < initialSegments; i++) SpawnSegment();
    }

    void Update(){
        if (player == null) return;
        // spawn new segments ahead of player
        if (player.position.z + initialSegments * segmentLength > lastZ - segmentLength) SpawnSegment();
    }

    void SpawnSegment(){
        // create a simple track segment (cube) to visualize track
        var seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
        seg.transform.position = new Vector3(0f, -0.5f, lastZ);
        seg.transform.localScale = new Vector3(5f, 1f, segmentLength);
        seg.name = "TrackSegment_" + lastZ.ToString("F0");
        lastZ += segmentLength;

        // spawn coins
        if (coinPrefab != null){
            var c = Instantiate(coinPrefab);
            c.transform.position = new Vector3(Random.Range(-2f, 2f), 0.5f, lastZ - segmentLength * 0.5f);
        }

        // spawn obstacle sometimes
        if (obstaclePrefab != null && Random.value > 0.7f){
            var o = Instantiate(obstaclePrefab);
            o.transform.position = new Vector3(Random.Range(-2f, 2f), 0.5f, lastZ - segmentLength * 0.5f);
        }
    }
}
