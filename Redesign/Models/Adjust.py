from pathlib import Path
import json
base=Path(__file__).resolve().parent
desktop=Path('C:/Users/User/Desktop/sublevel3 GPT')
p=desktop/'Unity/Assets/_Project'
out=base/'Editor'
s=(base/'Fit.cs').read_text()
s=s.replace('var old=head.Find', '''int index=0;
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
 var old=head.Find''')
s=s.replace('new Vector3(0,-.116f,-.104f)','new Vector3(0,-.105f,-.092f)').replace('new Vector3(0,-.017f,-.078f)','new Vector3(0,-.017f,-.068f)')
s=s.replace('public static void Run(){','''public static void Refine(){
 Gear("Soldier","NewHelmet",.0056f,new Vector3(0,-.105f,-.092f));
 Gear("Infected","NewMask",.143f,new Vector3(0,-.017f,-.068f));
 var gl=AssetDatabase.LoadAssetAtPath<Material>(Art+"Generated/RescueHands/Arms_arms.mat");
 gl.SetFloat("_Smoothness",.52f);EditorUtility.SetDirty(gl);
 AssetDatabase.SaveAssets();
 }
 public static void Run(){''')
(out/'Fit.cs').write_text(s)
a=(p/'Scripts/Core/AutoTest.cs').read_text(encoding='utf-8-sig')
a=a.replace('if (Part("forest"))','''if (part=="models"){
                foreach (var visit in new[]{
                    ("yard",new Vector3(-200f,.05f,69f),new Vector3(-195.2f,1f,67.6f)),
                    ("salvage",new Vector3(-199f,.05f,75f),new Vector3(-194.6f,1f,77f)),
                    ("cold_lab",new Vector3(54f,.05f,24f),new Vector3(51.4f,1.28f,24f)),
                    ("lab",new Vector3(169f,.05f,-1.9f),new Vector3(169.4f,1.25f,-4.9f))}){
                    Teleport(motor,visit.Item2,visit.Item3);
                    yield return new WaitForSeconds(1.4f);yield return Shot(visit.Item1);
                }
                var subjects=FindObjectsByType<Animator>(FindObjectsInactive.Include).Where(a=>a.name=="Suspended").ToArray();
                AutoTestChecks.Result(subjects.Length==7 && subjects.All(a=>a.runtimeAnimatorController!=null),"Seven animated specimens");
                var specimen=subjects.OrderBy(a=>Vector3.Distance(a.transform.position,motor.transform.position)).First();
                var skull=specimen.GetComponentsInChildren<Transform>().First(t=>t.name=="Skull");
                Quaternion before=skull.localRotation;
                yield return new WaitForSeconds(1.75f);
                AutoTestChecks.Result(Quaternion.Angle(before,skull.localRotation)>.05f,"Specimen neck animates in the lab");
                yield return Shot("lab_motion");
            }
            if (Part("forest"))''',1).replace('part == "all" || part == name ||','part == "all" || part == name || (part=="models" && (name=="aim" || name=="weapons")) ||')
(base/'AutoTest.cs').write_text(a)
e=(p/'Scripts/UI/EndingUI.cs').read_text(encoding='utf-8-sig')
e=e.replace('SetGroup(blackout, 0f);','''if(credits && credits.TryGetComponent<Text>(out var roll))
                roll.text += "\\n\\nRESCUE EDITION   /   CC BY 4.0\\nFirst Person arms   -   DJMaesen\\nMakarov   -   wallon\\nXPS2-1   -   3DGunsmith\\nBurned-out Cars   -   Renafox\\nGP-5   -   MattMakesSwords\\nTactical Helmet   -   Simon Coenen\\nBiomechanical Mutant   -   GAME-READY STUDIOS\\nAdapted for Unity. Sources in README.txt";
            SetGroup(blackout, 0f);''',1)
(base/'EndingUI.cs').write_text(e)
credits='\n\nADDITIONAL MODELS   /   RESCUE EDITION\nCreative Commons Attribution 4.0 International\nhttps://creativecommons.org/licenses/by/4.0/\nAcquired from the Objaverse collection. Meshes, materials and scale adapted for Unity.\n'
library=''
for k,(uid,desc) in json.loads((base/'assets.json').read_text()).items():
    title=desc.split(' [')[0].replace(' - Download Free 3D model by ',' by ')
    link=desc.split('(https:')[-1].rstrip(')')
    row='\n'+title+'\nhttps:'+link+'\n'
    library+=row
    if k not in ['Truck','Watch']: credits+=row
credits+='\nThe arms and pistol were fitted to the player animation rig. The optic has a new reticle. The two cars were separated and fitted to the mine yard. Headgear follows the existing enemy skeletons. The specimen has new skeletal weights and animation made in Blender.\n'
(base/'README.txt').write_text((desktop/'Installer/README.txt').read_text()+credits,encoding='utf8')
(base/'Sources.txt').write_text('CC BY 4.0   https://creativecommons.org/licenses/by/4.0/\nSource files from Objaverse. The delivery truck and watch are for evaluation only.\n'+library+credits,encoding='utf8')
