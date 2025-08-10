using UnityEngine;

public class PlayerController : MonoBehaviour {
  public float speed = 5f;
  CharacterController cc;
  public static int Score = 0;

  void Start() {
    cc = GetComponent<CharacterController>();
  }

  void Update() {
    // Simple constant forward motion (endless runner)
    Vector3 move = Vector3.forward * speed * Time.deltaTime;
    if (cc != null) cc.Move(move);
  }

  void OnTriggerEnter(Collider other) {
    // Collect coins by detecting Coin component
    var coin = other.GetComponent<Coin>();
    if (coin != null) {
      Score += 1;
      Destroy(other.gameObject);
    }
  }
}
