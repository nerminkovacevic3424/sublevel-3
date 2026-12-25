using System;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Animations;
using HorrorGame.EditorTools;
using HorrorGame.Weapons;
using Object=UnityEngine.Object;
public static class Fit
{
 const string Art="Assets/_Project/Art/Models/";
 const string Fbx=Art+"Suspended.fbx";
 const string Prefabs="Assets/_Project/Prefabs/";
 static void Note(string s)=>Debug.Log("[Fit] "+s);
 static void Player(){
 string path=Prefabs+"Player.prefab";
 var p=PrefabUtility.LoadPrefabContents(path);
 try{
 var weapons=p.GetComponentsInChildren<Weapon>(true);
 foreach(var w in weapons){
 var model=w.transform.Find("Model"); if(!model)continue;
 Vector3 pos=model.localPosition; Quaternion rot=model.localRotation;
 var spec=WeaponArt.Build(w.name,model);
 model.localPosition=pos;model.localRotation=rot;
 var so=new SerializedObject(w);so.FindProperty("sightHeight").floatValue=spec.sightHeight;so.ApplyModifiedPropertiesWithoutUndo();
 if(w.name=="Pistol" && model.Find("Muzzle")) model.Find("Muzzle").localPosition=spec.muzzle;
 foreach(Transform t in w.GetComponentsInChildren<Transform>(true))t.gameObject.layer=w.gameObject.layer;
 Note(w.name+" height "+spec.sightHeight);
 }
 if(weapons.Length!=8)throw new Exception("Weapon count "+weapons.Length);
 PrefabUtility.SaveAsPrefabAsset(p,path);
 }finally{PrefabUtility.UnloadPrefabContents(p);}
 }
 static void Gear(string who,string model,float scale,Vector3 at){
 string path=Prefabs+"Enemies/Monsters/"+who+".prefab";
 var p=PrefabUtility.LoadPrefabContents(path);
 try{
 var eyes=p.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Eye_R"||t.name=="Eye_L").ToArray();
 var head=eyes.First().parent;
 Vector3 mid=(eyes[0].position+eyes[1].position)*.5f;
 int index=0;
 foreach(var skin in p.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
     int j=Array.IndexOf(skin.bones,head);
     if(j<0)continue;
     var original=skin.sharedMesh;
     string pathMesh=Art+who+"UnderHelmet"+(index++)+".asset";
     if(AssetDatabase.GetAssetPath(original)==pathMesh)continue;
     var mesh=Object.Instantiate(original);
     Vector3[] vertices=mesh.vertices;
     var weights=mesh.boneWeights;
     Matrix4x4 toWorld=head.localToWorldMatrix*mesh.bindposes[j];
     var inverse=toWorld.inverse;
     var centre=mid+new Vector3(0,-.01f,-.081f);
     int moved=0;
     for(int i=0;i<vertices.Length;i++){
        if(weights[i].boneIndex0!=j) continue;
        Vector3 v=toWorld.MultiplyPoint3x4(vertices[i])-centre;
        if(v.y<-.098f)continue;
        float r=who=="Soldier"?.089f:.077f;
        if(v.magnitude<=r)continue;
        float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.098f,-.037f,v.y));
        vertices[i]=inverse.MultiplyPoint3x4(centre+Vector3.Lerp(v,v.normalized*r,blend));
        moved++;
     }
     mesh.vertices=vertices;mesh.RecalculateBounds();
     var saved=AssetDatabase.LoadAssetAtPath<Mesh>(pathMesh);
     if(saved)EditorUtility.CopySerialized(mesh,saved);
     else {AssetDatabase.CreateAsset(mesh,pathMesh);saved=mesh;}
     skin.sharedMesh=saved;
     Note(who+" fitted "+moved+" vertices");
 }
 var old=head.Find("RescueGear");if(old)Object.DestroyImmediate(old.gameObject);
 var piece=Object.Instantiate(ArtImporter.Prefab(model));
 piece.name="RescueGear";piece.transform.position=mid+at;piece.transform.rotation=p.transform.rotation;
 piece.transform.localScale=Vector3.one*scale;
 piece.transform.SetParent(head,true);
 foreach(var t in piece.GetComponentsInChildren<Transform>())t.gameObject.layer=head.gameObject.layer;
 Note(who+" eyes "+mid+" head "+head.position);
 PrefabUtility.SaveAsPrefabAsset(p,path);
 using(var stage=new ModelPhotos.Stage(600,500)){
 var ob=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),stage.Scene);
 stage.Camera.fieldOfView=40;
 Vector3 look=mid+Vector3.down*.055f;
 stage.Camera.transform.position=mid+new Vector3(.28f,.06f,.78f);stage.Camera.transform.LookAt(look);
 stage.Save("Fit"+who);
 }
 }finally{PrefabUtility.UnloadPrefabContents(p);}
 }
 static AnimatorController Loop(){
 var importer=(ModelImporter)AssetImporter.GetAtPath(Fbx);
 importer.animationType=ModelImporterAnimationType.Generic;
 importer.importAnimation=true;
 importer.materialImportMode=ModelImporterMaterialImportMode.None;
 importer.SaveAndReimport();
 var clips=importer.defaultClipAnimations;
 foreach(var c in clips){c.loopTime=true;c.name="Suspended";}
 importer.clipAnimations=clips;importer.SaveAndReimport();
 var clip=AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<AnimationClip>().First(x=>!x.name.StartsWith("__"));
 Note("Blender loop: "+clip.length+" seconds");
 string path=Art+"Specimen.controller";
 var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
 if(!controller){controller=AnimatorController.CreateAnimatorControllerAtPath(path);controller.AddMotion(clip);}
 return controller;
 }
 static void Environment(){
 var ctrl=Loop();
 var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Phase1_Test.unity");
 var ts=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).ToArray();
 var tanks=ts.Where(t=>t.name.StartsWith("Tank_") && t.Find("Capsule")).ToArray();
 int count=0;
 foreach(var tank in tanks){
 if(tank.Find("Suspended"))continue;
 var body=ts.FirstOrDefault(t=>t.name.StartsWith("F_Corpse") && Vector2.Distance(new Vector2(t.position.x,t.position.z),new Vector2(tank.position.x,tank.position.z))<.25f);
 if(!body){Note("No matching corpse "+tank.position);continue;}
 body.gameObject.SetActive(false);
 var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Fbx),tank);
 go.name="Suspended";
 go.transform.position=tank.position+Vector3.up*.39f;
 go.transform.rotation=Quaternion.Euler(0,(tank.position.x<100?90:0)+(count%3-1)*23,0);
 var anim=go.GetComponent<Animator>();if(!anim)anim=go.AddComponent<Animator>();
 anim.runtimeAnimatorController=ctrl;anim.applyRootMotion=false;
 foreach(var r in go.GetComponentsInChildren<SkinnedMeshRenderer>()){
 r.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Art+"Generated/NewMutant/Mutant"+(r.name.Contains("Thorax")?"0":"1")+".mat");
 Note("Tank "+tank.position+" "+r.name+" "+r.bounds);
 }
 count++;
 }
 Note("Specimens "+count+" / "+tanks.Length);
 foreach(var car in ts.Where(t=>t.name=="F_BurnedCarA"||t.name=="F_CoveredCar")){
 if(car.Find("Salvage"))continue;
 if(car.position.z<50)continue;
 var box=car.GetComponent<BoxCollider>();
 if(!box)continue;
 var rs=car.GetComponentsInChildren<MeshRenderer>();
 foreach(var r in rs)r.enabled=false;
 var part=ArtImporter.Prefab("NewWrecks").transform.Find(car.name=="F_CoveredCar"?"Part6":"Part4");
 var shell=Object.Instantiate(part,car,false);shell.name="Salvage";
 var b=shell.GetComponent<MeshFilter>().sharedMesh.bounds;
 var scale=new Vector3(Mathf.Min(box.size.x,b.size.x*box.size.z/b.size.z*1.12f)/b.size.x,box.size.y/b.size.y,box.size.z/b.size.z);
 shell.localScale=scale;
 shell.localPosition=box.center-Vector3.Scale(b.center,scale);
 Note("Salvage "+car.position+" size "+box.size);
 }
 var pickup=ts.FirstOrDefault(t=>t.name=="Pickup_Pistol");
 if(pickup){
 var gun=pickup.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="Gun");
 if(gun)WeaponArt.BuildPickup("Pistol",gun.parent,true);
 }
 EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
 }
 public static void Check(){Refine();ReleaseBuilder.BuildCheck();} public static void Refine(){
 Gear("Soldier","NewHelmet",.0056f,new Vector3(0,-.105f,-.092f));
 Gear("Infected","NewMask",.143f,new Vector3(0,-.017f,-.068f));
 var gl=AssetDatabase.LoadAssetAtPath<Material>(Art+"Generated/RescueHands/Arms_arms.mat");
 gl.SetFloat("_Smoothness",.52f);EditorUtility.SetDirty(gl);
 AssetDatabase.SaveAssets();
 }
 public static void Run(){
 Player();
 Gear("Soldier","NewHelmet",.0056f,new Vector3(0,-.105f,-.092f));
 Gear("Infected","NewMask",.143f,new Vector3(0,-.017f,-.068f));
 Environment();
 AssetDatabase.SaveAssets();
 ModelPhotos.Hands();
 }
}

