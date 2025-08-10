using UnityEngine;

public class ScoreManager : MonoBehaviour {
    public static ScoreManager Instance;
    public int Score { get; private set; }

    void Awake() {
        if (Instance == null) { Instance = this; DontDestroyOnLoad(gameObject); } else { Destroy(gameObject); }
    }

    public void AddScore(int amount) {
        Score += amount;
    }

    public void ResetScore() {
        Score = 0;
    }
}
