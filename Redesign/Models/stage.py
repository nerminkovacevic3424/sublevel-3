from pathlib import Path
import shutil
base=Path(__file__).resolve().parent
src=base.parents[1]/'Horror/My project/Assets/_Project/Editor'
out=base/'Editor'
out.mkdir(exist_ok=True)
def get(n):return (src/(n+'.cs')).read_text(encoding='utf-8-sig')
def write(n,s):(out/(n+'.cs')).write_text(s,encoding='utf8')
a=get('ArtImporter')
hand=a[a.index('private static void ImportArms()'):a.index('private const float BodyScale')]
hand=hand[:hand.index('all[1].SetFloat')]+hand[hand.index('var mats = new List<Material>();'):]
hand=hand.replace('ImportArms()', 'RescueHands()').replace('"/Arms.glb"','"/Selection/Arms.glb"').replace('"Arms"', '"RescueHands"').replace('ArmScale','0.01055f').replace('new Color(0.8f, 0.71f, 0.66f)','new Color(.82f,.83f,.8f)')
new='''
        public static void Outfit()
        {
            RescueHands();
            ImportWeapon(new Job {
                name="RescuePistol",file="Selection/Makarov.glb", origin=V(0,-.72f,-3.32f),scale=Vector3.one*.0121f,
                parts=new[]{
                    new Part{name="Body",nodes=new[]{6,16}},
                    new Part{name="Magazine",nodes=new[]{14}},
                    new Part{name="Slide",nodes=new[]{8,10}},
                    new Part{name="Hammer",nodes=new[]{12},pivot=V(0,3.35f,-5.95f)},
                    new Part{name="Round",nodes=new[]{4}},
                    new Part{name="Trigger",nodes=new[]{18},pivot=V(0,2.85f,.62f)}
                }});
        }
        '''
write('ArtImporter',a.replace('private const float BodyScale',new+hand+'private const float BodyScale'))
w=get('WeaponArt').replace('ArtImporter.Prefab("Arms")','ArtImporter.Prefab("RescueHands")').replace('Copy(ArtImporter.Prefab(weapon), model','Copy(ArtImporter.Prefab(weapon=="Pistol" ? "RescuePistol" : weapon), model')
w=w.replace('0.062f, 0.178f), sightHeight = 0.0775f','0.062f, 0.124f), sightHeight = 0.078f')
w=w.replace('s.gun = Copy','s.gun = Copy').replace('AddArms(s);','''AddArms(s);
            if (weapon=="Rifle")
            {
                var scope=Copy(ArtImporter.Prefab("NewSight"),s.gun,"RescueOptic");
                foreach(int i in new[]{4,6,26}) Object.DestroyImmediate(scope.Find("Part"+i).gameObject);
                scope.localScale=Vector3.one*.0102f;
                scope.localRotation=Quaternion.Euler(0,180,0);
                scope.localPosition=V(.00004f,.078f,.109f);
            }''').replace('sightHeight = 0.114f','sightHeight = .12361f')
write('WeaponArt',w)
write('ModelPhotos',get('ModelPhotos').replace('"Temp/Photos"','"../QA/Studio"'))
write('Review',(base/'Review.cs').read_text().replace('public static void Run(){','public static void Wardrobe(){ArtImporter.Outfit(); Photos(); ModelPhotos.Hands();}\n public static void Run(){'))

w=w.replace('scope.localPosition=V(.00004f,.078f,.109f);','''scope.localPosition=V(.00004f,.083f,.109f);
                var dot=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(dot.GetComponent<Collider>());
                dot.name="Emitter";dot.transform.SetParent(s.gun,false);
                dot.transform.localPosition=V(0,.12861f,.105f);dot.transform.localScale=Vector3.one*.0016f;
                string path="Assets/_Project/Art/Models/Emitter.mat";
                var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mat.SetColor("_BaseColor",new Color(5f,.08f,.015f));AssetDatabase.CreateAsset(mat,path);}
                dot.GetComponent<MeshRenderer>().sharedMaterial=mat;''').replace('.12361f','.12861f')
w=w.replace('at + V(-0.004f, -0.04f, 0.004f)','at + V(-0.009f, -0.029f, -0.006f)').replace('both, false, true, HandPoser.Thumb.Along);','''both, false, true, HandPoser.Thumb.Along);
            for (int f=1;f<5;f++){
                var fingersPose=s.leftGrip.fingers;
                fingersPose[f*3]=Quaternion.Euler(28f,0,0);
                fingersPose[f*3+1]=Quaternion.Euler(64f,0,0);
                fingersPose[f*3+2]=Quaternion.Euler(41f,0,0);
            }''')
write('WeaponArt',w)
shutil.copy(base/'Fit.cs',out)
