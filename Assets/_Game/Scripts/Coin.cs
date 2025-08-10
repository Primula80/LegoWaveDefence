using UnityEngine;

namespace EndlessRunner {
    public class Coin : MonoBehaviour {
        void OnTriggerEnter(Collider other) {
            if (other == null) return;
            // check for player by presence of PlayerController
            if (other.GetComponent<PlayerController>() != null) {
                if (ScoreManager.Instance != null) {
                    ScoreManager.Instance.AddScore(1);
                }
                Destroy(gameObject);
            }
        }
    }
}
