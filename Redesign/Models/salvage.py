from pathlib import Path
base=Path(__file__).resolve().parent
s=(base/'AutoTest.cs').read_text()
s=s.replace('if (part=="models"){','''if(part=="salvage"){
                foreach(var enemy in FindObjectsByType<EnemyBrain>()) enemy.gameObject.SetActive(false);
                motor.GetComponentInChildren<PlayerLook>().SensitivityMultiplier=0f;
                yield return new WaitForSeconds(1f);
            }
            if (part=="models" || part=="salvage"){''')
s=s.replace('if (Part("forest"))','''if(part=="salvage"){
                Log("Done.");yield return new WaitForSeconds(.5f);Application.Quit();yield break;
            }
            if (Part("forest"))''',1)
(base/'AutoTest.cs').write_text(s)
