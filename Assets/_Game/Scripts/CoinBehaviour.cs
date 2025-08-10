namespace YourCo.AI.Runner
{
using UnityEngine;

public class CoinBehaviour : MonoBehaviour {
    public int value = 1;

    void OnTriggerEnter(Collider other){
        var pc = other.GetComponent<PlayerController>();
        if (pc != null){
            if (ScoreManager.Instance != null) ScoreManager.Instance.Add(value);
            Destroy(gameObject);
        }
    }
}

}
