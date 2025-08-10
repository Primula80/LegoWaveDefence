using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerRunner : MonoBehaviour
{
    public float forwardSpeed = 8f;
    private CharacterController cc;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
    }

    void Update()
    {
        Vector3 move = Vector3.forward * forwardSpeed * Time.deltaTime;
        cc.Move(move);
    }
}
