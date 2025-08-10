using UnityEngine;

namespace EndlessRunner {
    public class PlayerController : MonoBehaviour {
        public float forwardSpeed = 5f;
        private CharacterController cc;

        void Start() {
            cc = GetComponent<CharacterController>();
            if (cc == null) {
                // if missing at runtime, try to add one (editor should have added it)
                cc = gameObject.AddComponent<CharacterController>();
            }
        }

        void Update() {
            if (cc != null) {
                Vector3 move = Vector3.forward * forwardSpeed * Time.deltaTime;
                cc.Move(move);
            } else {
                transform.position += Vector3.forward * forwardSpeed * Time.deltaTime;
            }
        }
    }
}
