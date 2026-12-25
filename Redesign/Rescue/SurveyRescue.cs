using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace HorrorGame.EditorTools{
public static class SurveyRescue{
public static void Scan(){
EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
foreach(string id in new[]{"Stalker","Infected","Warden","Soldier","Overseer"}){
var g=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/Monsters/"+id+".prefab"));
var model=g.transform.Find("Model");Debug.Log("[Scan] "+id+" "+model.lossyScale.ToString("F4"));
foreach(var b in model.GetComponentsInChildren<Transform>(true)){
var n=b.name.Split(':').Last();if(new[]{"Hips","Head","HeadTop_End","Neck","Spine","Spine1","Spine2","LeftShoulder","LeftArm","LeftForeArm","LeftHand","LeftUpLeg","LeftLeg","LeftFoot","LeftToeBase","Eye_L"}.Contains(n)) Debug.Log("[Scan] "+n+" "+b.position.ToString("F4"));
}
foreach(var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))Debug.Log("[Scan] "+r.name+" "+r.bounds+" "+r.sharedMesh.vertexCount);
Object.DestroyImmediate(g);}
var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Phase1_Test.unity");
var sceneData=Object.FindObjectsByType<Collider>().Where(c=>!c.isTrigger&&c.bounds.center.x< -160&&c.bounds.center.z>25&&c.bounds.min.y<2.5f&&c.bounds.max.y>.15f).Select(c=>c.name+"|"+c.bounds.center.ToString("F2")+"|"+c.bounds.size.ToString("F2"));
System.IO.File.WriteAllLines("D:/HorrorShooter/Redesign/Rescue/forest.txt",sceneData);
}}
}
