from pathlib import Path
import shutil
base=Path(__file__).resolve().parent
src=base.parent/'Horror/My project'
out=base/'Edition'
art=out/'Unity/Assets/_Project'
def patch(name,*pairs):
    p=next(src.rglob(name)) if name=='ProjectSettings.asset' else next((src/'Assets/_Project').rglob(name))
    s=p.read_text(encoding='utf-8-sig')
    for a,b in pairs:
        assert a in s,a
        s=s.replace(a,b)
    f=out/'Unity'/p.relative_to(src)
    f.parent.mkdir(parents=True,exist_ok=True)
    f.write_text(s,encoding='utf-8')
patch('ReleaseBuilder.cs',('../../Builds','../Builds'),('2.0.0','3.0.0'),('PlayerSettings.bundleVersion = Version;', 'PlayerSettings.productName = "Sublevel 3 GPT"; PlayerSettings.bundleVersion = Version;'),('Debug.Log($"[Release]', 'if(report.summary.result != BuildResult.Succeeded) throw new System.Exception("Build failed");\n            Debug.Log($"[Release]'))
shutil.copy(base/'ColdWorks.cs',art/'Editor')
(art/'Resources').mkdir(exist_ok=True)
shutil.copy(base/'Cage.png',art/'Resources')
patch('AtmosphereSettings.asset',('0.2, g: 0.208, b: 0.23','0.165, g: 0.229, b: 0.241'),('0.045, g: 0.05, b: 0.058','0.031, g: 0.071, b: 0.078'))
patch('ForestAtmosphere.asset',('0.27, g: 0.33, b: 0.44','0.24, g: 0.375, b: 0.385'),('0.095, g: 0.13, b: 0.185','0.072, g: 0.161, b: 0.166'))
patch('DriftAtmosphere.asset',('0.004, g: 0.004, b: 0.005','0.014, g: 0.008, b: 0.005'))
patch('HorrorVolumeProfile.asset',('0.93, y: 0.99, z: 1.06','0.86, y: 1.04, z: 1.08'),('1.05, y: 1, z: 0.94','1.12, y: 1.02, z: 0.88'),('m_Value: -12\n','m_Value: -18\n'))
patch('HeadBob.cs',('Mathf.Sin(phase * 2f) * amplitude','(0.72f * Mathf.Sin(phase * 2f) - 0.16f * Mathf.Sin(phase * 4f)) * amplitude'),('targetRoll = Mathf.Cos(phase) * roll;', '''targetOffset.z = -0.28f * amplitude * Mathf.Cos(phase * 2f);
                targetRoll = Mathf.Cos(phase - .32f) * roll * .66f;'''))
patch('WeaponSway.cs',('Vector3 bobEuler =','''float stride = bobPhase * .5f;
            bob.z = -.014f * Mathf.Sin(bobPhase - .4f) * bobWeight * mult;
            bob.x += .005f * Mathf.Sin(stride * 3f) * bobWeight * mult;
            Vector3 bobEuler ='''),('0f, Mathf.Sin(bobPhase * 0.5f) * 1.5f','Mathf.Sin(stride-.4f)*1.3f, Mathf.Sin(stride+.36f)*2.2f'),('sprintEuler * sprintEase','(sprintEuler + new Vector3(3f, -7f, 9f)) * sprintEase'),('Mathf.Sin(t * 1.4f), 0f','Mathf.Sin(t * 1.4f) - .26f*Mathf.Cos(t*2.8f), .52f*Mathf.Cos(t*1.4f)'))
patch('Weapon.cs',('float equipEase = equipBlend * equipBlend;', '''float equipEase = equipBlend * equipBlend;
            float draw = Mathf.Sin(equipBlend * Mathf.PI);
            float seat = Mathf.Sin(phaseSafe(reloadClock, data.reloadTime) * Mathf.PI);
            static float phaseSafe(float time, float total) => Mathf.Clamp01(time / Mathf.Max(.2f,total));'''),('Vector3 offset = kickPosition * kick','''Vector3 offset = kickPosition * kick
                             + new Vector3(-.045f,.016f,-.04f)*draw
                             + new Vector3(-.018f,.008f,-.027f)*r*seat'''),('+ reloadTurn * r','''+ reloadTurn * r
                            + new Vector3(-7f, 8f, -14f)*draw
                            + new Vector3(5f, -4f, -8f)*seat*r'''))
