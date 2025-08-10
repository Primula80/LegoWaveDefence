using UnityEngine;

namespace EndlessRunner {
  public class FollowCamera : MonoBehaviour {
    public Transform target;
    public Vector3 offset = new Vector3(0f, 5f, -10f);
    public float smooth = 5f;

    void LateUpdate() {
      if (target == null) return;
      transform.position = Vector3.Lerp(transform.position, target.position + offset, smooth * Time.deltaTime);
      transform.LookAt(target.position + Vector3.up);
    }
  }
}
