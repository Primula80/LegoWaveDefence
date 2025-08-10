using UnityEngine;

public class Coin : MonoBehaviour {
    public int value = 1;

    void OnTriggerEnter(Collider other) {
        var pc = other.GetComponent<PlayerController>();
        if (pc != null) {
            if (ScoreManager.Instance != null) ScoreManager.Instance.AddScore(value);
            Destroy(gameObject);
        }
    }
}