patch('Door.cs',('float eased = Mathf.SmoothStep(0f, 1f, progress);','''float eased = motion == DoorMotion.Hinged
                ? 1f - Mathf.Pow(1f-progress, 2.6f) + .026f*Mathf.Sin(3f*Mathf.PI*progress)*Mathf.Sin(Mathf.PI*progress)
                : progress*progress*progress*(progress*(6f*progress-15f)+10f);'''))
patch('EnemyAnimatorBody.cs',('private void LateUpdate()\n        {','''private Transform skull, thorax;
        private float attention;
        private void LateUpdate()
        {
            // Humanoid pose is evaluated anew by Mecanim before this additive layer.
            if (animator != null && animator.isActiveAndEnabled && animator.isHuman &&
                animator.cullingMode == AnimatorCullingMode.AlwaysAnimate && Time.deltaTime > 0)
            {
                if (!skull) skull = animator.GetBoneTransform(HumanBodyBones.Head);
                if (!thorax) thorax = animator.GetBoneTransform(HumanBodyBones.Chest);
                float t = Time.time + GetEntityId().GetHashCode()%79;
                float breath = Mathf.Sin(t*3.5f) + .33f*Mathf.Sin(t*7f);
                float snap = Mathf.Tanh(4f*Mathf.Sin(t*1.33f + Mathf.Cos(.8f*t)));
                attention = Mathf.MoveTowards(attention,alert ? 1f:0f,Time.deltaTime*4);
                float strength = (baseTimer>0 || upperTimer>0) ? .18f:1f;
                if (skull) skull.localRotation *= Quaternion.Euler(
                    new Vector3(4f*breath - 7f*attention, snap*(13f-10f*attention), snap*8f+3f*Mathf.Cos(t*2))*strength);
                if (thorax && !crawling && !alwaysCrawls) thorax.localRotation *= Quaternion.Euler(
                    new Vector3(2f*breath+5f*attention,3f*Mathf.Sin(t*2.2f),-snap*3f)*strength);
            }'''.replace('Mathf.Tanh','(float)System.Math.Tanh')),('upperLayer = animator.GetLayerIndex','animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;\n            upperLayer = animator.GetLayerIndex'))
patch('MeterBarUI.cs',('if (hideWhenFull) group.alpha', '''if (fill != null)
            {
                for (int i=1;i<10;i++)
                {
                    var tick = new GameObject("Division",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                    tick.transform.SetParent(fill.transform,false);
                    tick.raycastTarget=false;
                    tick.color=new Color(.012f,.038f,.04f,.8f);
                    tick.rectTransform.anchorMin=new Vector2(i*.1f,0);
                    tick.rectTransform.anchorMax=new Vector2(i*.1f,1);
                    tick.rectTransform.sizeDelta=new Vector2(2,0);
                    tick.rectTransform.anchoredPosition=Vector2.zero;
                }
            }
            if (hideWhenFull) group.alpha'''),('fill.color = colorByValue.Evaluate(value);','fill.color = Color.Lerp(colorByValue.Evaluate(value),new Color(.54f,.91f,.83f),.52f*value);'))
patch('MenuButtonFX.cs',('selectable = GetComponent<Selectable>();','''selectable = GetComponent<Selectable>();
            normalText=new Color(.72f,.83f,.81f);
            activeText=new Color(1,.73f,.34f);
            slide=22; accentWidth=7;
            if(accent && accent.TryGetComponent<Image>(out var stripe)) stripe.color=activeText;
            if(selectable && selectable.targetGraphic) {
                var colors=selectable.colors;
                colors.normalColor=new Color(.09f,.17f,.18f,.6f);
                colors.highlightedColor=colors.selectedColor=new Color(.19f,.32f,.32f,.82f);
                colors.pressedColor=new Color(.43f,.29f,.11f);
                selectable.colors=colors;
            }'''))
