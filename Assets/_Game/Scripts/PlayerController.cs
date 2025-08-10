using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour {
    public float forwardSpeed = 6f;
    public float strafeSpeed = 6f;
    private CharacterController cc;

    void Awake(){
        cc = GetComponent<CharacterController>();
        gameObject.tag = "Player";
    }

    void Update(){
        // continuous forward motion
        Vector3 forward = Vector3.forward * forwardSpeed * Time.deltaTime;
        // simple left/right control
        float h = Input.GetAxis("Horizontal");
        Vector3 right = Vector3.right * h * strafeSpeed * Time.deltaTime;
        // apply movement via CharacterController
        cc.Move(forward + right);
    }
}
