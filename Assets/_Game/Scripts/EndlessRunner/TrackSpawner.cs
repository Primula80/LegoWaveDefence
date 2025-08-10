namespace YourCo.AI.Runner
{
using UnityEngine;
public class TrackSpawner : MonoBehaviour {
  public GameObject trackSegmentPrefab;
  public GameObject coinPrefab;
  public GameObject obstaclePrefab;
  public Transform player;
  public float segmentLength = 10f;
  float spawnZ = 0f;

  void Start(){ if(player==null){ var p = GameObject.Find("Player"); if(p) player = p.transform; } }
  void Update(){
    if(player==null) return;
    while(player.position.z + 30f > spawnZ){
      var go = Instantiate(trackSegmentPrefab, new Vector3(0, 0, spawnZ), Quaternion.identity);
      SpawnPickups(go.transform);
      spawnZ += segmentLength;
    }
  }
  void SpawnPickups(Transform segment){
    if(coinPrefab!=null){
      var cpos = segment.position + new Vector3(Random.Range(-2f,2f),1f,segmentLength/2f);
      Instantiate(coinPrefab, cpos, Quaternion.identity);
    }
    if(obstaclePrefab!=null && Random.value>0.6f){
      var opos = segment.position + new Vector3(Random.Range(-2f,2f),0.5f,segmentLength/2f);
      Instantiate(obstaclePrefab, opos, Quaternion.identity);
    }
  }
}

}
