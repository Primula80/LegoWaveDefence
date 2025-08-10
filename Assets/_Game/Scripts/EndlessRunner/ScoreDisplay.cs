namespace YourCo.AI.Runner
{
using UnityEngine;
using UnityEngine.UI;
public class ScoreDisplay : MonoBehaviour {
  Text txt;
  void Awake(){ txt = GetComponent<Text>(); if(txt==null) txt = GetComponentInChildren<Text>(); }
  void Update(){ if(txt!=null) txt.text = "Score: "+ScoreManager.score; }
}

}
