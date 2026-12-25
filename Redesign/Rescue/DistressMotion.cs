using UnityEngine;
namespace HorrorGame.AI{
[DefaultExecutionOrder(150)]
public class DistressMotion:MonoBehaviour{
 [System.Serializable]public class Track{public Transform bone;public float[] angles;}
 public Track[] tracks;
 Animator driver; EnemyBrain brain;float phase;Quaternion[] saved,applied;
 void Awake(){driver=GetComponent<Animator>();brain=GetComponentInParent<EnemyBrain>();phase=Random.value*96;saved=new Quaternion[tracks.Length];applied=new Quaternion[tracks.Length];}
 void Update(){for(int i=0;i<tracks.Length;i++){var t=tracks[i].bone;if(t&&t.localRotation==applied[i])t.localRotation=saved[i];}}
 void LateUpdate(){
 if(!driver||!driver.enabled||(brain&&brain.IsDead))return;
 float weight=brain&&brain.CurrentState==brain.Attack?.18f:brain&&brain.Agent&&brain.Agent.enabled&&brain.Agent.velocity.sqrMagnitude>1?.5f:1f;
 float frame=(Time.time*24+phase)%96;int a=(int)frame,b=(a+1)%96;
 for(int i=0;i<tracks.Length;i++){
 var t=tracks[i];if(!t.bone)continue;var angles=t.angles;float x=Mathf.Lerp(angles[a*2],angles[b*2],frame-a),y=Mathf.Lerp(angles[a*2+1],angles[b*2+1],frame-a);
 saved[i]=t.bone.localRotation;
 t.bone.rotation=Quaternion.AngleAxis(y*weight,transform.up)*Quaternion.AngleAxis(x*weight,transform.right)*t.bone.rotation;
 applied[i]=t.bone.localRotation;
 }}}
}
