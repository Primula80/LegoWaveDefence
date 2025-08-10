namespace YourCo.AI.Runner
{
using UnityEngine;
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour {
  public float speed = 8f;
  CharacterController cc;
  void Awake(){ cc = GetComponent<CharacterController>(); }
  void Update(){
    Vector3 move = Vector3.forward * speed * Time.deltaTime;
    cc.Move(move);
  }
}

}
