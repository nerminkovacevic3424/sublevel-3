using UnityEngine;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
namespace HorrorGame.EditorTools{
public static class Refit {
 const string A="Assets/_Project/Art/",D=A+"RescueSix/";
 public static void Surface(Mesh m){
 var normals=m.normals;var original=m.normals;var vs=m.vertices;
 foreach(var group in Enumerable.Range(0,vs.Length).GroupBy(i=>vs[i])){
 foreach(int i in group){Vector3 sum=Vector3.zero;foreach(int j in group)if(Vector3.Dot(original[i],original[j])>.68f)sum+=original[j];normals[i]=sum.normalized;}
 }
 m.normals=normals;EditorUtility.SetDirty(m);
 }
 public static void Run(){
 var worker=AssetDatabase.LoadAssetAtPath<GameObject>(A+"Monsters/Soldier/Warzombie.fbx").GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh;
 var officer=AssetDatabase.LoadAssetAtPath<GameObject>(A+"Monsters/Policeman/Copzombie.fbx").GetComponentsInChildren<SkinnedMeshRenderer>().OrderByDescending(x=>x.sharedMesh.vertexCount).First().sharedMesh;
 foreach(var path in Directory.GetFiles(D,"*.asset")){
 var dst=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(!dst)continue;
 var id=Path.GetFileNameWithoutExtension(path);
 if(!id.EndsWith("Skin0")){if(!id.Contains("4x4"))Surface(dst);continue;}
 bool cop=id.StartsWith("Infected")||id.StartsWith("Howler")||id.StartsWith("Warden");
 var original=cop?officer:worker;
 if(id=="SoldierSkin0"||id=="InfectedSkin0")original=AssetDatabase.FindAssets(id.Replace("Skin0","UnderHelmet"),new[]{A+"Models"}).Select(s=>AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(s))).First(t=>t&&t.vertexCount==dst.vertexCount);
 if(original.vertexCount!=dst.vertexCount)throw new System.Exception("Mesh mismatch "+id);
 var m=Object.Instantiate(original);var verts=m.vertices;
 bool Include(int i){var v=verts[i];var x=Mathf.Abs(v.x);
 return x>(cop?.737f:.67f)||v.y>(cop?1.724f:1.718f)||(x<.126f&&v.y>(cop?1.609f:1.554f));}
 for(int s=0;s<m.subMeshCount;s++){
 var t=m.GetTriangles(s);
 m.SetTriangles(Enumerable.Range(0,t.Length/3).Where(i=>Include(t[i*3])||Include(t[i*3+1])||Include(t[i*3+2])).SelectMany(i=>new[]{t[3*i],t[3*i+1],t[3*i+2]}).ToArray(),s);
 }
 m.name=id;EditorUtility.CopySerialized(m,dst);EditorUtility.SetDirty(dst);
 Debug.Log("[Uniform] "+id+" "+m.triangles.Length/3);
 Object.DestroyImmediate(m);
 }
 AssetDatabase.SaveAssets();
 var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Phase1_Test.unity");
 var escort=GameObject.Find("Mine escort").transform;escort.position=new Vector3(-200.28f,-.01f,72.39f);
 EditorSceneManager.SaveScene(scene);
 ReleaseBuilder.BuildCheck();
 }
}}

