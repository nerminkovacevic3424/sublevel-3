import json,pathlib
for name in ['Police','Miner','Army']:
 p=pathlib.Path(name+'.bytes');data=json.loads(p.read_bytes())
 for part in data['parts']:
  verts=[];tri=[];seen={}
  for i in part['t']:
   v=tuple(part['v'][5*i:5*i+5])
   if v not in seen:
    seen[v]=len(verts)//5;verts+=v
   tri.append(seen[v])
  part['v']=verts;part['t']=tri
 print(name,sum(len(a['v'])//5 for a in data['parts']))
 p.write_text(json.dumps(data,separators=(',',':')))

