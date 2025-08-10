namespace YourCo.AI.Runner
{
using UnityEngine;
public class Coin : MonoBehaviour {
  public int value = 1;
  void OnTriggerEnter(Collider other){
    if(other.gameObject.name == "Player"){
      ScoreManager.AddScore(value);
      Destroy(gameObject);
    }
  }
}

}
