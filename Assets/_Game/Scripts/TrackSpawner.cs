using UnityEngine;

namespace EndlessRunner {
    public class TrackSpawner : MonoBehaviour {
        public GameObject coinPrefab;
        public GameObject obstaclePrefab;
        public GameObject player;

        public float spawnDistance = 15f;
        public float coinChance = 0.03f;
        public float obstacleChance = 0.015f;

        void Update() {
            if (player == null) return;
            // probabilistic spawn in front of the player
            if (coinPrefab != null && Random.value < coinChance) {
                Vector3 pos = player.transform.position + Vector3.forward * spawnDistance + Vector3.right * Random.Range(-2f, 2f);
                Instantiate(coinPrefab, pos, Quaternion.identity);
            }
            if (obstaclePrefab != null && Random.value < obstacleChance) {
                Vector3 pos = player.transform.position + Vector3.forward * spawnDistance + Vector3.right * Random.Range(-2f, 2f);
                Instantiate(obstaclePrefab, pos, Quaternion.identity);
            }
        }
    }
}