patch('MainMenuUI.cs',('continueButton.onClick.AddListener(Continue);','''var root = continueButton.GetComponentInParent<Canvas>().rootCanvas.transform;
            var art = new GameObject("Lower cage",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            art.texture=Resources.Load<Texture2D>("Cage");
            art.raycastTarget=false;
            art.transform.SetParent(root,false); art.transform.SetAsFirstSibling();
            art.rectTransform.anchorMin=Vector2.zero; art.rectTransform.anchorMax=Vector2.one;
            art.rectTransform.offsetMin=art.rectTransform.offsetMax=Vector2.zero;
            var fit=art.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio=16f/9;
            art.rectTransform.pivot=new Vector2(.75f,.5f);
            var gold=new Color(1,.64f,.23f);
            foreach(var label in root.GetComponentsInChildren<Text>(true))
            {
                if(label.name=="TitleGlow") label.gameObject.SetActive(false);
                if(label.name=="Title" && label.text=="SUBLEVEL 3"){
                    label.supportRichText=true; label.text="SUBLEVEL <color=#FFAC43>3</color>";
                    label.color=new Color(.88f,.94f,.91f);
                }
                if(label.name=="Subtitle"){
                    label.fontStyle=FontStyle.Normal; label.fontSize=23; label.color=gold;
                    label.text="M I N E   R E S C U E     / /     1 9 8 7";
                }
                if(label.name=="Version"){
                    label.color=new Color(.72f,.84f,.81f); label.fontSize=18;
                    label.text="SUBLEVEL 3    /    GPT EDITION     +     V3.0";
                }
            }
            foreach(var im in root.GetComponentsInChildren<Image>(true)){
                if(im.name=="TitleRule") im.color=gold;
                if(im.name=="SideShade") im.color=new Color(.01f,.046f,.05f,.55f);
                if(im.name=="Vignette") im.color=new Color(1,1,1,.38f);
            }
            continueButton.onClick.AddListener(Continue);'''))
inst=out/'Installer'
inst.mkdir(exist_ok=True)
for n in ['make.py','app.ico','README.txt','Setup.cs']: shutil.copy(base.parent/'Installer'/n,inst)
for f in ['Setup.cs','README.txt','make.py']:
    p=inst/f
    s=p.read_text().replace('SUBLEVEL 3','SUBLEVEL 3 GPT').replace('Sublevel 3','Sublevel 3 GPT').replace('Sublevel3Game','Sublevel3GPTGame').replace('Sublevel3_','Sublevel3_GPT_').replace('1.0.0','3.0.0').replace('216, 34, 24','255, 172, 67').replace('150, 24, 18','25, 93, 89').replace('18, 14, 15','9, 23, 25').replace('44, 36, 36','26, 51, 52')
    p.write_text(s,encoding='utf-8')


patch('SceneLoader.cs',('0.012f, 0.011f, 0.012f','0.009f, 0.027f, 0.03f'),('0.35f, 0.03f, 0.02f','0.07f, 0.32f, 0.32f'),('0.72f, 0.1f, 0.07f','0.81f, 0.93f, 0.9f'),('0.8f, 0.14f, 0.09f','1f, .63f, .22f'),('status.text = "LOADING"','status.text = "LOWERING CAGE"'))
shutil.copy(base/'CageDust.cs',art/'Scripts/UI')
p=art/'Scripts/UI/MainMenuUI.cs'
p.write_text(p.read_text().replace('var gold=', '''var dust=new GameObject("Ash",typeof(RectTransform),typeof(CageDust)).GetComponent<CageDust>();
            dust.transform.SetParent(root,false); dust.transform.SetSiblingIndex(1);
            dust.rectTransform.anchorMin=Vector2.zero; dust.rectTransform.anchorMax=Vector2.one;
            dust.rectTransform.offsetMin=dust.rectTransform.offsetMax=Vector2.zero;
            dust.raycastTarget=false;
            var gold='''))
patch('Flashlight.cs',('spotLight.color = settings.color;', 'spotLight.color = new Color(1f,.91f,.75f);'),('UpdateFlicker();','''UpdateFlicker();
            float lampPower=Mathf.SmoothStep(0f,1f,Normalized*2);
            spotLight.color = Color.Lerp(new Color(1f,.58f,.28f),new Color(.96f,.98f,.91f),lampPower);
            spotLight.innerSpotAngle=settings.innerSpotAngle*(.69f+.28f*lampPower+.03f*Mathf.Sin(Time.time*1.6f));
            spotLight.spotAngle=settings.outerSpotAngle*(.82f+.18f*lampPower);'''))
patch('LightFlicker.cs',('baseIntensity = lamp.intensity;', '''baseIntensity = lamp.intensity;
            var c=lamp.color;
            if(Mathf.Min(c.r,c.g,c.b)>.45f) lamp.color=Color.Lerp(c,new Color(.59f,.93f,.87f),.57f);
            else if(c.r>c.g*1.15f && c.g>.18f) lamp.color=Color.Lerp(c,new Color(1f,.49f,.15f),.4f);'''),('level *= Random.value > 0.5f ? 0.05f : 0.7f;', '''{
                float remaining=(stutterEnd-t)/Mathf.Max(stutterLength,.001f);
                level*=.09f+.91f*Mathf.Pow(1f-remaining,3f);
                level+=.42f*Mathf.Exp(-Mathf.Pow((remaining-.68f)*14f,2));
            }'''))
