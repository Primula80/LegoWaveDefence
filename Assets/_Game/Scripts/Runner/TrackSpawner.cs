using UnityEngine; using System.Collections.Generic;

namespace EndlessRunner {
  public class TrackSpawner : MonoBehaviour {
    public Transform player;
    public GameObject segmentPrefab;
    public GameObject coinPrefab;
    public GameObject obstaclePrefab;
    public int segmentsAhead = 6;
    public float segmentLength = 20f;
    public float laneOffset = 2f;

    private readonly Queue<GameObject> activeSegments = new Queue<GameObject>();
    private float nextSpawnZ = 0f;

    void Start() {
      if (segmentPrefab == null) { Debug.LogError("TrackSpawner: segmentPrefab missing"); return; }
      for (int i = 0; i < segmentsAhead; i++) {
        SpawnSegment();
      }
    }

    void Update() {
      if (player == null || activeSegments.Count == 0) return;
      var first = activeSegments.Peek();
      if (player.position.z - first.transform.position.z > segmentLength) {
        RecycleFirstSegment();
      }
    }

    void SpawnSegment() {
      var seg = Object.Instantiate(segmentPrefab, new Vector3(0f, 0f, nextSpawnZ), Quaternion.identity, transform);
      seg.name = "Segment_" + Mathf.RoundToInt(nextSpawnZ);
      nextSpawnZ += segmentLength;
      activeSegments.Enqueue(seg);
      PopulateSegment(seg.transform);
    }

    void RecycleFirstSegment() {
      var seg = activeSegments.Dequeue();
      seg.transform.position = new Vector3(0f, 0f, nextSpawnZ);
      nextSpawnZ += segmentLength;
      // Clear dynamic children (coins/obstacles)
      for (int i = seg.transform.childCount - 1; i >= 0; i--) {
        var child = seg.transform.GetChild(i).gameObject;
        if (child.GetComponent<Coin>() != null || child.GetComponent<Obstacle>() != null) {
          Object.Destroy(child);
        }
      }
      PopulateSegment(seg.transform);
      activeSegments.Enqueue(seg);
    }

    void PopulateSegment(Transform parent) {
      if (coinPrefab == null || obstaclePrefab == null) return;
      int items = Random.Range(3, 6);
      for (int i = 0; i < items; i++) {
        bool placeCoin = Random.value > 0.3f;
        float z = Random.Range(2f, segmentLength - 2f);
        int lane = Random.Range(-1, 2);
        float x = lane * laneOffset;
        var prefab = placeCoin ? coinPrefab : obstaclePrefab;
        Object.Instantiate(prefab, parent.position + new Vector3(x, 0.5f, z), Quaternion.identity, parent);
      }
    }
  }
}
