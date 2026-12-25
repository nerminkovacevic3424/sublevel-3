from pathlib import Path
s=Path('Outfit.cs').read_text()
s=s.replace('static Material Fabric(Part p){','''static Dictionary<string,Material> cloth=new();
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
 static Material Fabric(Part p){''')
s=s.replace('materials.Add(Fabric(g.First()))','materials.Add(person?Uniform(g.First()):Fabric(g.First()))')
s=s.replace('uv.Add(new Vector2(p.v[j+3],p.v[j+4])*1.6f);','uv.Add(person?new Vector2(.5f+(p.v[j]+.29f*p.v[j+2])*.5f,(p.v[j+1]+.127f*p.v[j+2])*.5f):new Vector2(p.v[j+3],p.v[j+4])*1.6f);')
s=s.replace('var renderer=where.AddComponent<SkinnedMeshRenderer>();','Refit.Surface(mesh);mesh.RecalculateTangents();var renderer=where.GetComponent<SkinnedMeshRenderer>();if(!renderer)renderer=where.AddComponent<SkinnedMeshRenderer>();')
s=s.replace('if(!dead){','if(!dead&&!model.GetComponent<DistressMotion>()){')
s=s.replace(' public static void Build(){',''' static void Tailor(Transform model){
 var r=model.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(x=>x.name.EndsWith(" uniform"));
 var tag=r.sharedMesh.name;var kind=r.name.Split(' ')[0];float scale=model.InverseTransformPoint(Bone(model,"Hips").position).y/(kind=="Police"?.9536f:.8673f);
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
 EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();ReleaseBuilder.BuildCheck();
 }
 public static void Build(){''')
Path('Revised').mkdir(exist_ok=True)
Path('Revised/Outfit.cs').write_text(s)
Path('Revised/Refit.cs').write_text(Path('Refit.cs').read_text().replace('static void Surface','public static void Surface'))
Path('Revised/DeadWorker.cs').write_text(Path('DeadWorker.cs').read_text().replace('Version = 9','Version = 10'))

