using UnityEngine;
using System.Collections;

namespace EndlessRunner {
    public class TrackSpawner : MonoBehaviour {
        public GameObject coinPrefab;
        public Transform player;
        public float spawnInterval = 0.5f;
        public float spawnDistance = 12f;

        void Start() {
            StartCoroutine(SpawnLoop());
        }

        IEnumerator SpawnLoop() {
            while (true) {
                if (coinPrefab != null && player != null) {
                    Vector3 pos = player.position + Vector3.forward * spawnDistance + Vector3.up * 0.5f + Vector3.right * Random.Range(-2f, 2f);
                    Instantiate(coinPrefab, pos, Quaternion.identity);
                }
                yield return new WaitForSeconds(spawnInterval);
            }
        }
    }
}
