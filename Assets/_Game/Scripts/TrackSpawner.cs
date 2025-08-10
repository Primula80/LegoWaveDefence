namespace YourCo.AI.Runner
{
using UnityEngine;

public class TrackSpawner : MonoBehaviour {
    public GameObject coinPrefab;
    public GameObject obstaclePrefab;
    public Transform player;
    public float spawnAhead = 30f;
    public float spawnInterval = 10f;

    private float nextSpawnZ = 0f;

    void Start(){ nextSpawnZ = transform.position.z; }

    void Update(){
        if (player == null) return;
        // spawn while we are behind the player + spawnAhead
        while (nextSpawnZ < player.position.z + spawnAhead){
            Vector3 spawnPos = new Vector3(0f, 0.5f, nextSpawnZ);
            if (Random.value > 0.5f && coinPrefab != null){
                Instantiate(coinPrefab, spawnPos, Quaternion.identity);
            } else if (obstaclePrefab != null){
                Instantiate(obstaclePrefab, spawnPos, Quaternion.identity);
            }
            nextSpawnZ += spawnInterval;
        }
    }
}

}
