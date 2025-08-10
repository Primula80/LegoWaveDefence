// Auto-generated. Keep minimal and single-responsibility.
// Writes runtime scripts and a PlayMode test for the Endless Runner prototype.
using UnityEditor;
using UnityEngine;
using System;
using System.IO;

namespace AI.Automation {
  public static class GenerateEndlessRunnerFiles {
    [AiRoute("generate_endless_runner_files")]
    public static string Run(string json) {
      try {
        string root = "Assets/_Game";
        string scriptsDir = Path.Combine(root, "Scripts");
        string testsDir = Path.Combine(root, "Tests/PlayMode");
        string prefabsDir = Path.Combine(root, "Prefabs");
        Directory.CreateDirectory(scriptsDir);
        Directory.CreateDirectory(testsDir);
        Directory.CreateDirectory(prefabsDir);

        // PlayerController
        File.WriteAllText(Path.Combine(scriptsDir, "PlayerController.cs"),
@"using UnityEngine;

namespace EndlessRunner {
    public class PlayerController : MonoBehaviour {
        public float forwardSpeed = 6f;
        public float lateralSpeed = 6f;
        private CharacterController cc;

        void Start() {
            cc = GetComponent<CharacterController>();
            if (cc == null) cc = gameObject.AddComponent<CharacterController>();
        }

        void Update() {
            float h = Input.GetAxis("Horizontal");
            Vector3 move = new Vector3(h * lateralSpeed, -9.8f, forwardSpeed) * Time.deltaTime;
            cc.Move(transform.TransformDirection(move));
        }

        void OnTriggerEnter(Collider other) {
            var coin = other.GetComponent<Coin>();
            if (coin != null) {
                ScoreManager.AddScore(1);
                Destroy(other.gameObject);
            }

            var obs = other.GetComponent<Obstacle>();
            if (obs != null) {
                // simple placeholder: stop forward motion
                forwardSpeed = Mathf.Max(0, forwardSpeed - 3f);
            }
        }
    }
}");

        // TrackSpawner
        File.WriteAllText(Path.Combine(scriptsDir, "TrackSpawner.cs"),
@"using UnityEngine;

namespace EndlessRunner {
    public class TrackSpawner : MonoBehaviour {
        public GameObject coinPrefab;
        public GameObject obstaclePrefab;
        public Transform player;
        public float spawnInterval = 1.0f;
        public float spawnDistance = 20f;
        private float timer = 0f;

        void Update() {
            if (player == null) return;
            timer += Time.deltaTime;
            if (timer >= spawnInterval) {
                timer = 0f;
                Vector3 basePos = player.position + Vector3.forward * spawnDistance;
                // spawn coin
                if (coinPrefab != null) {
                    Vector3 pos = basePos + new Vector3(UnityEngine.Random.Range(-2f,2f), 0.5f, UnityEngine.Random.Range(-2f,2f));
                    Instantiate(coinPrefab, pos, Quaternion.identity);
                }
                // spawn obstacle sometimes
                if (obstaclePrefab != null && UnityEngine.Random.value > 0.6f) {
                    Vector3 pos = basePos + new Vector3(UnityEngine.Random.Range(-2f,2f), 0.5f, UnityEngine.Random.Range(-2f,2f));
                    Instantiate(obstaclePrefab, pos, Quaternion.identity);
                }
            }
        }
    }
}");

        // Coin
        File.WriteAllText(Path.Combine(scriptsDir, "Coin.cs"),
@"using UnityEngine;

namespace EndlessRunner {
    public class Coin : MonoBehaviour {
        void Start() {
            // lightweight visual placeholder
        }
    }
}");

        // Obstacle
        File.WriteAllText(Path.Combine(scriptsDir, "Obstacle.cs"),
@"using UnityEngine;

namespace EndlessRunner {
    public class Obstacle : MonoBehaviour {
        void Start() {}
    }
}");

        // ScoreManager
        File.WriteAllText(Path.Combine(scriptsDir, "ScoreManager.cs"),
@"using UnityEngine;

namespace EndlessRunner {
    public class ScoreManager : MonoBehaviour {
        private static int score = 0;

        public static int Score { get { return score; } }
        public static void AddScore(int n) { score += n; }

        void OnGUI() {
            GUIStyle s = new GUIStyle();
            s.fontSize = 24;
            s.normal.textColor = Color.white;
            GUI.Label(new Rect(10,10,300,50), "Score: " + score, s);
        }
    }
}");

        // PlayMode test (2s run, assert score>0)
        File.WriteAllText(Path.Combine(testsDir, "EndlessRunnerPlayModeTest.cs"),
@"using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class EndlessRunnerPlayModeTest {
    [UnityTest]
    public IEnumerator ScoreIncreasesDuringPlay() {
        // allow scene to settle
        yield return null;
        // ensure a Player exists
        var player = GameObject.FindObjectOfType<EndlessRunner.PlayerController>();
        Assert.IsNotNull(player, "PlayerController not found in scene");
        // run for 2 seconds
        float t = 0f;
        while (t < 2f) {
            t += Time.deltaTime;
            yield return null;
        }
        Assert.Greater(EndlessRunner.ScoreManager.Score, 0, "Score did not increase after 2 seconds");
    }
}");

        AssetDatabase.Refresh();
        return "{\"status\":\"ok\",\"data\":{}}";
      } catch (Exception e) {
        return "{\"status\":\"error\",\"message\":\"" + e.Message.Replace("\"","\\\"") + "\"}";
      }
    }
  }
}
