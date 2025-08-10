using UnityEngine;

public class Coin : MonoBehaviour {
    public int value = 1;
    void OnTriggerEnter(Collider other){
        if (other.CompareTag("Player")){
            if (ScoreManager.Instance != null) ScoreManager.Instance.Add(value);
            Destroy(gameObject);
        }
    }
}
