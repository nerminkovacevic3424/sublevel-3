from pathlib import Path
f=Path('Revised/Outfit.cs')
s=f.read_text().replace('mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32','mesh.indexFormat=person?UnityEngine.Rendering.IndexFormat.UInt16:UnityEngine.Rendering.IndexFormat.UInt32')
f.write_text(s)
f=Path('Revised/DeadWorker.cs')
s=f.read_text().replace('skin.BakeMesh(mesh, true);','''if(skin.name.EndsWith(" uniform")){
                    var src=skin.sharedMesh;
                    var bp=src.bindposes;
                    var poseMatrices=skin.bones.Select((t,i)=>skin.transform.worldToLocalMatrix*t.localToWorldMatrix*bp[i]).ToArray();
                    var w=src.boneWeights;var xyz=src.vertices;var norms=src.normals;
                    for(int j=0;j<xyz.Length;j++){
                        var mat=poseMatrices[w[j].boneIndex0];
                        xyz[j]=mat.MultiplyPoint3x4(xyz[j]); norms[j]=mat.MultiplyVector(norms[j]).normalized;
                    }
                    mesh.vertices=xyz;mesh.normals=norms;mesh.uv=src.uv;mesh.subMeshCount=src.subMeshCount;
                    for(int k=0;k<src.subMeshCount;k++) mesh.SetTriangles(src.GetTriangles(k),k);
                }else skin.BakeMesh(mesh,true);''')
f.write_text(s)

