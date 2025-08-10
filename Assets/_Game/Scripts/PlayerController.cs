using UnityEngine;

namespace EndlessRunner {
    public class PlayerController : MonoBehaviour {
        public float speed = 5f;
        public CharacterController cc;

        void Start() {
            if (cc == null) cc = GetComponent<CharacterController>();
        }

        void Update() {
            // simple forward movement
            Vector3 move = Vector3.forward * speed * Time.deltaTime;
            if (cc != null) cc.Move(move);
            else transform.position += move;
        }

        void OnTriggerEnter(Collider other) {
            var coin = other.GetComponent<Coin>();
            if (coin != null) {
                ScoreManager.Instance?.AddScore(1);
                Destroy(other.gameObject);
                return;
            }
            var obs = other.GetComponent<Obstacle>();
            if (obs != null) {
                // basic reaction to obstacle
                speed = 0f;
            }
        }
    }
}
