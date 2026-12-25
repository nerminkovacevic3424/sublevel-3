"""Packs Builds/Release into Builds/Sublevel3_Setup.exe (installer) and Builds/Sublevel3_Portable.zip.
Build the game first in Unity: Horror > Build Game For Sharing. Then run: python make.py"""
import os, struct, subprocess, zipfile
here = os.path.dirname(os.path.abspath(__file__))
builds = os.path.normpath(os.path.join(here, '..', 'Builds'))
game, stub = os.path.join(builds, 'Release'), os.path.join(here, 'stub.exe')
pack, setup = os.path.join(builds, 'Sublevel3_Portable.zip'), os.path.join(builds, 'Sublevel3_Setup.exe')
csc = r'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
subprocess.run([csc, '/nologo', '/target:winexe', '/optimize+', '/out:' + stub, '/win32icon:' + os.path.join(here, 'app.ico'),
                '/r:System.IO.Compression.dll', '/r:Microsoft.CSharp.dll', '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', '/r:System.Core.dll',
                os.path.join(here, 'Setup.cs')], check=True)
with zipfile.ZipFile(pack, 'w', zipfile.ZIP_DEFLATED, compresslevel=5) as z:
    for folder, dirs, files in os.walk(game):
        dirs[:] = [d for d in dirs if 'DoNotShip' not in d and 'ButDontShip' not in d]
        for f in files:
            if f.endswith('.pdb'): continue
            p = os.path.join(folder, f)
            z.write(p, os.path.relpath(p, game).replace(os.sep, '/'))
    z.write(os.path.join(here, 'README.txt'), 'README.txt')
    z.write(os.path.join(here, 'FONT_LICENCES.txt'), 'FONT_LICENCES.txt')
size = os.path.getsize(pack)
with open(setup, 'wb') as out:
    for name in (stub, pack):
        with open(name, 'rb') as f:
            while (b := f.read(1 << 24)): out.write(b)
    out.write(struct.pack('<q', size) + b'SUBLVL3PACK')
print('zip %d MB, setup %d MB' % (size >> 20, os.path.getsize(setup) >> 20))
