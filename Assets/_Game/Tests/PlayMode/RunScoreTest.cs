using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;
using System.Collections;
using UnityEngine.SceneManagement;

namespace EndlessRunner.Tests {
    public class RunScoreTest {
        [UnityTest]
        public IEnumerator ScoreIncreasesAfterPlay() {
            // Load the proto scene by name (scene must be in build settings) and run for 2 seconds
            SceneManager.LoadScene("Proto");
            yield return null; // one frame for load
            // wait 2 seconds of play time
            float timer = 0f;
            while (timer < 2f) {
                timer += Time.deltaTime;
                yield return null;
            }

            Assert.IsNotNull(ScoreManager.Instance, "ScoreManager instance missing after scene load");
            Assert.Greater(ScoreManager.Instance.Score, 0, "Score did not increase after 2 seconds of play");
        }
    }
}
