using UnityEngine;
using UnityEngine.UI;

public class ScoreManager : MonoBehaviour {
    public static ScoreManager Instance;
    public int Score = 0;
    public Text scoreText;

    void Awake(){
        if (Instance == null) Instance = this; else Destroy(gameObject);
    }

    public void Add(int v){
        Score += v;
        if (scoreText != null) scoreText.text = "Score: " + Score;
    }
}
