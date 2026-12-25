import zipfile,os,sys
z=zipfile.ZipFile('packs/sys.zip')
for i in z.infolist():
    p=i.filename
    if i.is_dir() or not (p.startswith(('clothes/male_','clothes/shoes','skins/young_caucasian_male','skins/middleage_caucasian_male','hair/short','eyes/','eyebrows/eyebrow001','eyebrows/eyebrow010'))): continue
    out=os.path.normpath('sys/'+p)
    if not out.startswith('sys'+os.sep): continue
    os.makedirs(os.path.dirname(out),exist_ok=True); open(out,'wb').write(z.read(i))
