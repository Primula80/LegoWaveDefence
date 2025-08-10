namespace YourCo.AI.Runner
{
using UnityEngine.TestTools;
using NUnit.Framework;
using System.Collections;
using UnityEditor.SceneManagement;
using UnityEngine;

public class EndlessRunnerPlaymodeTest {
  [UnityTest]
  public IEnumerator ScoreIncreases(){
    // Open the prototype scene and let it run for ~2 seconds, then assert
    EditorSceneManager.OpenScene("Assets/_Game/Scenes/Proto.unity");
    // wait one frame for scene to initialize
    yield return null;
    float timer = 0f;
    while (timer < 2f) { timer += Time.deltaTime; yield return null; }
    Assert.Greater(ScoreManager.score, 0);
  }
}

}
