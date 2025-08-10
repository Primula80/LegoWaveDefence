namespace YourCo.AI.Runner
{
using UnityEngine;

public class ObstacleBehaviour : MonoBehaviour {
    // Minimal obstacle - can be expanded later
    void OnCollisionEnter(Collision other){
        var pc = other.gameObject.GetComponent<PlayerController>();
        if (pc != null){
            // placeholder: obstacle could reduce speed or end run
        }
    }
}

}
