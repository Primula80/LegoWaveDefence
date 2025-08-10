using UnityEngine;

public class Obstacle : MonoBehaviour {
    void OnTriggerEnter(Collider other){
        // placeholder: obstacle interaction can be expanded
        if (other.CompareTag("Player")){
            // For now, do nothing or could reduce score/stop player
        }
    }
}
