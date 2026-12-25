from pathlib import Path
import re,json,wave,hashlib,shutil
D=Path(r'C:\Users\User\Desktop\sublevel3 GPT')
A=D/'Unity/Assets/_Project'
def read(f):return (A/f).read_text(encoding='utf-8-sig')
def save(f,s):
 p=Path('Patch')/f;p.parent.mkdir(exist_ok=True,parents=True);p.write_text(s,encoding='utf8')
q=json.dumps
clips={}
for k in ('field','deep','film','radio'):
 for i,row in enumerate(json.load(open(k+'.json'))['lines']):
  n=k+str(i);f=Path('Audio/Rescue/'+n+'.wav')
  with wave.open(str(f)) as w:t=w.getnframes()/w.getframerate()
  guid=hashlib.md5(('Rescue6_'+n).encode()).hexdigest()
  save(str(f)+'.meta','fileFormatVersion: 2\nguid: '+guid+'\n')
  shutil.copy(f,Path('Patch')/f)
  clips[n]=q(row['text']),round(t+.28,3),'{fileID: 8300000, guid: '+guid+', type: 3}'
def story(n,who='Vega'):
 t,d,c=clips[n]
 return f'  - speaker: {who}\n    text: {t}\n    seconds: {d}\n    clip: {c}\n'
f='Settings/Story.asset';parts=read(f).split('  - id: ')
s=parts[0]
for i,b in enumerate(parts[1:]):
 n='field'+str(i) if i<29 else 'deep'+str(i-29)
 print(b.splitlines()[0],n)
 s+='  - id: '+b.split('    lines:')[0]+'    lines:\n'+''.join('  '+l for l in story(n).splitlines(True))
save(f,s)
f='Scenes/Phase1_Test.unity';s=read(f)
ids=iter([8,9,10,11,18,19,20,21,*range(8),16,17,12,13,14,15])
def shot(m):
 if not m[2].strip():return m[0]
 i=next(ids);t,d,c=clips['film'+str(i)]
 return f'    seconds: {d+1.05:.3f}\n    caption: {t}\n    clip: {{fileID: 0}}\n    voice: {c}'
s=re.sub(r'^    seconds: ([^\n]+)\n    caption: (.*?)\n    clip: [^\n]*\n    voice: [^\n]*',shot,s,flags=re.M|re.S)
assert next(ids,None)==None
for i,group in enumerate(([0,1,2],[3,4],[5,6,7])):
 lines=''.join(story('radio'+str(j),'Dispatch') for j in group)
 s,c=re.subn(r'(?:  - speaker: Dr\. Hale\n    text: [^\n]+\n    seconds: [^\n]+\n    clip: [^\n]+\n)+',lambda m:lines,s,count=1);assert c
 f2='Settings/Notes/Tape_Hale'+str(i+1)+'.asset'
 save(f2,read(f2).split('  title:')[0]+f'  title: Dispatch log 0{i+1}\n  body: '+q(' '.join(json.loads(clips['radio'+str(j)][0]) for j in group))+'\n')
s=s.replace('m_Text: DR. HALE','m_Text: TRIAGE').replace('m_Text: TOM\n','m_Text: LEON\n').replace('value: Body_Tom','value: Body_Ruiz').replace('m_Text: SUBLEVEL 6  -  CONTAINMENT CORE','m_Text: SUBLEVEL 6  -  RELAY CORE').replace('Override disengaged. Somewhere, a heavy bolt slides back.','Relay interlock released. A bolt slides back.')
save(f,s)
f='Prefabs/Player.prefab';j=iter((19,22,25))
def bark(m):
 a=next(j);ls=[clips['deep'+str(i)] for i in range(a,a+3)]
 return '    texts:\n'+''.join('    - '+x[0]+'\n' for x in ls)+'    clips:\n'+''.join('    - '+x[2]+'\n' for x in ls)
s,c=re.subn(r'    texts:\n(?:    - .*\n)+    clips:\n(?:    - .*\n)+',bark,read(f));assert c==3;save(f,s)
for f in ('Scripts/Player/PlayerVoice.cs','Scripts/Core/SceneLoader.cs'):
 save(f,read(f).replace('"Dan"','"Vega"').replace('Every monster','Every infected person').replace('slow monsters','slow the infected'))
for p in (A/'Settings/Objectives').glob('*.asset'):
 s=read(p).replace('Open the gate and take the cage down to Tom','Open the gate and descend to locate the trapped crew').replace('Disable the three containment overrides','Cut the repeating distress signal at all three overrides').replace('Take the lift down to the core','Reach the relay core beneath the mine').replace('Escape to the surface','Surface and warn dispatch to stop the convoy')
 if s!=read(p):save(p.relative_to(A),s)


