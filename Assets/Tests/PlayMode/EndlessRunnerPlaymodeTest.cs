namespace YourCo.AI.Runner
{
using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;
using System.Collections;

public class EndlessRunnerPlayModeTest {
    [UnityTest]
    public IEnumerator ScoreIncreasesOverTime() {
        // Wait for 2 seconds of PlayMode runtime
        yield return new WaitForSeconds(2f);
        var sm = Object.FindObjectOfType<ScoreManager>();
        Assert.IsNotNull(sm, "ScoreManager not found in scene");
        Assert.Greater(sm.Score, 0, "Score did not increase after 2 seconds");
    }
}

}
