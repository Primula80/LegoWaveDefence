using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour {
    public Text scoreText;

    void Update() {
        if (ScoreManager.Instance != null && scoreText != null) {
            scoreText.text = "Score: " + ScoreManager.Instance.Score.ToString();
        }
    }
}
