using UnityEngine;

public class TrackSpawner : MonoBehaviour {
    public float segmentLength = 10f;
    public int initialSegments = 5;
    public float spawnZ = 0f;
    public Transform parent;

    void Start() {
        // spawn simple ground segments and a few coins/obstacles
        for (int i = 0; i < initialSegments; i++) SpawnSegment();
    }

    void SpawnSegment() {
        GameObject seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
        seg.transform.position = new Vector3(0, -0.5f, spawnZ + segmentLength * 0.5f);
        seg.transform.localScale = new Vector3(6f, 1f, segmentLength);
        seg.name = "Segment_" + spawnZ;
        if (parent != null) seg.transform.SetParent(parent, true);

        // create a coin
        GameObject coin = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        coin.transform.position = new Vector3(0, 0.5f, spawnZ + segmentLength * 0.5f);
        coin.transform.localScale = Vector3.one * 0.5f;
        coin.name = "CoinRuntime";
        var coinCollider = coin.GetComponent<Collider>();
        if (coinCollider != null) coinCollider.isTrigger = true;
        coin.AddComponent<Coin>();

        // create an obstacle
        GameObject obs = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obs.transform.position = new Vector3(2f, 0.5f, spawnZ + segmentLength * 0.5f + 2f);
        obs.transform.localScale = new Vector3(1f, 1f, 1f);
        obs.name = "ObstacleRuntime";
        obs.AddComponent<Obstacle>();

        spawnZ += segmentLength;
    }
}