patch('MeleeMotion.cs',('hit * 0.6f','hit * (style==MeleeStyle.OneHand ? .46f:.64f)'),('s.strike, t * t','s.strike, t*t*(1.75f-.75f*t)'),('Place(key, grip, out position, out rotation);','''Place(key, grip, out position, out rotation);
            // Wrist leads the strike and then rolls away before recovering.
            float arc = Mathf.Sin(Mathf.PI*Mathf.Clamp01(time/Mathf.Max(.01f,hit)));
            float recovery = Mathf.Sin(Mathf.PI*Mathf.InverseLerp(hit,total,time));
            float side = swing%2==0 ? 1f:-1f;
            position += new Vector3(side*.034f*arc,.026f*arc-.035f*recovery,-.032f*arc);
            rotation *= Quaternion.Euler(-5f*arc,side*4f*recovery,side*(10f*arc-7f*recovery));'''))
patch('AmbienceMixer.cs',('baseVolume = source.volume;', '''baseVolume = source.volume;
            var filter=gameObject.GetComponent<AudioLowPassFilter>();
            if(!filter) filter=gameObject.AddComponent<AudioLowPassFilter>();
            chamber=filter;
            chamber.lowpassResonanceQ=1.05f;'''),('private float baseVolume;', 'private AudioLowPassFilter chamber;\n        private float baseVolume;'),('float volume = baseVolume', '''// Slow mechanical resonance opens and recedes independently of the voice bus.
            float cycle = Mathf.Sin(Time.time*.29f+.7f*Mathf.Sin(Time.time*.43f));
            chamber.cutoffFrequency=Mathf.Lerp(920f,5900f,.5f+.5f*cycle);
            source.pitch=.93f+.015f*Mathf.Sin(Time.time*.39f);
            float volume = baseVolume'''))
shutil.copy(base/'Shaft.png',art/'Resources')
shutil.copy(base/'verify.py',inst)
for n in ['Bulkhead.cs','HardwareLifetime.cs']: shutil.copy(base/n,art/'Scripts/Interaction')
p=art/'Scripts/Interaction/Door.cs'
p.write_text(p.read_text().replace('closedRotation = panel.localRotation;', '''if (motion==DoorMotion.Hinged) Bulkhead.Fit(panel);
            closedRotation = panel.localRotation;'''))
p=art/'Scripts/Core/SceneLoader.cs'
p.write_text(p.read_text().replace('Image vignette = NewImage', '''var shaft=new GameObject("Shaft",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            shaft.transform.SetParent(go.transform,false);
            shaft.texture=Resources.Load<Texture2D>("Shaft");
            shaft.raycastTarget=false;
            shaft.color=new Color(.84f,.88f,.85f,1);
            Stretch(shaft.rectTransform,Vector2.zero,Vector2.one);
            var fit=shaft.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio=16f/9;
            Image vignette = NewImage''').replace('0.07f, 0.32f, 0.32f, 0.12f','0.004f, 0.012f, 0.014f, 0.55f').replace('0.62f, 0.6f, 0.56f','0.83f, 0.89f, 0.86f'))
patch('InventoryUI.cs',('SetVisible(false);\n            if (rowTemplate', '''rowColor=new Color(.28f,.57f,.55f,.15f);
            selectedColor=new Color(1f,.58f,.18f,.36f);
            noteSwatch=new Color(.71f,.9f,.84f);
            if(detailTitle) detailTitle.color=new Color(1f,.71f,.34f);
            if(detailBody) detailBody.color=new Color(.79f,.89f,.86f);
            SetVisible(false);
            if (rowTemplate'''))
patch('MapUI.cs',('private void Awake() => Show(false);','''private void Awake()
        {
            floor=new Color32(24,55,61,255);
            here=new Color32(42,97,94,255);
            furniture=new Color32(10,31,35,255);
            wall=new Color32(163,215,205,255);
            unknownWall=new Color32(110,172,163,67);
            doorColor=new Color(1,.69f,.22f);
            if(title) title.color=new Color(1,.71f,.34f);
            if(playerMark) playerMark.color=Color.white;
            Show(false);
        }'''),('room == current ? here : floor;', '''room == current ? here : floor;
                        if (known[room] && (x%24==0 || y%24==0))
                            pixels[i]=Color32.Lerp(pixels[i],wall,.12f);'''))
