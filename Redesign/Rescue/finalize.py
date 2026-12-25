import hashlib,wave,shutil,json,re
from pathlib import Path
r=Path("Patch")
d=Path(r'C:\Users\User\Desktop\sublevel3 GPT')
a=d/'Unity/Assets/_Project'
def mod(f,*pairs):
 p=r/f;s=p.read_text(encoding='utf8')
 for old,new in pairs:
  assert old in s,old
  s=s.replace(old,new)
 p.write_text(s,encoding='utf8')
def ref(n):
 f=Path("Audio/Rescue/"+n+".wav");shutil.copy(f,r/f)
 guid=hashlib.md5(('Rescue6_'+n).encode()).hexdigest()
 (r/(str(f)+'.meta')).write_text('fileFormatVersion: 2\nguid: '+guid+'\n')
 return '{fileID: 8300000, guid: '+guid+', type: 3}'
def rows(ns):return ''.join('  - '+ref(n)+'\n' for n in ns)
lines=json.load(open('close.json'))['lines']
p=r/'Prefabs/Player.prefab';s=p.read_text()
s=s[:s.index('  epilogueLines:')]+'  epilogueLines:\n'+''.join('  - '+json.dumps(row['text'])+'\n' for row in lines[1:])+'  epilogueTime: 3.2\n  lastLineClip: {fileID: 0}\n  epilogueClips:\n'+rows(['close1','close2','close3','last0'])+s[s.index('  musicSource:',s.index('  epilogueClips:')):]
s=s[:s.index('  gasps:')]+'  gasps:\n'+rows(['breath1','breath2','breath3'])+'  panting:\n'+rows(['breath5','breath6','breath7'])+s[s.index('  chased:'):]
s=s.replace('Generated with Chatterbox by Resemble AI, after recordings in','Sergeant Vega and County Dispatch - Sound voice catalog\n\n    Additional legacy audio credits\n\n    Chatterbox by Resemble AI, after recordings in').replace('YOU ESCAPED SUBLEVEL 3','RESCUE SIX   /   ONE SURVIVOR')
p.write_text(s)
mod('Scenes/Phase1_Test.unity',('{fileID: 8300000, guid: 53942a8d48d01c845ae55d196d864915, type: 3}',ref('close0')),('HARROW DEEP','RESCUE SIX'))
mod('Scripts/Core/SceneLoader.cs',('Stalkers','Infected miners'),('Brutes','Shift foremen'),('Crawlers','Crawling miners'),('the Warden','Sergeant Krall'))
mod('Editor/DeadWorker.cs',('Version = 7','Version = 8'))
template=(a/'Audio/Voice/army_5ed1e0d5.wav.meta').read_text().split("AudioImporter:")[1]
for p in (r/'Audio/Rescue').glob('*.wav.meta'):
 p.write_text(p.read_text().split("AudioImporter:")[0]+"AudioImporter:"+template.replace('quality: 0.6','quality: 0.8'))
p=Path('Rescue.cs');s=p.read_text().replace('GetComponentInParent<EnemyBrain>()','GetComponentInParent<EnemyBrain>(true)').replace('u*.167f','u*.14f').replace('(.164f,.019f,.17f)','(.135f,.011f,.143f)').replace('(.78f,.83f,.54f)','(.48f,.49f,.31f)').replace('col*.6f','col*.19f').replace('(.94f,.46f,.035f)','(.71f,.32f,.027f)').replace('static void Part','static Transform Part').replace('sharedMaterial=mat;','sharedMaterial=mat;return g.transform;')
s=s.replace('Part(b,Vector3.Lerp(b.position,e.position,.52f),new Vector3(.17f,.16f,.164f),yellow);','Part(b,Vector3.Lerp(b.position,e.position,.52f),new Vector3(.14f,.054f,.14f),yellow,PrimitiveType.Cylinder).up=e.position-b.position;').replace('Part(b,Vector3.Lerp(b.position,e.position,.52f),new Vector3(.07f,.168f,.172f),strip);','Part(b,Vector3.Lerp(b.position,e.position,.52f),new Vector3(.143f,.013f,.143f),strip,PrimitiveType.Cylinder).up=e.position-b.position;')
s=s.replace('if(!path.Contains("/Monsters/"))continue;', '''if(!path.Contains("/Monsters/")||path.Contains("Copzombie")||path.Contains("Warzombie"))continue;
 foreach(var sk in skins)sk.sharedMesh=null;''')
s=s.replace('foreach(var skin in Object.FindObjectsByType<SkinnedMeshRenderer>', '''foreach(var t in ts.Where(t=>t&&(t.name=="Body_Ruiz"||t.name=="Body_Guard"||t.name=="Body_L2_Guard"))){
 foreach(var r in t.GetComponentsInChildren<Renderer>(true))r.enabled=false;
 var replacement=Object.Instantiate(ArtImporter.Prefab(t.name=="Body_Ruiz"?"F_SoldierSitting":"F_OfficerSitting"));
 replacement.transform.SetParent(t,false);
 }
 foreach(var skin in Object.FindObjectsByType<SkinnedMeshRenderer>''')
s=s.replace('ReleaseBuilder.BuildCheck();','ReleaseBuilder.BuildCheck();ReleaseBuilder.Build();')
p.write_text(s)
p=Path('README.txt')
s=(d/'Installer/README.txt').read_text()
s=re.sub('Free - Biomechanical Mutant.*?\\nhttps://.*?\\n\\n','',s)
s=s.split('The specimen has')[0].rstrip()+'\n\nRESCUE SIX\nStart a new game for the complete story. Earlier saves may skip new dialogue.\nSergeant Vega and County Dispatch use AI-generated voices from the Sound catalog.\n'
p.write_text(s)

