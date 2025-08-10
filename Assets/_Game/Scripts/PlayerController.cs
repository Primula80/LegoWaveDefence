using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour {
    public float forwardSpeed = 6f;
    public float laneSpeed = 8f;
    public float laneOffset = 2f;

    CharacterController cc;
    int lane = 0; // -1 left, 0 center, 1 right

    void Awake() {
        cc = GetComponent<CharacterController>();
    }

    void Update() {
        // simple forward movement
        Vector3 move = Vector3.forward * forwardSpeed;

        // lane input
        if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) {
            lane = Mathf.Clamp(lane - 1, -1, 1);
        } else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) {
            lane = Mathf.Clamp(lane + 1, -1, 1);
        }

        float targetX = lane * laneOffset;
        Vector3 pos = transform.position;
        float dx = Mathf.MoveTowards(pos.x, targetX, laneSpeed * Time.deltaTime);
        Vector3 final = new Vector3(dx - pos.x, 0, 0);

        cc.Move((move + final) * Time.deltaTime);
    }
}
