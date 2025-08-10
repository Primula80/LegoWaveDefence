namespace YourCo.AI.Runner
{
using UnityEngine;

public class ScoreManager : MonoBehaviour {
    public static ScoreManager Instance;
    public int Score = 0;

    void Awake(){
        if (Instance == null) { Instance = this; DontDestroyOnLoad(gameObject); }
        else Destroy(gameObject);
    }

    public void Add(int v){ Score += v; }
}

}
