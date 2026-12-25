from pathlib import Path
import re,json
root=Path(r'C:\Users\User\Desktop\sublevel3 GPT')
a=root/'Unity/Assets/_Project'
p=a/'Art/RescueSix'
exports={}
for file in p.glob('*.bytes'):
 data=json.loads(file.read_bytes())
 for omit in [True,False]:
  parts=[v for v in data['parts'] if not omit or v['joint']!='Head']
  exports[file.stem,omit]=sum(len(v['v'])//5 for v in parts),sum(len(v['t']) for v in parts)
  for track in data['tracks']:
   assert len(track['angles'])==192 and max(track['angles'])>min(track['angles'])
refs=list(p.glob("Tailored_*.asset"))
assert len(refs)==31,len(refs)
for asset in refs:
 tag=asset.stem[9:]
 kind='Police' if tag in ['Warden','Howler','Infected'] else 'Army' if tag in ['Soldier','Overseer'] or tag.startswith('F_Soldier') else 'Miner'
 data=asset.read_text()
 n=int(re.search(r'm_VertexCount: (\d+)',data)[1])
 t=sum(map(int,re.findall('indexCount: (\\d+)',data)))
 assert (n,t)==exports[kind,tag=='Soldier'],(tag,n,t,exports[kind,tag=='Soldier'])
print('All',len(refs),'character meshes match their Blender exports')
for key in ['Miner','Army','Police','Medic4x4','Patrol4x4']:
 print(key,exports[key,False][0],'vertices,',exports[key,False][1]//3,'triangles')
for key in ['F_Dead','F_Soldier']:
 for pose in ['Lying','Sitting','Fallen']:
  name=key+pose
  path=a/'Art/Models/Generated'/name/(name+'_Meshes.asset')
  data=path.read_text().split('m_Name: FieldKit')[1].split('--- !u!')[0]
  assert int(re.search(r'm_VertexCount: (\d+)',data)[1])==exports['Miner' if key=='F_Dead' else 'Army',False][0]
print('Baked poses match the new clothing meshes')

