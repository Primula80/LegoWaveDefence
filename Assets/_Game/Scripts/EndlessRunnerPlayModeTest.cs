namespace YourCo.AI.Runner
{
using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;
using System.Collections;

public class EndlessRunnerPlayModeTest {
    [UnityTest]
    public IEnumerator ScoreIncreases() {
        yield return new EnterPlayMode();
        yield return null;
        // wait 2 seconds of play so RunnerController increments score
        yield return new WaitForSeconds(2f);
        Assert.IsNotNull(ScoreManager.Instance, "ScoreManager.Instance is null");
        Assert.Greater(ScoreManager.Instance.score, 0);
        yield return new ExitPlayMode();
    }
}

}
