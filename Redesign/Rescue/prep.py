from notes import *
f='Editor/Phase9MonsterBuilder.cs'
s=read(f).replace('private static GameObject BuildMonster(','''public static void RescueModels()
        {
            var upper=UpperBodyMask();
            foreach(var def in All){
                if(def==Soldier||def==Infected)continue;
                bool police=def==Howler||def==Warden;
                var src=police?Infected:Soldier;
                def.folder=src.folder; def.model=src.model;
                def.height=def==Overseer?2.02f:def==Crawler?1.76f:def==Warden?1.96f:1.85f;
                def.eyeSize=.001f; def.eyes=Color.black;
                def.tint=police?new Color(.67f,.72f,.8f):def==Overseer?new Color(.58f,.65f,.45f):new Color(.9f,.65f,.4f);
                if(def==Brute||def==Overseer){def.gaits=Soldier.gaits;def.attacks=Soldier.attacks;def.screams=Soldier.screams;}
                var data=Data(def.type);
                var sound=Data(src.type);
                data.idleClips=sound.idleClips;data.huntClips=sound.huntClips;data.attackClips=sound.attackClips;
                data.hurtClips=sound.hurtClips;data.deathClips=sound.deathClips;data.alertClips=sound.alertClips;
                if(data.agentHeight>2f)data.agentHeight=def.height;
                EditorUtility.SetDirty(data);
                BuildMonster(def,data,upper,LayerMask.NameToLayer("Enemy"));
            }
        }
        private static GameObject BuildMonster(''').replace('SetLayer(root, enemyLayer);','if(def==Stalker||def==Brute||def==Crawler) Rescue.Miner(model); else if(def==Overseer) Rescue.Armband(model); SetLayer(root, enemyLayer);')
save(f,s)
f='Editor/DeadWorker.cs'
s=read(f).replace('Version = 6','Version = 7').replace('Object.Instantiate(ArtImporter.Prefab("Body"))','Phase9MonsterBuilder.MakeSoldier()').replace('.Where(s => s.name == "Shadow")','').replace('            pose(bones);','''            if(name.StartsWith("F_Dead"))Rescue.Miner(body);
            pose(bones);''').replace('            Object.DestroyImmediate(body);','''            foreach(var t in body.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("PPE_")).ToArray()){
                t.SetParent(root.transform,true);
                t.position-=new Vector3(hips.x,low,hips.z);
            }
            Object.DestroyImmediate(body);''')
save(f,s)
f='Scripts/Core/AutoTest.cs';save(f,read(f).replace('t.name=="Skull"','t.name.EndsWith("Head")').replace('Seven animated specimens','Seven uniformed workers').replace('Specimen neck','Worker neck'))

