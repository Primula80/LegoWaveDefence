namespace YourCo.AI.Runner
{
using UnityEngine;

public class ScoreManager : MonoBehaviour {
    public static ScoreManager Instance;
    public int score;

    void Awake(){
        if (Instance == null) Instance = this; else Destroy(gameObject);
        DontDestroyOnLoad(gameObject);
    }

    public void AddScore(int n){ score += n; }
}

}
