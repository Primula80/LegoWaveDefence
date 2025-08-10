using UnityEngine;
using UnityEngine.UI;

namespace EndlessRunner {
    public class ScoreManager : MonoBehaviour {
        public static ScoreManager Instance;
        public int Score = 0;
        public Text scoreText;

        void Awake() {
            if (Instance == null) {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            } else if (Instance != this) {
                Destroy(gameObject);
            }
        }

        public void AddScore(int amount) {
            Score += amount;
            if (scoreText != null) scoreText.text = Score.ToString();
        }
    }
}
