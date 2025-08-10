namespace YourCo.AI.Runner
{
using UnityEngine;
using UnityEngine.UI;

public class SimpleScoreUI : MonoBehaviour {
    Text txt;
    void Awake(){ txt = GetComponent<Text>(); }
    void Update(){ if (ScoreManager.Instance != null && txt != null) txt.text = "Score: " + ScoreManager.Instance.score; }
}

}
