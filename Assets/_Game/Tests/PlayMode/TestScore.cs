using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;

public class TestScore {
    [UnityTest]
    public IEnumerator ScoreIncreases() {
        // Ensure the prototype scene is loaded
        SceneManager.LoadScene("Proto", LoadSceneMode.Single);
        // wait a frame for scene to initialize
        yield return null;

        var scoreMgr = Object.FindObjectOfType<EndlessRunner.ScoreManager>();
        Assert.IsNotNull(scoreMgr, "ScoreManager not found in scene");

        int start = scoreMgr.score;
        // let the game run for 2 seconds to allow spawns/collection
        yield return new WaitForSeconds(2f);

        Assert.Greater(scoreMgr.score, start, "Score did not increase after 2 seconds");
    }
}
