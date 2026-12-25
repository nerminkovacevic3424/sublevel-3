"""Compare the Windows installer, portable archive, and Unity output without installing."""
from pathlib import Path
from hashlib import sha256
from zipfile import ZipFile
import struct
root=Path(__file__).resolve().parent.parent/'Builds'
portable=root/'Sublevel3_GPT_Portable.zip'
setup=root/'Sublevel3_GPT_Setup.exe'
def digest(f,remaining):
    h=sha256()
    while remaining:
        block=f.read(min(remaining,4194304))
        if not block: raise EOFError()
        h.update(block)
        remaining-=len(block)
    return h.hexdigest()
with setup.open('rb') as f:
    assert f.read(2)==b'MZ'
    f.seek(-19,2)
    size,mark=struct.unpack('<Q11s',f.read(19))
    assert mark==b'SUBLVL3PACK' and size==portable.stat().st_size
    f.seek(-19-size,2)
    embedded=digest(f,size)
with portable.open('rb') as f:
    assert digest(f,size)==embedded
with ZipFile(portable) as z:
    names=set(z.namelist())
    assert {'SUBLEVEL3.exe','UnityPlayer.dll','SUBLEVEL3_Data/Managed/Assembly-CSharp.dll','README.txt'}<=names
    assert len(names)==len(z.infolist())
    assert b'Sublevel 3 GPT' in z.read('SUBLEVEL3_Data/app.info')
    for e in z.infolist():
        name=e.filename
        assert not any(s in name for s in ('DoNotShip','ButDontShip','.pdb','../',':'))
        p=root/'Release'/name if name!='README.txt' else root.parent/'Installer'/name
        assert p.stat().st_size==e.file_size
        with z.open(e) as source, p.open('rb') as actual:
            assert digest(source,e.file_size)==digest(actual,e.file_size),name
    print('Matched',len(names),'files and installer payload')
with setup.open('rb') as f: outer=digest(f,setup.stat().st_size)
(root/'SHA256.txt').write_text(f'{outer}  {setup.name}\n{embedded}  {portable.name}\n')

