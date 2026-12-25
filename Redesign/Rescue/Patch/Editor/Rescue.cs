using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using HorrorGame.AI;
namespace HorrorGame.EditorTools {
public static class Rescue {
 const string Base="Assets/_Project/";
 static Material MaterialFor(string id,Color col,bool bright=false){
 string path=Base+"Materials/Rescue"+id+".mat";
 var m=AssetDatabase.LoadAssetAtPath<Material>(path);
 if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
 m.color=col;m.SetFloat("_Smoothness",.32f);
 if(bright){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",col*.19f);}
 EditorUtility.SetDirty(m);return m;
 }
 static Transform Part(Transform parent,Vector3 at,Vector3 size,Material mat,PrimitiveType shape=PrimitiveType.Sphere){
 var g=GameObject.CreatePrimitive(shape);Object.DestroyImmediate(g.GetComponent<Collider>());g.name="PPE_"+mat.name;
 g.transform.position=at;g.transform.localScale=size;g.transform.SetParent(parent,true);g.GetComponent<Renderer>().sharedMaterial=mat;return g.transform;
 }
 static Transform Bone(GameObject g,string key)=>g.GetComponentsInChildren<Transform>(true).First(t=>t.name.EndsWith(":"+key)||t.name==key);
 static void Bands(GameObject g,Material m){
 foreach(string side in new[]{"Left","Right"}){
 var b=Bone(g,side+"Leg");var foot=Bone(g,side+"Foot");
 foreach(float pos in new[]{.49f,.63f})Part(b,Vector3.Lerp(b.position,foot.position,pos),new Vector3(.135f,.011f,.143f),m,PrimitiveType.Cylinder);
 }}
 public static void Armband(GameObject g){Bands(g,MaterialFor("Olive",new Color(.23f,.28f,.13f)));}
 public static void Miner(GameObject g){
 var h=Bone(g,"Head");var u=Vector3.up;var f=Vector3.forward;
 var yellow=MaterialFor("Hardhat",new Color(.71f,.32f,.027f));var strip=MaterialFor("Tape",new Color(.48f,.49f,.31f),true);
 var rubber=MaterialFor("Rubber",new Color(.075f,.063f,.046f));
 var p=h.position+u*.14f;
 Part(h,p,new Vector3(.277f,.202f,.308f),yellow);
 Part(h,p-u*.024f+f*.018f,new Vector3(.305f,.027f,.384f),yellow);
 Part(h,p+u*.076f,new Vector3(.078f,.062f,.217f),yellow);
 Part(h,p+u*.009f,new Vector3(.284f,.022f,.317f),rubber);
 Part(h,p+u*.016f+f*.15f,Vector3.one*.095f,rubber);
 Part(h,p+u*.016f+f*.179f,Vector3.one*.061f,strip);
 Bands(g,strip);
 foreach(string side in new[]{"Left","Right"}){
 var b=Bone(g,side+"Arm");var e=Bone(g,side+"ForeArm");
 Part(b,Vector3.Lerp(b.position,e.position,.52f),new Vector3(.14f,.054f,.14f),yellow,PrimitiveType.Cylinder).up=e.position-b.position;
 Part(b,Vector3.Lerp(b.position,e.position,.52f),new Vector3(.143f,.013f,.143f),strip,PrimitiveType.Cylinder).up=e.position-b.position;
 }}
 static GameObject Figure(Transform parent, Vector3 pos,Quaternion rot,float scale){
 var body=Phase9MonsterBuilder.MakeSoldier();body.name="RescueDetail";Miner(body);
 var anim=body.GetComponent<Animator>();
 anim.runtimeAnimatorController=AssetDatabase.LoadAssetAtPath<GameObject>(Base+"Prefabs/Enemies/Monsters/Soldier.prefab").GetComponentInChildren<Animator>().runtimeAnimatorController;
 anim.applyRootMotion=false;
 body.transform.localScale*=scale;body.transform.SetPositionAndRotation(pos,rot);body.transform.SetParent(parent,true);return body;
 }
 public static void Prepare(){
 EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
 Phase9MonsterBuilder.RescueModels();DeadWorker.Make();
 foreach(var id in new[]{"Stalker","Crawler","Brute","Soldier","Howler","Warden","Overseer","Infected"}){
 var data=AssetDatabase.LoadAssetAtPath<EnemyData>(Base+"Settings/Enemies/"+id+".asset");
 data.displayName=id switch {"Infected"=>"Patrol officer","Howler"=>"Radio officer","Warden"=>"Sergeant Krall","Overseer"=>"Army squad leader","Soldier"=>"Rescue soldier","Crawler"=>"Injured miner","Brute"=>"Shift foreman",_=>"Mine worker"};EditorUtility.SetDirty(data);
 }
 AssetDatabase.SaveAssets();
 var scene=EditorSceneManager.OpenScene(Base+"Scenes/Phase1_Test.unity");
 var ts=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
 int count=0;
 foreach(var t in ts.Where(t=>t.name=="Suspended").ToArray()){
 var tank=t.parent;var rot=t.rotation;Object.DestroyImmediate(t.gameObject);
 var g=Figure(tank,tank.position+Vector3.up*.36f,rot,.79f);g.name="Suspended";count++;
 }
 Debug.Log("[Rescue] tanks "+count);
 foreach(var t in ts.Where(t=>t&&t.name=="F_Corpse").ToArray()){
 foreach(var r in t.GetComponentsInChildren<Renderer>(true))r.enabled=false;
 if(t.gameObject.activeSelf)Figure(t,t.position,t.rotation,.81f);
 }
 foreach(var t in ts.Where(t=>t&&t.name=="F_CoveredBody").ToArray()){
 var r=t.GetComponentInChildren<Renderer>(true);if(!r)continue;
 var b=r.bounds;Debug.Log("[Rescue] sheet "+b);r.enabled=false;
 var g=Object.Instantiate(ArtImporter.Prefab("F_OfficerFallen"));
 g.name="FallenPatrol";g.transform.SetPositionAndRotation(new Vector3(b.center.x,b.min.y,b.center.z),Quaternion.Euler(0,b.size.x>b.size.z?90:0,0));g.transform.SetParent(t,true);
 }
 foreach(var anim in Object.FindObjectsByType<Animator>(FindObjectsInactive.Include)){
 if(!anim||anim.GetComponentInParent<EnemyBrain>(true)||anim.name=="Suspended")continue;
 var skins=anim.GetComponentsInChildren<SkinnedMeshRenderer>(true);
 if(skins.Length==0)continue;
 string path=string.Join(",",skins.Select(s=>AssetDatabase.GetAssetPath(s.sharedMesh)));
 Debug.Log("[Rescue] extra "+anim.name+" "+anim.transform.position+" "+path);
 if(!path.Contains("/Monsters/")||path.Contains("Copzombie")||path.Contains("Warzombie"))continue;
 foreach(var sk in skins)sk.sharedMesh=null;
 foreach(var r in anim.GetComponentsInChildren<Renderer>(true))r.enabled=false;
 Figure(anim.transform,anim.transform.position,anim.transform.rotation,1);
 }
 foreach(var t in ts.Where(t=>t&&(t.name=="Body_Ruiz"||t.name=="Body_Guard"||t.name=="Body_L2_Guard"))){
 foreach(var r in t.GetComponentsInChildren<Renderer>(true))r.enabled=false;
 var replacement=Object.Instantiate(ArtImporter.Prefab(t.name=="Body_Ruiz"?"F_SoldierSitting":"F_OfficerSitting"));
 replacement.transform.SetParent(t,false);
 }
 foreach(var skin in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include).Where(x=>x.enabled).GroupBy(x=>AssetDatabase.GetAssetPath(x.sharedMesh)))Debug.Log("[Rescue] skin "+skin.Count()+" "+skin.Key);
 foreach(var e in Object.FindObjectsByType<EnemyBrain>(FindObjectsInactive.Include))if(!e.GetComponentInChildren<Animator>(true))Debug.LogError("[Rescue] missing body "+e.name);
 EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
 ReleaseBuilder.BuildCheck();ReleaseBuilder.Build();
 }
}}