p=inst/'README.txt'
s=p.read_text()
p.write_text(s[:s.index('If Windows')]+'This edition is unsigned. Only run a copy from a source you trust.\nPortable players should extract the whole ZIP before launching.\nSettings and saves are kept in the Windows user profile under\nAppData/LocalLow/DefaultCompany/Sublevel 3 GPT.\n\n'+s[s.index('If it runs slowly'):])
shutil.copy(base/'FinishEdition.cs',art/'Editor')
maps=art/'Textures/ColdWorks'
maps.mkdir(parents=True,exist_ok=True)
for n in ['Tread','Spall','Sheet']: shutil.copy(base/(n+'.png'),maps)
p=art/'Editor/ReleaseBuilder.cs'
p.write_text(p.read_text().replace('D:/HorrorShooter/Builds/Release','../Builds/Release').replace('company and product name stay: saves are kept under them','separate saves for this edition'))
p=inst/'Setup.cs'
p.write_text(p.read_text().replace('if (quiet)\n        {','''if (Array.IndexOf(args, "/verify") >= 0)
        {
            if (!setup) return 2;
            try
            {
                bool hasGame = false;
                using (ZipArchive zip = Open())
                foreach (ZipArchiveEntry item in zip.Entries)
                {
                    if (item.FullName == Exe) hasGame = true;
                    using (Stream stream = item.Open()) stream.CopyTo(Stream.Null);
                }
                return hasGame ? 0 : 3;
            }
            catch { return 4; }
        }
        if (quiet)
        {'''))
p=inst/'make.py'
s=p.read_text().replace('subprocess.run([csc', '''if not os.path.isfile(os.path.join(game, 'SUBLEVEL3.exe')):
    raise FileNotFoundError("Build the Windows release first")
subprocess.run([csc''')
p.write_text(s+'''\nsubprocess.run([setup, '/verify'],check=True)
import sys
subprocess.run([sys.executable,os.path.join(here,'verify.py')],check=True)
''')
patch('AutoTest.cs',('part == "all" || part == name;', '''part == "all" || part == name ||
            (part == "edition" && (name == "weapons" || name == "map" || name == "tour"));'''),('if (Part("intro"))\n                {','if (Part("intro") || part == "edition")\n                {'))
# These obsolete sensor scripts were superseded by EnemyBrain.GuardDoor.
scene=Path('Assets/_Project/Scenes/Phase1_Test.unity')
data=(src/scene).read_bytes()
for component in [b'1794518056',b'2077155682']:
    start=data.index(b'--- !u!114 &'+component)
    end=data.index(b'--- !u!',start+4)
    assert b'HorrorGame.Interaction.DoorEnemySensor' in data[start:end]
    ref=b'  - component: {fileID: '+component+b'}'
    assert data.count(ref)==1
    data=data[:start]+data[end:]
    row=data.index(ref)
    data=data[:row]+data[data.index(b'\n',row)+1:]
assert b'DoorEnemySensor' not in data
target=out/'Unity'/scene
target.parent.mkdir(exist_ok=True)
target.write_bytes(data)
p=art/'Scripts/UI/MainMenuUI.cs'
s=p.read_text().replace('label.supportRichText=true;', '''label.rectTransform.anchoredPosition+=new Vector2(0,13);
                    label.supportRichText=true;''').replace('if(label.name=="Version"){','''if(difficulty && label.transform.IsChildOf(difficulty.transform) && label.text.Length>16){
                    label.color=new Color(.91f,.96f,.93f);
                    var shade=label.GetComponent<Shadow>();
                    if(!shade) shade=label.gameObject.AddComponent<Shadow>();
                    shade.effectColor=new Color(0,0,0,.95f);
                    shade.effectDistance=new Vector2(1,-2);
                }
                if(label.name=="Version"){''')
p.write_text(s)
p=art/'Scripts/Core/SceneLoader.cs'
s=p.read_text().replace('Stretch(vignette.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.35f));','''Stretch(vignette.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.35f));
            var fade=new Texture2D(1,128,TextureFormat.RGBA32,false);
            fade.wrapMode=TextureWrapMode.Clamp;
            for(int i=0;i<128;i++) fade.SetPixel(0,i,new Color(1,1,1,1-Mathf.SmoothStep(0,1,i/127f)));
            fade.Apply(false,true);
            vignette.sprite=Sprite.Create(fade,new Rect(0,0,1,128),Vector2.zero,100,0,SpriteMeshType.FullRect);''')
p.write_text(s)
