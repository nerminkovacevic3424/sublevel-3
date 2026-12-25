using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HorrorGame.AI;
namespace HorrorGame.EditorTools{
public static class Outfit{
 const string Base="Assets/_Project/",Path=Base+"Art/RescueSix/";
 [System.Serializable]class Part{public string joint,mat,color;public float[] v;public int[] t;}
 [System.Serializable]class Track{public string joint;public float[] angles;}
 [System.Serializable]class Pack{public Part[] parts;public Track[] tracks;}
 static Dictionary<string,Pack> packs=new();
 static Pack Read(string name){
 if(!packs.ContainsKey(name))packs[name]=JsonUtility.FromJson<Pack>(AssetDatabase.LoadAssetAtPath<TextAsset>(Path+name+".bytes").text);
 return packs[name];}
 static T Keep<T>(T item,string path)where T:Object{
 T old=AssetDatabase.LoadAssetAtPath<T>(Path+path);
 if(old){EditorUtility.CopySerialized(item,old);Object.DestroyImmediate(item);EditorUtility.SetDirty(old);return old;}
 AssetDatabase.CreateAsset(item,Path+path);return item;
 }
 static Dictionary<string,Material> cloth=new();
 static Material Uniform(Part p){
 if(cloth.TryGetValue(p.mat,out var mat))return mat;
 string path=Path+"Wear/"+p.mat;
 var albedo=AssetDatabase.LoadAssetAtPath<Texture2D>(path+".png");if(!albedo)return Fabric(p);
 var normal=(TextureImporter)AssetImporter.GetAtPath(path+"_n.png");
 if(normal.textureType!=TextureImporterType.NormalMap){normal.textureType=TextureImporterType.NormalMap;normal.SaveAndReimport();}
 mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.name="Distressed "+p.mat;
 mat.SetTexture("_BaseMap",albedo);mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path+"_n.png"));
 mat.SetFloat("_BumpScale",.88f);mat.EnableKeyword("_NORMALMAP");
 mat.SetFloat("_Smoothness",.84f);mat.SetFloat("_SmoothnessTextureChannel",1);mat.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
 if(p.mat=="reflect"){mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",new Color(.035f,.028f,.009f));}
 cloth[p.mat]=Keep(mat,"Wear/"+p.mat+".mat");return cloth[p.mat];
 }
 static Material Fabric(Part p){
 string path=p.mat+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(Path+path);
 if(m)return m;
 m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.name=p.mat;
 ColorUtility.TryParseHtmlString("#"+p.color,out var color);
 bool metal=p.mat=="steel"||p.mat=="brass";
 m.SetFloat("_Metallic",metal?.57f:.04f);m.SetFloat("_Smoothness",p.mat=="glass"?.85f:metal?.46f:.24f);
 var tex=new Texture2D(256,256,TextureFormat.RGBA32,true);tex.name=p.mat+" weave";var pixels=new Color32[65536];
 var rand=new System.Random(67);
 for(int i=0;i<pixels.Length;i++){
 int x=i%256,y=i/256;float u=x/256f,v=y/256f;
 float Noise(float f)=>Mathf.PerlinNoise(u*f+3.45f,v*f+.82f);
 float wear=.75f+.35f*Noise(10)+.14f*(float)rand.NextDouble();
 if(p.mat=="army"||p.mat=="moss"){float camouflage=Noise(8)+Noise(31)*.36f;wear*=camouflage<.52f?.59f:camouflage>.79f?1.36f:1;}
 if(p.mat=="navy"||p.mat=="rust"||p.mat=="army"||p.mat=="canvas")wear*=(x%7==0||y%7==0)?.86f:1;
 if(Noise(17)+Noise(43)*.43f>.98f)wear*=.62f;
 Color c=color*wear;c.a=1;pixels[i]=c;
 }
 tex.SetPixels32(pixels);tex.Apply();m.mainTexture=Keep(tex,p.mat+".asset");
 if(p.mat=="lamp"||p.mat=="reflect"||p.mat=="red"){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*(p.mat=="lamp"?1.3f:.13f));}
 return Keep(m,path);
 }
 static Transform Bone(Transform root,string name)=>root.GetComponentsInChildren<Transform>(true).First(t=>t.name.Split(':').Last()==name);
 static void MeshFor(GameObject where,Transform model,string kind,string tag,float scale,bool helmet,bool dead){
 var pack=Read(kind);bool person=model;
 var groups=pack.parts.Where(p=>!helmet||p.joint!="Head").GroupBy(p=>p.mat).ToList();
 var mesh=new Mesh{name=tag};mesh.indexFormat=person?UnityEngine.Rendering.IndexFormat.UInt16:UnityEngine.Rendering.IndexFormat.UInt32;
 var points=new List<Vector3>();var uv=new List<Vector2>();var weights=new List<BoneWeight>();var bones=new List<Transform>();var materials=new List<Material>();var tris=new List<List<int>>();
 foreach(var g in groups){
 materials.Add(person?Uniform(g.First()):Fabric(g.First()));var ids=new List<int>();tris.Add(ids);
 foreach(var p in g){
 int idx=points.Count,bi=0;
 if(person){var b=Bone(model,p.joint);if(!bones.Contains(b))bones.Add(b);bi=bones.IndexOf(b);}
 for(int j=0;j<p.v.Length;j+=5){
 points.Add(new Vector3(p.v[j],p.v[j+1],p.v[j+2])*scale);uv.Add(person?new Vector2(.5f+(p.v[j]+.29f*p.v[j+2])*.5f,(p.v[j+1]+.127f*p.v[j+2])*.5f):new Vector2(p.v[j+3],p.v[j+4])*1.6f);
 if(person)weights.Add(new BoneWeight{boneIndex0=bi,weight0=1});
 }
 foreach(int i in p.t)ids.Add(idx+i);
 }}
 mesh.SetVertices(points);mesh.SetUVs(0,uv);mesh.subMeshCount=tris.Count;
 for(int j=0;j<tris.Count;j++)mesh.SetTriangles(tris[j],j);
 mesh.RecalculateNormals();mesh.RecalculateBounds();
 if(person){
 mesh.boneWeights=weights.ToArray();mesh.bindposes=bones.Select(t=>t.worldToLocalMatrix*where.transform.localToWorldMatrix).ToArray();
 Refit.Surface(mesh);mesh.RecalculateTangents();var renderer=where.GetComponent<SkinnedMeshRenderer>();if(!renderer)renderer=where.AddComponent<SkinnedMeshRenderer>();renderer.bones=bones.ToArray();renderer.rootBone=Bone(model,"Hips");
 int count=mesh.vertexCount;
 var finalPath=Path+"Tailored_"+tag+".asset";
 var target=AssetDatabase.LoadAssetAtPath<Mesh>(finalPath);
 if(!target){target=mesh;AssetDatabase.CreateAsset(mesh,finalPath);}
 else{
 target.Clear(false);target.indexFormat=mesh.indexFormat;target.vertices=mesh.vertices;target.normals=mesh.normals;target.uv=mesh.uv;
 target.tangents=mesh.tangents;target.bindposes=mesh.bindposes;target.boneWeights=mesh.boneWeights;target.subMeshCount=mesh.subMeshCount;
 for(int i=0;i<mesh.subMeshCount;i++)target.SetTriangles(mesh.GetTriangles(i),i);
 target.RecalculateBounds();EditorUtility.SetDirty(target);Object.DestroyImmediate(mesh);}
 if(count!=target.vertexCount||target.triangles.Length!=groups.SelectMany(g=>g).Sum(p=>p.t.Length))throw new System.Exception("Cloth verification failed "+tag);
 Debug.Log("[Checked] "+tag+" "+count+" "+target.triangles.Length/3);
 renderer.sharedMesh=target;renderer.sharedMaterials=materials.ToArray();renderer.updateWhenOffscreen=true;
 if(!dead&&!model.GetComponent<DistressMotion>()){
 var motion=model.gameObject.AddComponent<DistressMotion>();motion.tracks=pack.tracks.Select(t=>new DistressMotion.Track{bone=Bone(model,t.joint),angles=t.angles}).ToArray();
 }
 }else{
 where.AddComponent<MeshFilter>().sharedMesh=Keep(mesh,tag+".asset");where.AddComponent<MeshRenderer>().sharedMaterials=materials.ToArray();
 }
 }
 public static void Dress(GameObject g,string kind,string tag,bool dead=false){
 Transform model=g.transform;
 foreach(var t in g.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("PPE_")||t.name=="Eye_L"||t.name=="Eye_R"))t.gameObject.SetActive(false);
 bool police=kind=="Police";float scale=model.InverseTransformPoint(Bone(model,"Hips").position).y/(police?.9536f:.8673f);
 int index=0;
 foreach(var skin in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
 if(!skin.sharedMesh||skin.sharedMesh.vertexCount<3000)continue;
 var m=Object.Instantiate(skin.sharedMesh);var baked=new Mesh();skin.BakeMesh(baked);
 var verts=baked.vertices.Select(x=>model.InverseTransformPoint(skin.transform.TransformPoint(x))/scale).ToArray();
 bool Exposed(int j){var v=verts[j];float x=Mathf.Abs(v.x);
 return (v.y>(police?1.452f:1.36f)&&(x<.116f||v.y>(police?1.532f:1.427f)))||x>(police?.677f:.591f);}
 for(int sm=0;sm<m.subMeshCount;sm++){
 var t=m.GetTriangles(sm);var list=new List<int>();
 for(int j=0;j<t.Length;j+=3)if(Exposed(t[j])||Exposed(t[j+1])||Exposed(t[j+2])){list.Add(t[j]);list.Add(t[j+1]);list.Add(t[j+2]);}
 m.SetTriangles(list,sm);
 }
 Object.DestroyImmediate(baked);skin.sharedMesh=Keep(m,tag+"Skin"+index+++".asset");
 }
 var obj=new GameObject(kind+" uniform");obj.layer=g.layer;obj.transform.SetParent(model,false);
 MeshFor(obj,model,kind,tag,scale,tag=="Soldier",dead);
 }
 static void Park(string kind,string name,float x,float z,float angle){
 var go=new GameObject(name);MeshFor(go,null,kind,kind,1,false,false);
 go.transform.SetPositionAndRotation(new Vector3(x,Phase22Forest.Height(x+200,z)-.012f,z),Quaternion.Euler(0,angle,0));
 var b=go.AddComponent<BoxCollider>();b.size=new Vector3(2.36f,kind=="Medic4x4"?2.44f:2.29f,4.85f);b.center=Vector3.up*b.size.y*.5f;
 Debug.Log("[Uniform] parked "+name+" "+go.transform.position);
 }
 static void Tailor(Transform model){
 var r=model.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(x=>x.name.EndsWith(" uniform"));
 var tag=r.sharedMesh.name.Replace("Tailored_","");var kind=r.name.Split(' ')[0];float scale=model.InverseTransformPoint(Bone(model,"Hips").position).y/(kind=="Police"?.9536f:.8673f);
 Debug.Log("[Tailor] "+kind+" "+tag+" "+scale);
 MeshFor(r.gameObject,model,kind,tag,scale,tag=="Soldier",false);
 EditorUtility.SetDirty(r);
 }
 public static void TailorAll(){
 EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
 foreach(string id in new[]{"Stalker","Crawler","Brute","Overseer","Soldier","Warden","Howler","Infected"}){
 string path=Base+"Prefabs/Enemies/Monsters/"+id+".prefab";
 var g=PrefabUtility.LoadPrefabContents(path);
 try{Tailor(g.transform.Find("Model"));PrefabUtility.SaveAsPrefabAsset(g,path);}finally{PrefabUtility.UnloadPrefabContents(g);}
 }
 DeadWorker.Make();AssetDatabase.SaveAssets();
 var scene=EditorSceneManager.OpenScene(Base+"Scenes/Phase1_Test.unity");
 foreach(var a in Object.FindObjectsByType<Animator>(FindObjectsInactive.Include).Where(a=>a.name=="RescueDetail"||a.name=="Suspended"))Tailor(a.transform);
 EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
 foreach(var f in System.IO.Directory.GetFiles(Path,"Tailored_*.asset")){
 var loaded=AssetDatabase.LoadAssetAtPath<Mesh>(f);
 if(loaded.triangles.Max()>=loaded.vertexCount||loaded.boneWeights.Length!=loaded.vertexCount)throw new System.Exception("Tailored mesh failed "+f);
 }
 ReleaseBuilder.BuildWardrobe();ReleaseBuilder.Build();
 }
 public static void Build(){
 EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
 foreach(string id in new[]{"Stalker","Crawler","Brute","Overseer","Soldier","Warden","Howler","Infected"}){
 string path=Base+"Prefabs/Enemies/Monsters/"+id+".prefab";
 var g=PrefabUtility.LoadPrefabContents(path);
 try{
 var model=g.transform.Find("Model");
 if(!model.GetComponent<DistressMotion>()){
 Dress(model.gameObject,id switch{"Soldier" or "Overseer"=>"Army","Warden" or "Howler" or "Infected"=>"Police",_=>"Miner"},id);
 PrefabUtility.SaveAsPrefabAsset(g,path);}
 }finally{PrefabUtility.UnloadPrefabContents(g);}
 }
 DeadWorker.Make();
 var scene=EditorSceneManager.OpenScene(Base+"Scenes/Phase1_Test.unity");
 int n=0;
 foreach(var a in Object.FindObjectsByType<Animator>(FindObjectsInactive.Include).Where(a=>a.name=="RescueDetail"||a.name=="Suspended")){
 if(!a.GetComponent<DistressMotion>())Dress(a.gameObject,"Miner","Worker"+n++);
 }
 if(!GameObject.Find("Convoy 14")){
 Park("Patrol4x4","Convoy 14",-178.3f,43.5f,-78);
 Park("Medic4x4","Field ambulance",-221.6f,44.4f,99);
 Park("Patrol4x4","Mine escort",-202.25f,71.9f,-171);
 }
 Debug.Log("[Uniform] scenes "+n+" actors "+Object.FindObjectsByType<DistressMotion>(FindObjectsInactive.Include).Length);
 EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
 foreach(var f in System.IO.Directory.GetFiles(Path,"Tailored_*.asset")){
 var loaded=AssetDatabase.LoadAssetAtPath<Mesh>(f);
 if(loaded.triangles.Max()>=loaded.vertexCount||loaded.boneWeights.Length!=loaded.vertexCount)throw new System.Exception("Tailored mesh failed "+f);
 }
 ReleaseBuilder.BuildWardrobe();ReleaseBuilder.Build();
 }
}}


