using UnityEngine;

namespace EndlessRunner {
  public class Coin : MonoBehaviour {
    public int value = 1;
    public float rotateSpeed = 90f;
    void Update() {
      transform.Rotate(0f, rotateSpeed * Time.deltaTime, 0f, Space.World);
    }
  }
}
