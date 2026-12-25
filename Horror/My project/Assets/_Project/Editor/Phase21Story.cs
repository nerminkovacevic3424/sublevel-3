using System.Collections.Generic;
using System.Linq;
using HorrorGame.Items;
using HorrorGame.Story;
using HorrorGame.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using K = HorrorGame.EditorTools.Phase11LevelBuilder;
using P6 = HorrorGame.EditorTools.Phase6GameLoopBuilder;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// The story (phase 21, new script in phase 28): the radio calls, the thoughts and most of the documents. All spoken
    /// text is in Settings/Story.asset once built, but this file writes it: change it here, then record it (see VoiceLines).
    ///
    /// In short: in 1987 a boy of four, Danny Varga, was lost in the first drift for an hour with his hand on the thing in
    /// the wall, and told it his name. Two nights ago he walked back to it in his sleep. His brother Tom put him in the
    /// cage, gave him his own radio, and went down to close the three overrides; the last one closes from inside. What
    /// calls Dan down now is the Core, in Tom's words. The whole script: Docs/Phase28_Story.md.
    ///
    /// Tom's lines are fragments ("Danny.|Come down.|Please."): every fragment is one recording that is used everywhere, so
    /// he says "down" in exactly the same way each time, and the room behind the voice changes in the middle of a sentence.
    /// </summary>
    internal static class Phase21Story
    {
        private const string ScriptPath = "Assets/_Project/Settings/Story.asset";
        private static Transform root;

        // ============================================================================ what is said

        internal static StoryLine Say(string who, string voice, string text, float mood)
        {
            AudioClip clip = VoiceLines.Clip(voice, text, mood);
            return new StoryLine { speaker = who, text = text, clip = clip, seconds = clip != null ? clip.length + 0.35f : 0f };
        }

        /// <summary>Dan, aloud. mood: 0.6 shaken, 0.8 afraid, 1.1 panic.</summary>
        internal static StoryLine Dan(string text, float mood = 0.8f) { moods[text] = mood; return Say("Dan", "dan", text, mood); }
        internal static StoryLine Think(string text) => Say("", "dan", text, 0.6f);
        /// <summary>What the player takes for Tom: fragments, divided by "|".</summary>
        internal static StoryLine Tom(string fragments)
        {
            StoryLine line = Say("Tom", "tom", fragments, 0.5f);
            line.text = fragments.Replace("|", " ");
            return line;
        }

        /// <summary>The same voice once the mask is off.</summary>
        internal static StoryLine Core(string text) => Say("Tom?", "core", text, 0.5f);

        /// <summary>What Dan says only if the player answers the radio, and what comes back. His own lines are kept for later: it learns them.</summary>
        private static StoryBeat Answer(this StoryBeat beat, params StoryLine[] lines)
        {
            for (int i = 0; i < lines.Length; i++)
                if (lines[i].speaker == "Dan") lines[i].echo = VoiceLines.Clip("echo", lines[i].text, Mood(lines[i].text));
            beat.answer = lines;
            return beat;
        }

        private static StoryBeat After(this StoryBeat beat, params StoryLine[] lines) { beat.after = lines; return beat; }

        private static readonly Dictionary<string, float> moods = new Dictionary<string, float>();
        private static float Mood(string text) => moods[text];

        /// <summary>It says something back that Dan said on the radio earlier in this game.</summary>
        private static StoryBeat Echo(this StoryBeat beat) { beat.echo = true; return beat; }

        internal static StoryLine Army(string text) => Say("Loudspeaker", "army", text, 0.5f);

        /// <summary>For the list of lines to record.</summary>
        internal static void AllLines() => Beats();

        internal static StoryBeat On(StoryCue cue, string key, float delay, params StoryLine[] lines) => Room(cue, key, -1, delay, lines);
        internal static StoryBeat In(int level, string room, float delay, params StoryLine[] lines) => Room(StoryCue.Room, room, level, delay, lines);
        private static StoryBeat Room(StoryCue cue, string key, int level, float delay, StoryLine[] lines) =>
            new StoryBeat { id = cue == StoryCue.Room ? $"r{level}_{key.Replace(' ', '_')}" : key == "" ? "begin" : key, cue = cue, key = key, level = level, delay = delay, lines = lines };

        private static StoryBeat[] Beats() => new[]
        {
            // ---- Outside. The first call is heard in the waking scene (Phase28Scenes.Waking), so the player can answer it at once.
            On(StoryCue.Begin, "", 0.6f)
                .Answer(Dan("Tom? Tom! Oh my God, you're alive! Where are you?", 1f), Tom("Danny.|Down.|Please."), Dan("I'm coming. You always came for me. I'm coming to get you.", 0.9f))
                .After(Dan("The mine. There was a light. A blue light, under the ground."),
                    Dan("I should be dead. I don't... I don't have a scratch."),
                    Think("There are lamps between the trees. Somebody must have put them there.")),
            In(4, "Forest path", 5f, Dan("Something's moving. That's not a deer. That is not a deer.", 0.95f)),
            On(StoryCue.Objective, "Obj_0b_Gun", 1.5f,
                Dan("Police. Thank God, the police. Hello?", 0.9f),
                Dan("No. No, no, no. They're dead. They're all dead.", 1.1f),
                Think("One of them still has his gun. I've never fired a gun in my life.")),
            On(StoryCue.Objective, "Obj_0c_Key", 4f, Tom("Danny.|The key.|In the hut.|By the gate."))
                .Answer(Dan("Tom, there are dead people up here. What happened to them?", 0.95f), Tom("Please, Danny."))
                .After(Think("The guard's hut. By the gate. All right.")),
            On(StoryCue.Scene, "Scene_Roadblock", 0.8f,
                Dan("He answered in the soldier's voice. That was the soldier's own voice!", 1.05f),
                Army("Attention. This is a military cordon. Nobody leaves the forest. Turn back, or you will be shot."),
                Think("They're not here to help anybody. They're here to keep us in.")),
            On(StoryCue.Objective, "Obj_0d_Mine", 2f, Tom("Good.|Take the cage.|Down."))
                .Answer(Dan("How badly are you hurt? Tom, can you walk?", 0.85f), Tom("Please, Danny.")),
            In(4, "Mine yard", 2f, Dan("Eleven years I've walked through this gate. I never once saw it this dark.")),
            In(4, "Mine entrance", 2f, Dan("Okay. Okay. Just the cage, Dan. You've done it a thousand times.", 0.9f)),
            // ---- Sublevel 3
            On(StoryCue.Objective, "Obj_1_Keycard", 9.5f, // in the cage, when it gets stuck
                Dan("Something got on. I felt the cage drop.", 0.95f),
                Dan("No. No, why did it stop? Why did it stop? Tom!", 1.1f),
                Tom("Danny.|Listen.|The keycard.|The storeroom.|On your left."))
                .Answer(Dan("The power's gone. It won't go back up. I can't get back up, Tom!", 1.1f), Tom("The only way out is|down.")),
            In(0, "Crew quarters", 2f, Dan("Ilya. Ruth. Vera. And Tom. He never could make a bed.", 0.6f)),
            On(StoryCue.Objective, "Obj_2_Office", 2f, Tom("Good.|The office.|By the cage.")),
            On(StoryCue.Scene, "Scene_Listener", 0.6f, Dan("It's gone. It just... put its head down, and went.", 0.8f), Think("It wasn't looking for me. It was waiting for somebody to answer."),
                new StoryLine { speaker = "", text = "[V]  Hold to hum. Those who only listen stand still for a while.", seconds = 7f }),
            On(StoryCue.Objective, "Obj_2b_Generator", 2.5f, Tom("The generator.|On your left."))
                .Answer(Dan("How do you know the power is out up here?", 0.6f), Tom("Please, Danny.")),
            On(StoryCue.Objective, "Obj_3_Power", 2.5f, Tom("I can hear you.|The office.|Keep going.")),
            On(StoryCue.Objective, "Obj_4_Escape", 3f, Tom("Good.|Take the lift.|Down."))
                .Answer(Dan("Tom. What did we use to call the old dog?", 0.6f), Tom("Danny.|Take the lift."))
                .After(Think("He didn't laugh. Tom always laughs about the dog.")),
            // ---- Sublevel 4
            In(1, "Main hall", 2.5f, Tom("The shutter.|Three fuses.|Keep going."))
                .Answer(Dan("It's freezing. You told Mom you were fixing pumps. What is this place?"), Tom("Please, Danny.")),
            In(1, "Morgue", 2f, Dan("The drawers have names on them. Not numbers. Vera. Ilya. Ruth."), Dan("That's your whole shift, Tom.")),
            On(StoryCue.Note, "Note_L2_Names", 1f, Dan("They knew. They knew what these things were, and they wrote it down like a shopping list.")),
            On(StoryCue.Objective, "Obj_6_Breakers", 2.5f, Tom("Good.|The breakers.|All of them.")),
            On(StoryCue.Objective, "Obj_6b_FirstPlate", 2.5f, Tom("Put your hand on it.|Please."))
                .Answer(Dan("What is it? Tom, what does it open?", 0.75f), Tom("Down.|Please, Danny.")),
            On(StoryCue.Objective, "Obj_7_LowerLift", 1.5f, Dan("That was my voice. That was me, behind me. Before I said it.", 1f), Tom("Good.|Take the lift.|Down.")),
            // ---- Sublevel 5
            In(2, "Pump hall", 2.5f, Tom("Don't touch the water."), Think("He answers before I finish asking. As if he already knows how I end a sentence.")),
            On(StoryCue.Note, "Note_L3_Okafor", 1f, Dan("If somebody answers you in my voice, it isn't me."), Dan("Oh no. Oh no, no. Tom?", 1f)),
            On(StoryCue.Objective, "Obj_10_Key", 3f, Tom("Little brother.|Keep going."))
                .Answer(Dan("What was the dog called? Tom. Tell me what the dog was called.", 0.9f), Core("What was the dog called. What was the dog called, Danny."),
                    Think("It learns words. That's all he ever was. Words it kept.")),
            On(StoryCue.Objective, "Obj_10c_SecondPlate", 3f, Tom("Put your hand on it.|Please.")),
            On(StoryCue.Objective, "Obj_11_Lift3", 2f,
                Dan("He was holding my hand. Tom was holding my hand, and he let go.", 0.85f),
                Tom("Come down.|To me.|Little brother."),
                Dan("You're not my brother.", 0.9f),
                Think("But the real one is down there somewhere. He always came for me. So I'm going.")),
            // ---- Sublevel 6
            In(3, "Core chamber", 2f, Dan("So that's the reactor.", 0.9f), Core("Look at me."), Think("Don't look at it. Don't look at it.")),
            On(StoryCue.Objective, "Obj_12_Overrides", 11f, Tom("I'm scared."))
                .Echo()
                .After(Dan("That's me. I said that. I said that hours ago.", 1f), Think("Three bolts between me and that door. Tom's behind it.")),
            On(StoryCue.Objective, "Obj_12b_Tom", 2.5f, Think("The key he took out of his own hand. It's still warm.")),
            On(StoryCue.Objective, "Obj_13_Call", 2.5f, Dan("What did I do? Tom, what did I just do?", 1.05f), Think("The elevator. South wing. Now.")),
            On(StoryCue.Objective, "Obj_14_Survive", 4f, Core("Wait for me, Danny. We are the same now."), Dan("Shut up! Shut up, shut up!", 1.2f)),
            On(StoryCue.Objective, "Obj_15_Escape", 0.8f, Core("Danny. Danny. Danny. Danny."), Dan("Don't look back. Just run. Run!", 1.2f)),
        };

        internal static Vector3 F(float x, float y, float z) => new Vector3(Phase22Forest.OX + x, y, z);

        private static NoteData[] Notes() => new[]
        {
            K.Note("Note_L1_Letter", "The paper in your jacket",
                "HARROW MINE - DAY SHIFT\n\nVarga, Daniel. Upper galleries.\nNext of kin: Varga, Tomas (brother), night shift.\n\nThis employee is not to be moved to the night shift, whatever the reason.\n\nMeridian Institute\n\n\n(On the back, in Tom's handwriting:)\n\nDanny. I take the nights, you get the days. That is the deal, and you don't ask me why.\n\nIf anything ever happens down here, you do NOT come and get me. Promise me.\n\nI know you. Promise me anyway."),
            K.Note("Note_L1_Notice", "Notice to the night shift",
                "To all residential staff, Sublevel 3\n\n1. If your family asks, you repair PUMPS. The word REACTOR is not used above ground.\n\n2. The low sound at night is the pumps. It is not a voice.\n\nIF YOU HEAR THE PUMPS, DO NOT ANSWER.\n\n3. If the pumps say your name, you have answered them before. Report to Dr. Hale before breakfast.\n\n4. Nobody hums, whistles or sings below Sublevel 3.\n\n(Scratched into the board below:)\n\nMARKO ANSWERED. NOW IT DOES HIS WIFE."),
            K.Note("Note_L2_Survey", "Survey report, Harrow, 1987",
                "Depth 902 m. Drill broke into a cavity, about twenty metres across. No water, no gas.\n\nIn the wall: a mass, green, warm to the touch. We took it for a mineral until it moved to the light.\n\nI. Brandt lowered a microphone. For an hour it recorded nothing at all. Then it played back our own voices, from the morning, before the microphone was there.\n\nIt must have been listening through the rock for years. Why did it go quiet for that one hour?\n\n(In another hand:)\nThat was the hour the driller's boy was missing.\n\nRecommendation: fill the shaft with concrete.\n\n(Stamped:)\nREJECTED. PROPERTY OF MERIDIAN INSTITUTE."),
            K.Note("Note_L2_Names", "Specimen register",
                "For Dr. Hale only. Not to be copied.\n\nIt changes people by the way they met it.\n\nSpecimen 4 - Vera Kossa, night shift. LISTENED. Lost her sight on day two. Hears a coin drop through a wall. Goes quiet when somebody hums to her. Class: CRAWLER.\n\nSpecimen 9 - Ilya Renko, night shift. LOOKED. Is held in place by being looked at. Class: STALKER.\n\nSpecimen 12 - Ruth Adeyemi, night shift. LISTENED. Hum to her, softly. It gives you a few seconds. Do not make a habit of it: IT is listening too.\n\nSpecimen 17 - eleven persons, holding on to each other. They never let go. Class: BRUTE.\n\nNot one of them can open an override. The plates reject a changed hand."),
            K.Note("Note_L3_Okafor", "Written on a work glove",
                "Okafor, maintenance. Leg is broken. Water is coming up.\n\nTom's been on channel four all morning. He told me about his little brother Danny, and how he let go of his hand once.\n\nThen Tom walked past the window. The real one. He put his palm on the plate and the gate came down, and his hand was smoking when he took it off. He shook his head at me and went on down. The channel was still talking.\n\nHe wasn't holding a radio. He told me he gave it to Danny.\n\nSo who's on channel four?\n\nIt only has the words it has heard. It has mine now, I talked enough.\n\nIf somebody answers you in my voice, it isn't me."),
            K.Note("Note_L4_Tom", "The letter on Tom's knee",
                "Danny, it's Tom. I'm on Six and the door is locked from my side. I can't get out, and I'm not going to try.\n\nDon't come down. I got you out once already. You won't remember. You were humming the whole way up.\n\nIf you hear me calling, it isn't me. It only has the words we gave it, and I'm saying these out loud because it's quiet down here and I'm scared.\n\nSo listen. The only way out is up. Down is what it wants. Please. Don't come back to me.\n\nI let go of your hand once. I didn't this time. Go home, Danny."),
        };

        // ============================================================================ the scene

        internal static int Place()
        {
            GameObject old = GameObject.Find("Phase21_Story");
            if (old != null) Object.DestroyImmediate(old);
            K.LoadMaterials();
            root = new GameObject("Phase21_Story").transform;

            var script = AssetDatabase.LoadAssetAtPath<StoryScript>(ScriptPath);
            if (script == null) { script = ScriptableObject.CreateInstance<StoryScript>(); AssetDatabase.CreateAsset(script, ScriptPath); }
            script.beats = Beats();
            EditorUtility.SetDirty(script);
            foreach (IGrouping<string, StoryBeat> twice in script.beats.GroupBy(b => b.id).Where(g => g.Count() > 1)) Debug.LogError("[Story] Two beats are called " + twice.Key);

            var go = new GameObject("Story");
            go.transform.SetParent(root, false);
            var director = go.AddComponent<StoryDirector>();
            P6.Set(director, ("script", script), ("overheard", Phase28Places.Overheard()));

            NoteData[] notes = Notes();
            Lay(notes[0], 0.75f, 0.35f, 25f);
            Lay(notes[1], -6.3f, 8.1f, 170f);
            Lay(notes[2], 55f, 16f, 185f);
            Lay(notes[3], 56.1f, 31.4f, 175f);
            Dead("Okafor", 105.85f, 10.95f, 45f);
            Lay(notes[4], 106.9f, 11.5f, 40f);
            P6.RefreshDatabase();

            Intro(director);
            return script.beats.Length;
        }

        /// <summary>A sheet of paper on whatever surface is there: a desk or the floor.</summary>
        private static void Lay(NoteData note, float x, float z, float yaw)
        {
            if (!Physics.Raycast(new Vector3(x, 1.5f, z), Vector3.down, out RaycastHit hit, 2f, ~0, QueryTriggerInteraction.Ignore)) { Debug.LogWarning("[Story] Nothing under " + note.name); return; }
            K.NoteFlat(note.name, root, hit.point + Vector3.up * 0.006f, yaw, note);
            Phase15PolishBuilder.LabelNote(root.Find(note.name));
        }

        private static void Dead(string name, float x, float z, float yaw)
        {
            if (Physics.CheckBox(new Vector3(x, 0.6f, z), new Vector3(0.25f, 0.4f, 0.25f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) Debug.LogWarning($"[Story] {name} has no room at {x}, {z}");
            var body = (GameObject)PrefabUtility.InstantiatePrefab(ArtImporter.Prefab("F_DeadSitting"), root);
            body.name = "Body_" + name;
            body.transform.SetPositionAndRotation(new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f));
        }

        private static void Intro(StoryDirector director)
        {
            var go = new GameObject("Intro");
            go.transform.SetParent(root, false);
            var cam = new GameObject("IntroCamera").AddComponent<Camera>();
            cam.transform.SetParent(go.transform, false);
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 120f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.enabled = false;
            UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            var canvasGo = new GameObject("IntroCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(go.transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500; // above the HUD, below the loading screen
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            Transform c = canvasGo.transform;

            var black = P6.Rect("Black", c).gameObject.AddComponent<CanvasGroup>();
            P6.Stretch((RectTransform)black.transform);
            P6.Stretch(P6.UiImage("Fill", black.transform, Color.black, false).rectTransform);
            RectTransform Lid(string name, float low, float high)
            {
                RectTransform rt = P6.UiImage(name, c, Color.black, false).rectTransform;
                rt.anchorMin = new Vector2(0f, low);
                rt.anchorMax = new Vector2(1f, high);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                return rt;
            }
            RectTransform upper = Lid("UpperLid", 1f, 1f), lower = Lid("LowerLid", 0f, 0f);

            CanvasGroup Words(string name, float y, float height, int size, Color colour, bool title, out Text text)
            {
                RectTransform rt = P6.Rect(name, c);
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(0f, y);
                rt.sizeDelta = new Vector2(1500f, height);
                text = P6.Label("Text", rt, size, TextAnchor.MiddleCenter, colour);
                P6.Stretch(text.rectTransform);
                text.supportRichText = true;
                text.lineSpacing = 1.15f;
                Phase21Hud.Font(text, title);
                var shade = text.gameObject.AddComponent<Shadow>();
                shade.effectColor = new Color(0f, 0f, 0f, 0.9f);
                shade.effectDistance = new Vector2(2f, -2f);
                return rt.gameObject.AddComponent<CanvasGroup>();
            }
            CanvasGroup captionGroup = Words("Caption", 110f, 150f, 38, new Color(0.9f, 0.88f, 0.82f), false, out Text caption);
            CanvasGroup titleGroup = Words("Title", 470f, 220f, 40, new Color(0.86f, 0.84f, 0.78f), true, out Text title);
            title.text = "<size=110><color=#C8261A>SUBLEVEL 3</color></size>\nHARROW DEEP";
            Words("Counter", 480f, 80f, 58, new Color(0.62f, 0.72f, 0.62f), false, out Text counter);
            Words("Ask", 330f, 80f, 44, new Color(0.95f, 0.9f, 0.8f, 0f), false, out Text ask);
            RectTransform sheet = P6.Rect("Page", c);
            sheet.anchorMin = sheet.anchorMax = sheet.pivot = new Vector2(0.5f, 0.5f);
            sheet.anchoredPosition = new Vector2(0f, 40f);
            sheet.sizeDelta = new Vector2(1060f, 560f);
            sheet.localRotation = Quaternion.Euler(0f, 0f, -1.2f);
            var pageGroup = sheet.gameObject.AddComponent<CanvasGroup>();
            P6.Stretch(P6.UiImage("Paper", sheet, new Color(0.80f, 0.76f, 0.65f), false).rectTransform);
            Text page = P6.Label("Words", sheet, 46, TextAnchor.MiddleCenter, new Color(0.1f, 0.1f, 0.16f));
            P6.Stretch(page.rectTransform);
            page.lineSpacing = 1.3f;
            page.fontStyle = FontStyle.Italic;
            Phase21Hud.Font(page, false);
            CanvasGroup hintGroup = Words("Skip", 34f, 40f, 24, new Color(0.7f, 0.68f, 0.62f, 0f), false, out Text hint);
            hint.text = "Press again to skip";

            AudioSource Sound(string name, AudioClip clip, float volume, bool loop)
            {
                var s = new GameObject(name).AddComponent<AudioSource>();
                s.transform.SetParent(go.transform, false);
                s.playOnAwake = false; s.spatialBlend = 0f; s.volume = volume; s.clip = clip; s.loop = loop; s.priority = 0;
                return s;
            }
            var intro = go.AddComponent<IntroSequence>();
            P6.Set(intro, ("view", cam), ("canvas", canvas), ("black", black), ("captionGroup", captionGroup), ("caption", caption), ("titleGroup", titleGroup), ("skipHint", hint),
                ("upperLid", upper), ("lowerLid", lower), ("voice", Sound("Voice", null, 1f, false)), ("drone", Sound("Drone", SoundBuilder.Load("Ambience/LowDrone"), 0.55f, true)), ("story", director),
                ("counterText", counter), ("pageGroup", pageGroup), ("pageText", page), ("askText", ask), ("titleClip", HorrorSounds.Clip("Sting_2")));
            var so = new SerializedObject(intro);
            // On the ground among the trees.
            so.FindProperty("lyingAt").vector3Value = Phase22Forest.WakeEye;
            so.FindProperty("lyingLook").vector3Value = Phase22Forest.WakeLook;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ============================================================================ the end

        /// <summary>On the player's HUD: the epilogue, and everybody who made the models and sounds.</summary>
        internal static void Ending(Transform hud)
        {
            var ending = hud.GetComponentInChildren<EndingUI>(true);
            ending.transform.SetAsLastSibling(); // above the weapon bar
            Transform blackout = ending.transform.Find("Blackout");
            Transform old = blackout.Find("Epilogue"); // until phase 27 the end was told; now it is shown
            if (old != null) Object.DestroyImmediate(old.gameObject);
            Text credits = ending.transform.Find("Content/CreditsViewport/Credits").GetComponent<Text>();
            string t = credits.text;
            const string from = "Army soldier Character - joneborden123 (CC BY 4.0)\n";
            int first = t.IndexOf(Models[0], System.StringComparison.Ordinal);
            if (first >= 0 && !t.Contains("Crown Victoria")) // written by phase 21: only the newer names are missing
                t = t.Replace("Furniture and props - Poly Haven (CC0)", string.Join("\n", Models.SkipWhile(m => !m.StartsWith("Furniture and props"))));
            t = t.Replace("Made with Chatterbox by Resemble AI. No real person was copied.\n", Voices);
            if (!t.Contains("BigSoundBank")) t = t.Replace("Reload sounds -", "Owls - Joseph Sardin, BigSoundBank (CC0)\nReload sounds -");
            if (!t.Contains("MakeHuman")) t = t.Replace("Monsters and their animations - Adobe Mixamo", "Monsters and their animations - Adobe Mixamo\nThe player and his clothes - MakeHuman community (CC0)");
            if (!t.Contains("Chatterbox")) t = t.Replace("TYPEFACE\n", "VOICES\n" + Voices + "\nTYPEFACE\n");
            if (!t.Contains("danilo3dartist"))
                t = t.Replace(from, from + string.Join("\n", Models) + "\n")
                     .Replace("SOUND\nSynthesised in the editor\n", "SOUND\nSynthesised in the editor, and recordings by\n" + string.Join("\n", Sounds) + "\n\nVOICES\n" + Voices + "\nTYPEFACE\nBarlow Condensed - The Barlow Project Authors (OFL 1.1)\n");
            if (!t.Contains("danilo3dartist") || !t.Contains("Little Robot")) Debug.LogError("[Story] The credits have changed: names are missing.");
            credits.text = t;
        }

        /// <summary>The generated voices follow recordings from two open speech collections; their licences ask for the names.</summary>
        private const string Voices = "Generated with Chatterbox by Resemble AI, after recordings in\nCREMA-D - Cao, Cooper, Keutmann, Gur, Nenkova, Verma (ODbL 1.0)\nLibriTTS-R - Koizumi and others (CC BY 4.0)\n";

        private static readonly string[] Models =
        {
            "Lockers - danilo3dartist (CC BY 4.0)", "Locker - maestronoov (CC BY 4.0)", "Bunk bed - filthycent (CC BY 4.0)", "Old hospital bed - tris09 (CC BY 4.0)",
            "Hospital Stretcher - gunnarcorrea (CC BY 4.0)", "Autopsy Lab Assets - EvanPetrov (CC BY 4.0)", "Mental Asylum Gurney - eymori (CC BY 4.0)", "ForkLift - Mathieu.Godard (CC BY 4.0)",
            "Sink - shiningsalt (CC BY 4.0)", "Washbasin - Odlab (CC BY 4.0)", "Toilet - Js_TuruokaJunpei (CC BY 4.0)", "Toilet - Urpo (CC BY 4.0)", "Rusty Filing Cabinet - pamikoe (CC BY 4.0)",
            "Filing cabinet - dbksbvjkbkv (CC BY 4.0)", "Server Rack - Spellkaze (CC BY 4.0)", "Server Rack and Console - ridellco (CC BY 4.0)", "Big ol generator - tboiston (CC BY 4.0)",
            "Simple Generator - Blender3D (CC BY 4.0)", "PE-77-D Generator - krambulini (CC BY 4.0)", "Medkit - ser_poopums (CC BY 4.0)", "First aid kit - sergeykuchmin (CC BY 4.0)",
            "Dead Body - liltoba (CC BY 4.0)", "Dead Body - LukasBobor (CC BY 4.0)", "Wooden pallet - BlackMike (CC BY 4.0)", "C64 Monitor - hoschu (CC BY 4.0)", "Zombie Corpse - Colin.Greenall (CC BY 4.0)",
            "Furniture and props - Poly Haven (CC0)",
            "Ar15 - wburton95 (CC BY 4.0)", "2001 Crown Victoria Police Interceptor - haoliu95 (CC BY 4.0)", "Free Burned Police Cars, M725 Military Ambulance - kryik1023 (CC BY 4.0)", "Pine Forest - fangzhangmnm (CC BY 4.0)",
            "Tent - venik42 (CC BY 4.0)", "Mine cart Rusted - guguxa (CC BY 4.0)", "Mine Shaft Kit - DudleyLong (CC BY 4.0)", "Military Truck - andrewswihart (CC BY 4.0)", "Abandoned Security Hut - berkgedik (CC BY 4.0)",
            "Monsters and their animations - Adobe Mixamo",
        };

        private static readonly string[] Sounds =
        {
            "Horror Sound Effects Library - Little Robot Sound Factory (CC BY 3.0)\nwww.littlerobotsoundfactory.com", "Monster Sound Effects - Ogrebane (CC0)", "Creature SFX, Metal and Wood SFX - rubberduck (CC0)",
            "Horror Hit Soundpack - psychhead_ (CC0)", "The Free Firearm Sound Library - Ben Jaszczak and others (CC0)", "Reload sounds - SpringySpringo, BMacZero, zer0_sol (CC0)",
        };
    }
}
