namespace YourCo.AI.Runner
{
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class RunnerController : MonoBehaviour {
    public float speed = 5f;
    public float scoreInterval = 0.5f;
    float timer = 0f;
    CharacterController cc;

    void Awake(){
        cc = GetComponent<CharacterController>();
        if (cc == null) cc = gameObject.AddComponent<CharacterController>();
    }

    void Update(){
        Vector3 move = transform.forward * speed * Time.deltaTime;
        if (cc != null) cc.Move(move);

        timer += Time.deltaTime;
        if (timer >= scoreInterval){
            timer = 0f;
            if (ScoreManager.Instance != null) ScoreManager.Instance.AddScore(1);
        }
    }
}

}
