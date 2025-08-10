using UnityEngine;

namespace EndlessRunner {
  [RequireComponent(typeof(CharacterController))]
  public class PlayerRunner : MonoBehaviour {
    public float forwardSpeed = 10f;
    public float laneOffset = 2f;
    public float laneChangeSpeed = 10f;
    public float gravity = -30f;
    public float jumpForce = 10f;

    private CharacterController controller;
    private int currentLane = 0; // -1,0,1
    private float verticalVelocity = 0f;
    private bool isGameOver = false;

    void Awake() { controller = GetComponent<CharacterController>(); }

    void Update() {
      if (isGameOver) return;

      int inputLane = 0;
      if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) inputLane = -1;
      else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) inputLane = 1;
      if (inputLane != 0) currentLane = Mathf.Clamp(currentLane + inputLane, -1, 1);

      Vector3 targetPos = new Vector3(currentLane * laneOffset, 0f, 0f);
      Vector3 move = Vector3.zero;

      // forward
      move.z = forwardSpeed;

      // horizontal towards lane
      float deltaX = targetPos.x - transform.position.x;
      float stepX = Mathf.Clamp(deltaX, -laneChangeSpeed, laneChangeSpeed);
      move.x = stepX;

      // jump/gravity
      if (controller.isGrounded) {
        verticalVelocity = -1f;
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.UpArrow)) {
          verticalVelocity = jumpForce;
        }
      }
      verticalVelocity += gravity * Time.deltaTime;
      move.y = verticalVelocity;

      controller.Move(move * Time.deltaTime);
    }

    void OnControllerColliderHit(ControllerColliderHit hit) {
      if (isGameOver) return;
      var coin = hit.collider.GetComponent<Coin>();
      if (coin != null) {
        GameManager.Instance?.AddScore(coin.value);
        Destroy(hit.collider.gameObject);
        return;
      }
      if (hit.collider.GetComponent<Obstacle>() != null) {
        isGameOver = true;
        GameManager.Instance?.GameOver();
      }
    }
  }
}
