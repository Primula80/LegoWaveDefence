using UnityEngine; using UnityEngine.UI;

namespace EndlessRunner {
  public class RunnerGameManager : MonoBehaviour {
    public static GameManager Instance { get; private set; }
    public Text scoreText;
    private int score = 0;
    private bool gameOver = false;

    void Awake() {
      if (Instance != null && Instance != this) { Destroy(gameObject); return; }
      Instance = this;
      Time.timeScale = 1f;
      UpdateUI();
    }

    public void AddScore(int amount) {
      if (gameOver) return;
      score += amount;
      UpdateUI();
    }

    public void GameOver() {
      if (gameOver) return;
      gameOver = true;
      UpdateUI(true);
      Time.timeScale = 0f;
    }

    void UpdateUI(bool isGameOverDisplay = false) {
      if (scoreText != null) {
        scoreText.text = isGameOverDisplay ? ($"Game Over\nScore: {score}") : ($"Score: {score}");
      }
    }
  }
}
