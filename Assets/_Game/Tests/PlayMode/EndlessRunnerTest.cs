using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class EndlessRunnerTest {
    [UnityTest]
    public IEnumerator ScoreIncreasesAfterTwoSeconds() {
        // ensure ScoreManager exists in scene
        var go = new GameObject("ScoreManager_RunnerTest");
        go.AddComponent<ScoreManager>();
        // add a simple player with controller and charactercontroller
        var player = new GameObject("PlayerTest");
        player.AddComponent<CharacterController>();
        player.AddComponent<PlayerController>();
        player.transform.position = Vector3.zero;

        // spawn a TrackSpawner to create coins
        var sp = new GameObject("SpawnerTest");
        var ts = sp.AddComponent<TrackSpawner>();
        ts.initialSegments = 1;
        ts.segmentLength = 5f;

        // wait 2 seconds for runtime spawn and potential coin collection
        yield return new WaitForSeconds(2f);

        Assert.Greater(ScoreManager.Instance.Score, 0, "Expected score to be > 0 after 2 seconds");
    }
}
