using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using HorrorGame.EditorTools;
using Object=UnityEngine.Object;
public static class Review {
 public const string Dir="Assets/_Project/Art/Models/Source~/Selection/";
 static void Note(string s)=>Debug.Log("[Review] "+s);
 public static void Wardrobe(){ArtImporter.Outfit(); Photos(); ModelPhotos.Hands();}
 public static void Run(){
 foreach(var file in Directory.GetFiles(Dir,"*.glb")){
 string key=Path.GetFileNameWithoutExtension(file);
 var g=new GltfModel(file);
 var obj=new GameObject("New"+key);
 var mats=new Dictionary<int,Material>(); var list=new List<Mesh>();
 var points=new List<Vector3>(); var indices=new List<int>();
 var normals=new List<Vector3>();var uv=new List<Vector2>();
 for(int i=0;i<g.Nodes.Count;i++){
 if(g.Nodes[i].mesh<0 || !g.IsInScene(i)) continue;
 foreach(var p in g.Read(i)){
 if(key!="Truck"){
 var b=new Bounds(p.positions[0],Vector3.zero);foreach(var v in p.positions)b.Encapsulate(v);
 Note(key+" "+i+" "+g.Nodes[i].name+" center "+b.center.ToString("F5")+" size "+b.size.ToString("F5"));
 }
 if(!mats.ContainsKey(p.material)) mats[p.material]=ArtImporter.SaveMaterial(g.ReadMaterial(p.material),"New"+key,key+p.material,Color.white,.86f);
 int start=points.Count;points.AddRange(p.positions);uv.AddRange(p.uvs);normals.AddRange(p.normals??new Vector3[p.positions.Length]);indices.AddRange(p.triangles.Select(x=>x+start));
 if(key!="Truck") Flush(i,p.material);
 }}
 if(key=="Truck")Flush(0,0);
 void Flush(int id,int mat){
 var m=new Mesh{name="Part"+id,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
 m.SetVertices(points);m.SetUVs(0,uv);m.SetNormals(normals);m.SetTriangles(indices,0);if(normals[0]==Vector3.zero)m.RecalculateNormals();m.RecalculateTangents();
 list.Add(m);var go=new GameObject(m.name);go.transform.SetParent(obj.transform,false);go.AddComponent<MeshFilter>().sharedMesh=m;go.AddComponent<MeshRenderer>().sharedMaterial=mats[mat];
 points.Clear();uv.Clear();normals.Clear();indices.Clear();
 }
 if(key=="Arms")foreach(var j in g.Joints.Take(5))Note(g.Nodes[j].name+g.JointPosition(j).ToString("F5"));
 ArtImporter.Save(obj,"New"+key,list);
 }
 AssetDatabase.SaveAssets();
 Photos();
 }
 public static void Photos(){
 foreach(var name in new[]{"NewTruck","NewWrecks","NewMutant","NewMask","NewHelmet","NewSight","NewMakarov","NewArms","NewWatch","Arms","Pistol","Rifle","F_CoveredCar","F_BurnedCarA"}){
 var asset=ArtImporter.Prefab(name); if(!asset)continue;
 using(var stage=new ModelPhotos.Stage(512,384)){
 var ob=(GameObject)PrefabUtility.InstantiatePrefab(asset,stage.Scene);
 var all=ob.GetComponentsInChildren<Renderer>();var b=all[0].bounds;
 foreach(var r in all){b.Encapsulate(r.bounds);if(name=="Pistol"||name=="Rifle")Note(name+" "+r.name+" "+r.bounds.center.ToString("F4")+" "+r.bounds.size.ToString("F4"));}
 Note(name+" total "+b.center.ToString("F4")+" "+b.size.ToString("F4"));
 if(name=="Arms")foreach(var t in ob.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("L_")).Take(4))Note(t.name+t.position.ToString("F5"));
 var cam=stage.Camera;cam.orthographic=true;float radius=b.extents.magnitude;
 cam.farClipPlane=radius*10;cam.nearClipPlane=radius*.01f;cam.orthographicSize=radius*.9f;
 Vector3 dir=new Vector3(.62f,-.32f,.85f).normalized;
 cam.transform.SetPositionAndRotation(b.center-dir*radius*3,Quaternion.LookRotation(dir));stage.Save(name);
 }}
 }
}
