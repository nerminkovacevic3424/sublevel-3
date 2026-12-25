import gzip,json,subprocess,concurrent.futures,struct,pathlib
d=json.load(gzip.open('objects.gz'))
def get(k):
    uid,desc=assets[k]
    f=pathlib.Path(k+'.glb')
    if not f.exists():subprocess.run(['curl.exe','-sSfL','--retry','2','--max-time','120','https://huggingface.co/datasets/allenai/objaverse/resolve/main/'+d[uid],'-o',str(f)],check=True)
    with f.open('rb') as stream:
        assert stream.read(4)==b'glTF'
        stream.seek(12)
        l=struct.unpack('<I',stream.read(4))[0]
        stream.read(4)
        data=json.loads(stream.read(l))
        print(k,f.stat().st_size//1024,len(data['meshes']),len(data.get('skins',[])),len(data.get('materials',[])),data.get('extensionsRequired'),flush=True)
        f.with_suffix('.json').write_text(json.dumps(data),encoding='utf8')
assets=json.load(open('assets.json',encoding='utf8'))
with concurrent.futures.ThreadPoolExecutor(max_workers=4) as ex:list(ex.map(get,assets))

