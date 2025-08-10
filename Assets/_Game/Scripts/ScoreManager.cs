using UnityEngine;
public class ScoreManager : MonoBehaviour {
  public static ScoreManager Instance;
  public int score;
  void Awake(){ if(Instance==null){ Instance=this; DontDestroyOnLoad(gameObject);} else { Destroy(gameObject);} }
  public void Add(int n){ score += n; }
}