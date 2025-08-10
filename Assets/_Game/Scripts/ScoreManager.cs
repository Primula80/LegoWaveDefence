using UnityEngine;

namespace EndlessRunner {
    public class ScoreManager : MonoBehaviour {
        public static ScoreManager Instance;
        public int score = 0;

        void Awake() {
            if (Instance == null) Instance = this; else Destroy(gameObject);
        }

        public void AddScore(int amount) {
            score += amount;
        }

        void OnGUI() {
            GUI.Label(new Rect(10, 10, 200, 30), "Score: " + score);
        }
    }
}
