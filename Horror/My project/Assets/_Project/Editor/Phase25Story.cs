using System.Collections.Generic;
using System.Linq;
using HorrorGame.Core;
using HorrorGame.Events;
using HorrorGame.Interaction;
using HorrorGame.Items;
using HorrorGame.Story;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using K = HorrorGame.EditorTools.Phase11LevelBuilder;
using P6 = HorrorGame.EditorTools.Phase6GameLoopBuilder;
using Kit = HorrorGame.EditorTools.Phase25Kit;
using S = HorrorGame.EditorTools.Phase21Story;
using Shot = HorrorGame.Story.IntroSequence.Shot;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// What is written and said in the Ward and in the drift of 1987 (phase 25, new script in phase 28), and Dr. Hale's tapes.
    /// The scenes are in Phase28Scenes.
    ///
    /// Josef Krall, the Warden, has seventeen beds and only ever had sixteen patients: bed 17 has been made up for the boy of
    /// 1987 ever since. When the light came he was holding Room 9 shut, and he and the four people behind the door became one.
    /// They still speak, and they don't agree with him: Ilse Brandt warns, Peter Novak begs for concrete, Ana Reyes knows the
    /// door codes, Marko Dunn gives Dan away. Dr. Hale is deaf since the blast, so the Core can't reach Hale at all.
    /// </summary>
    internal static class Phase25Story
    {
        private const int Ward = 5, Drift = 6; // numbers of the levels on the map
        private static Transform root;

        // ============================================================================ pages

        private static readonly (string file, string title, string body)[] Pages =
        {
            ("Note_L0_Radio", "Taped inside the truck",
                "Tunnel rescue channel is 96.6 now. The old one is full of voices, and none of them are ours.\n\nIf the tuner drifts, bring it back by hand.\n\nK."),
            ("Note_W_Cell", "Scratched with a spoon",
                "He counts the BEDS. Out loud, every round, and he always gets to seventeen. Then he stands at the last one and waits.\n\nThere were never seventeen of us. There were sixteen, and there are fewer every day. This bed is the one he waits at. Nobody has ever slept in it.\n\nWhen the lift man came to fix the lock he put the dials on the inside, for the staff. It wants the number of people who ANSWER when he counts. I scratched them on the wall.\n\nMorning first. Then noon. Then night."),
            ("Note_W_Generator", "Ward generator, starting",
                "Bring all three needles into the green at the same time.\n\nSTEAM pushes the first gauge hard, and the second a little.\nOIL pushes the second, and the third a little.\nAIR pushes the third, and lets the first one sink.\n\nIf you spoil it, VENT and begin again.\n\nIt is loud. He will come to look. Know where you are going to hide BEFORE you turn the last valve."),
            ("Note_W_Rules", "Rules for the night staff",
                "1. Charts hang on the beds. The office lock reads the clips: wrong charts, no door. Dr. Hale does not want visitors.\n\n2. The ones who LOOKED: cover every mirror.\nThe ones who LISTENED: nobody speaks, nobody hums, cotton in their ears.\nThe ones who HELD ON to each other: double straps.\n\n3. Do not run in the corridor. He does not like it when somebody runs.\n\n4. You hear the keys before you see him. When you hear them, get into a locker and hold your breath.\n\n5. Bed 17 stays made. Do not ask him about it. Do NOT sit on it."),
            ("Note_W_Card", "Patient file: Varga, D.",
                "MERIDIAN INSTITUTE, HARROW\n\nName: VARGA, D.\nAge: 4\nBed: 17\nAdmitted: 1987\nDischarged: \n\nExposure: 55 minutes, by hand\nDiet: warm milk\nBelongings: one blanket (blue)\n\nRemarks: NOT YET ARRIVED.\n\n(The last three words have been written again, every year, one under the other, in the same careful hand.)"),
            ("Note_W_Night", "Night round, bed 17",
                "Blanket turned back. Milk warmed. Nobody came.\n\nBlanket turned back. Milk warmed. Nobody came.\n\nBlanket turned back. Milk warmed. Nobody came.\n\n(It goes on like that to the bottom of the sheet, and on the back. The last line is still wet.)\n\nPatient has arrived. He has grown. Lock the door."),
            ("Note_W_Warden", "Personnel file: Krall, Josef",
                "KRALL, JOSEF. Head of the Ward. Before that, nineteen years in a prison.\n\nPunctual, gentle with the patients, no family. In 1987 he was told to make up a bed for a small boy who was never brought. He has made it up every morning since.\n\n(Below, in Dr. Hale's hand:)\n\nTwelve past two. The light came up through the floor. Krall was holding the door of Room 9, and Ilse Brandt, Peter Novak, Ana Reyes and Marko Dunn were behind it, holding on to each other.\n\nThere is no door any more. There is Krall, and in some way there are the other four. The keys have grown into his hand.\n\nThey talk. They don't agree with him.\n\nI don't believe he wants to hurt anybody. He wants to put the last patient to bed. He doesn't know what his hands do now."),
            ("Note_W_Dan", "File 1987/1: the boy",
                "D.V., male, four years old. Son of a driller of the first crew.\n\nFound after fifty-five minutes at the drill face, alone, in the dark, with his hand flat against IT. Not crying. Humming.\n\nEverybody else who has met it was changed by it. The boy was not. I can only find one difference: he was the only one who ever introduced himself.\n\nIt kept his hum. He has been in tune with it ever since.\n\nRecommendation, 1987: fit to go home. Signed: Hale.\n\n(Added in pencil, years later:)\nHe wasn't fit to go home. I knew it when I signed.\n\nThe plates need an unchanged hand. After last night there is exactly one."),
            ("Note_W_Surgery", "Pinned to the lamp",
                "The big lamp takes so much current that the shutters open only while ALL NINE bulbs burn.\n\nEvery switch turns its own bulb and the ones next to it: above, below, left, right.\n\nAnd leave the wrecked lift alone. He sleeps in there. If he sleeps."),
            ("Note_D_Soldier", "A soldier's notebook",
                "Squad of six. Orders: go down the 1987 shaft, find the lower lift, seal it.\n\nLamps bring them. We learned that in four minutes. Three of us.\n\nThe goggles don't. They walk right past you if you stand still in the dark, even the blind ones on the ceiling. But the goggles eat batteries.\n\nThere's another one behind us. Not like the others. He came down through the hospital. He's got KEYS.\n\nI can hear him counting. He's at five.\n\nThere are six of us."),
            ("Note_D_Bell", "Shaft signals, first drift",
                "For the cage, ring in this order:\n\nMEN, so that he knows who is coming.\nLOWER.\nSLOW, because the rope is old.\nLOWER, again, so that he believes you.\nSTOP.\n\nAnything else and the winding man goes home.\n\nThe cage takes its time. If something comes in while you wait, don't stand there. The old tunnel north of the station leads all the way round, for a thin man."),
            ("Note_D_Crew", "Letter, never sent",
                "Harrow, 1987\n\nDear Anna,\n\nI brought the boys down today because you were at your mother's. I know. I know.\n\nI told Tomas one thing: hold your brother's hand. He is eight, Anna. He let go for one minute, to look at the drill.\n\nWe looked for Danny for nearly an hour, with every lamp we had. He was at the drill face, humming, with his hand on the wall.\n\nI asked him if he'd been afraid. He said no, it asked him his name.\n\nHe told it.\n\nTomas has not said a word since. He is holding Danny's hand. He won't let anybody take it.\n\nEmil"),
            ("Note_D_Paper", "A paper with a stamp",
                "AGREEMENT\n\nbetween the Meridian Institute and Mr. Emil VARGA, driller.\n\n1. Mr. Varga did not see anything on the day of the breakthrough. Neither did his sons.\n\n2. Mr. Varga receives the sum named overleaf, at once and in cash.\n\n3. When the younger son, DANIEL, comes of age, there will be a position for him at Harrow. Mr. Varga undertakes to see that he takes it.\n\nSigned:  Emil Varga\n\n(The ink has run at one corner, as if something had dripped on it.)"),
            ("Note_D_Drill", "Drill report, last page",
                "Depth 902 m. The bit went through and there was no resistance. The hole was warm. Something had already been pushing from the other side.\n\nWe did not find it.\nWe opened the door.\n\nNobody has ever spoken to it. Decades of us, up there, shouting and swearing and singing in the rock over its head, and nobody ever said a word TO it. Until the boy.\n\nThe men want to blast the drift shut. There is dynamite in the camp, but the gas is bad: whoever lights a fuse before the fan has run buries us all.\n\nP. Novak: \"Concrete. Fill it up with concrete, all of it, today.\""),
            ("Tape_Hale1", "Tape 1: Dr. Hale (before the blast)",
                "\"Sixteen patients tonight. Krall says seventeen. He has made up the empty bed again, and I have stopped correcting him. The ones who listened hear better than any instrument I own. The ones who looked can't move while you watch them. It changes people by the way they met it.\""),
            ("Tape_Hale2", "Tape 2: Dr. Hale (before the blast)",
                "\"It can't invent. It took me years to see that. It has never once said a word that somebody hadn't said to it first. It cuts them up, and it puts them in a new order. That's why nobody may answer the pumps. Every word you give it is a word it can call you with.\""),
            ("Tape_Hale3", "Tape 3: Dr. Hale (before the blast)",
                "\"I examined the boy in 1987, and I signed him fit to go home. I knew that he wasn't. He was the only person who ever told it his name. I don't think it wants to hurt anyone. I think it wants somebody to answer. I'm not sure that it knows the difference.\""),
        };

        /// <summary>One page, made or brought up to date.</summary>
        internal static NoteData N(string file)
        {
            var p = Pages.First(x => x.file == file);
            return K.Note(p.file, p.title, p.body);
        }

        // ============================================================================ voices

        private static StoryLine Hale(string text) => S.Say("Dr. Hale", "hale", text, 0.7f);

        private static readonly (string note, string[] lines)[] Tapes =
        {
            ("Tape_Hale1", new[] { "Sixteen patients tonight. Krall says seventeen. He has made up the empty bed again, and I have stopped correcting him.", "The ones who listened hear better than any instrument I own. The ones who looked can't move while you watch them.", "It changes people by the way they met it." }),
            ("Tape_Hale2", new[] { "It can't invent. It took me years to see that. It has never once said a word that somebody hadn't said to it first.", "It cuts them up, and it puts them in a new order. That's why nobody may answer the pumps.", "Every word you give it is a word it can call you with." }),
            ("Tape_Hale3", new[] { "I examined the boy in 1987, and I signed him fit to go home. I knew that he wasn't.", "He was the only person who ever told it his name.", "I don't think it wants to hurt anyone. I think it wants somebody to answer. I'm not sure that it knows the difference." }),
        };

        private static StoryBeat[] Beats() => new[]
        {
            // ---- the Ward: the radio is dead here, and that is worse
            S.In(Ward, "Your cell", 3f,
                S.Dan("My gun. He took my gun. He took everything.", 1f),
                S.Think("There is no floor between four and five. There never was. So where am I?")),
            S.On(StoryCue.Note, "Note_W_Card", 1f, S.Dan("That's my name. It says nineteen eighty-seven. I was four.", 0.95f), S.Dan("Tom? How did you know what I was reading?", 0.8f)),
            S.On(StoryCue.Objective, "Obj_7c_WardPower", 1.5f, S.Dan("Quiet. Quiet. Just don't let him hear you.", 0.95f), S.Think("Keys. As long as I can hear the keys, I know where he is.")),
            S.In(Ward, "Patient ward", 2f, S.Dan("These were people. They kept people here.")),
            S.On(StoryCue.Objective, "Obj_7d_Charts", 2f, S.Dan("Okay. Lights. That was too loud. That was much too loud!", 1.05f)),
            S.In(Ward, "Showers", 2f, S.Dan("It smells like bleach. And something under the bleach.")),
            S.In(Ward, "Theatre", 1.5f, S.Dan("Chairs. They sat here and they watched.")),
            S.On(StoryCue.Objective, "Obj_7e_WardKey", 2f, S.Think("The office. If there's a way out of here, it's in there.")),
            S.On(StoryCue.Note, "Note_W_Dan", 1f, S.Dan("Four years old. That's... no. No, that's not me.", 0.9f), S.Dan("I remember the dark. I remember somebody singing.", 0.7f)),
            S.In(Ward, "Surgery", 1.5f, S.Dan("I'm through. I'm through. Oh God, my heart.", 1f)),
            S.On(StoryCue.Objective, "Obj_7g_Guns", 0.5f, S.Dan("He's in the lift. He's been in the lift the whole time!", 1.2f)),
            S.On(StoryCue.Objective, "Obj_7h_WardLift", 1.5f, S.Dan("There you are. Come here. Come here.", 0.9f), S.Think("Bullets won't stop him. But they make me feel better.")),
            S.On(StoryCue.Objective, "Obj_8_CutPower", 1.5f,
                S.Tom("Danny.|I can hear you.|Come down."),
                S.Think("There's no battery in it. There's nothing in it. It never needed the radio.")),
            // ---- the drift
            S.On(StoryCue.Objective, "Obj_11b_Goggles", 3f,
                S.Dan("I can't see my own hands.", 0.9f),
                S.Core("You remember this place."),
                S.Dan("Get out of my head!", 1.15f)),
            S.On(StoryCue.Objective, "Obj_11c_Air", 1.5f, S.Dan("Okay. I can see. I can see, and I wish I couldn't.", 0.95f)),
            S.In(Drift, "Miners' camp", 2f, S.Think("Dad worked down here. He never talked about it. Not once.")),
            S.In(Drift, "Drill chamber", 2f, S.Dan("This is it. This is where they broke through.", 0.8f), S.Core("You put your hand here."), S.Think("I know. I know I did.")),
            S.On(StoryCue.Note, "Note_D_Crew", 1f, S.Dan("He told it his name. I told it my name.", 0.8f)),
            S.On(StoryCue.Note, "Note_D_Paper", 1f, S.Dan("That's Dad's name. He signed it. He sold me.", 0.95f), S.Think("Every morning for eleven years I thought I had been lucky to get this job.")),
            S.On(StoryCue.Objective, "Obj_11f_Bell", 3f, S.Dan("That door won't hold. Come on, the bell. Where's the bell?", 1.1f)),
            S.On(StoryCue.Objective, "Obj_11g_DriftLift", 4f, S.Dan("Keys. No. No, not him. Not down here!", 1.2f), S.Think("The gap in the tunnel. He can't follow me through the gap.")),
        };

        /// <summary>For the list of lines to record.</summary>
        internal static void AllLines()
        {
            Beats();
            foreach ((string _, string[] lines) in Tapes) foreach (string l in lines) Hale(l);
            Broadcast();
        }

        internal static AudioClip Broadcast() => VoiceLines.Clip("army", "All rescue teams, this is Harrow control. Do not go down. Repeat, do not go down. The survivors in the mine are not survivors.", 0.5f);

        // ============================================================================ into the game

        internal static int Place()
        {
            GameObject old = GameObject.Find("Phase25_Story");
            if (old != null) Object.DestroyImmediate(old);
            root = new GameObject("Phase25_Story").transform;

            var script = AssetDatabase.LoadAssetAtPath<StoryScript>("Assets/_Project/Settings/Story.asset");
            StoryBeat[] mine = Beats();
            script.beats = script.beats.Where(b => mine.All(m => m.id != b.id)).Concat(mine).ToArray();
            EditorUtility.SetDirty(script);

            // ---- tapes
            K.OX = Phase25Ward.OX;
            Tape(0, 3.9f, 28.4f, 300f, "TableSmall");
            Tape(1, 17f, 17.6f, 20f, "TableSmall");
            K.OX = Phase25Drift.OX;
            Tape(2, 12.6f, -5.1f, 100f, "CrateLow");
            K.OX = 60f;

            return mine.Length;
        }

        private static void Tape(int i, float x, float z, float yaw, string stand)
        {
            Transform t = Kit.Put(root, stand, x, z, yaw);
            Physics.SyncTransforms();
            Physics.Raycast(K.V(x, 1.6f, z), Vector3.down, out RaycastHit hit, 2f, 1, QueryTriggerInteraction.Ignore);
            var go = new GameObject(Tapes[i].note);
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(hit.point, Quaternion.Euler(0f, yaw, 0f));
            K.Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, 0.035f, 0f), Vector3.zero, new Vector3(0.26f, 0.07f, 0.17f), K.Lit("P25_Recorder", new Color(0.12f, 0.12f, 0.11f), 0.3f, 0.4f));
            foreach (float k in new[] { -0.055f, 0.055f })
            {
                K.Visual(PrimitiveType.Cylinder, go.transform, new Vector3(k, 0.075f, 0.02f), Vector3.zero, new Vector3(0.085f, 0.006f, 0.085f), K.Lit("P25_Reel", new Color(0.45f, 0.4f, 0.32f), 0.4f, 0.5f));
                K.Visual(PrimitiveType.Cylinder, go.transform, new Vector3(k, 0.082f, 0.02f), Vector3.zero, new Vector3(0.02f, 0.005f, 0.02f), K.darkMat);
            }
            K.Visual(PrimitiveType.Cube, go.transform, new Vector3(0.09f, 0.075f, -0.06f), Vector3.zero, new Vector3(0.015f, 0.012f, 0.015f), K.redGlow);
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.08f, 0f);
            box.size = new Vector3(0.36f, 0.22f, 0.28f);
            K.Lamp("Glow", go.transform, hit.point + Vector3.up * 0.35f, new Color(1f, 0.4f, 0.25f), 0.5f, 1.6f, false, false, false).name = "Glow";
            var tape = go.AddComponent<Tape>();
            P6.Set(tape, ("prompt", "Play the tape"), ("transcript", N(Tapes[i].note)), ("source", Kit.Speaker(go, 8f)), ("click", SoundBuilder.Load("Puzzle/DialClick")));
            StoryLine[] lines = Tapes[i].lines.Select(Hale).ToArray();
            var so = new SerializedObject(tape);
            SerializedProperty list = so.FindProperty("lines");
            list.arraySize = lines.Length;
            for (int k = 0; k < lines.Length; k++) list.GetArrayElementAtIndex(k).boxedValue = lines[k];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
