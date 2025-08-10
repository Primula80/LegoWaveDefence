namespace YourCo.AI.Runner
{
using UnityEngine;

public class PlayerController : MonoBehaviour {
    public float forwardSpeed = 5f;
    public float laneSpeed = 5f;
    private CharacterController cc;

    void Awake(){ cc = GetComponent<CharacterController>(); }

    void Update(){
        if (cc == null) return;
        Vector3 move = Vector3.forward * forwardSpeed * Time.deltaTime;
        float h = Input.GetAxis("Horizontal");
        move += Vector3.right * h * laneSpeed * Time.deltaTime;
        cc.Move(move);
    }
}

}
