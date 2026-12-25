from pathlib import Path
f=Path('Revised/Outfit.cs')
s=f.read_text().replace('renderer.sharedMesh=Keep(mesh,tag+".asset");','''int count=mesh.vertexCount;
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
 renderer.sharedMesh=target;''')
s=s.replace('var tag=r.sharedMesh.name;', 'var tag=r.sharedMesh.name.Replace("Tailored_","");')
s=s.replace('EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();ReleaseBuilder.BuildCheck();','''EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
 foreach(var f in System.IO.Directory.GetFiles(Path,"Tailored_*.asset")){
 var loaded=AssetDatabase.LoadAssetAtPath<Mesh>(f);
 if(loaded.triangles.Max()>=loaded.vertexCount||loaded.boneWeights.Length!=loaded.vertexCount)throw new System.Exception("Tailored mesh failed "+f);
 }
 ReleaseBuilder.BuildCheck();''')
f.write_text(s)
f=Path('Revised/DeadWorker.cs')
s=f.read_text().replace('Version = 10','Version = 11').replace('mesh.name = "Body" + meshes.Count;', 'mesh.name = skin.name.EndsWith(" uniform")?"FieldKit":"Body"+meshes.Count;')
f.write_text(s)

