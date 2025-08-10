using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;
using System.Collections;
using UnityEngine.SceneManagement;

public class EndlessRunnerPlayModeTests {
    [UnityTest]
    public IEnumerator ScoreIncreasesAfterRun() {
        // load the proto scene by name (scene must be in build settings for playmode run)
        SceneManager.LoadScene("Proto");
        // wait one frame for scene load
        yield return null;
        // run for 2 seconds to allow coins to be collected
        yield return new WaitForSeconds(2f);
        Assert.IsNotNull(ScoreManager.Instance, "ScoreManager instance should exist in the scene");
        Assert.Greater(ScoreManager.Instance.Score, 0, "Score should be greater than zero after running");
    }
}
