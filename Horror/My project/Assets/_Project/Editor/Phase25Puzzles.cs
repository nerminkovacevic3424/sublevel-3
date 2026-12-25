using System.Collections.Generic;
using System.Linq;
using HorrorGame.Interaction;
using HorrorGame.Items;
using UnityEngine;
using UnityEngine.UI;
using K = HorrorGame.EditorTools.Phase11LevelBuilder;
using P6 = HorrorGame.EditorTools.Phase6GameLoopBuilder;

namespace HorrorGame.EditorTools
{
    /// <summary>Builds the four new kinds of puzzle, and checks that each can be solved.</summary>
    internal static class Phase25Puzzles
    {
        private static readonly Color Pale = new Color(0.9f, 0.87f, 0.75f);

        internal static GaugePanel Gauges(string name, Transform p, Vector3 wall, float yaw, string header, string[] levers, int[] effects, int[] starts, int[] low, int[] high, string solved)
        {
            const int scale = 10;
            int n = starts.Length;
            // Shortest way, breadth first: also proves there is one.
            var seen = new HashSet<string> { string.Join(",", starts) };
            var queue = new Queue<(int[] at, string way)>();
            queue.Enqueue((starts, ""));
            string found = null;
            while (queue.Count > 0 && found == null)
            {
                (int[] at, string way) = queue.Dequeue();
                if (Enumerable.Range(0, n).All(g => at[g] >= low[g] && at[g] <= high[g])) { found = way; break; }
                for (int l = 0; l < levers.Length; l++)
                {
                    int[] next = at.Select((v, g) => v + effects[l * n + g]).ToArray();
                    if (next.All(v => v >= 0 && v <= scale) && seen.Add(string.Join(",", next))) queue.Enqueue((next, way + levers[l] + " "));
                }
            }
            if (found == null) Debug.LogError($"[Phase 25] {name} can't be solved!"); else Debug.Log($"[Phase 25] {name}: {found}");

            GameObject go = PuzzleKit.Base(name, p, wall, yaw, new Vector3(0f, 1.42f, 0f), new Vector2(1.5f, 1.12f), header);
            var panel = go.AddComponent<GaugePanel>();
            var needles = new List<Object>();
            var lamps = new List<Object>();
            Material face = K.Lit("Puzzle_Dial", new Color(0.82f, 0.8f, 0.72f), 0f, 0.3f);
            for (int g = 0; g < n; g++)
            {
                float x = (g - (n - 1) * 0.5f) * 0.44f;
                K.Visual(PrimitiveType.Cylinder, go.transform, new Vector3(x, 1.6f, -0.05f), new Vector3(90f, 0f, 0f), new Vector3(0.36f, 0.012f, 0.36f), K.rustMat);
                K.Visual(PrimitiveType.Cylinder, go.transform, new Vector3(x, 1.6f, -0.06f), new Vector3(90f, 0f, 0f), new Vector3(0.32f, 0.012f, 0.32f), face);
                for (int v = 0; v <= scale; v++)
                {
                    float a = Mathf.Lerp(120f, -120f, v / (float)scale);
                    bool good = v >= low[g] && v <= high[g];
                    K.NoShadow(K.Visual(PrimitiveType.Cube, go.transform, new Vector3(x, 1.6f, -0.075f) + Quaternion.Euler(0f, 0f, a) * Vector3.up * 0.13f, new Vector3(0f, 0f, a),
                        good ? new Vector3(0.05f, 0.045f, 0.004f) : new Vector3(0.008f, 0.03f, 0.004f), good ? K.greenGlow : K.darkMat));
                }
                Transform needle = new GameObject("Needle").transform;
                needle.SetParent(go.transform, false);
                needle.localPosition = new Vector3(x, 1.6f, -0.082f);
                K.NoShadow(K.Visual(PrimitiveType.Cube, needle, new Vector3(0f, 0.055f, 0f), Vector3.zero, new Vector3(0.012f, 0.13f, 0.004f), K.Lit("Puzzle_Needle", new Color(0.6f, 0.05f, 0.03f), 0f, 0.3f)));
                needles.Add(needle);
                lamps.Add(PuzzleKit.Lamp(go.transform, new Vector3(x, 1.36f, -0.05f)));
            }
            for (int l = 0; l <= levers.Length; l++)
            {
                float x = (l - levers.Length * 0.5f) * 0.33f;
                bool vent = l == levers.Length;
                GameObject b = PuzzleKit.Button(go.transform, panel, l, vent ? "Let the pressure out" : "Open the " + levers[l].ToLower() + " valve", new Vector3(x, 1.12f, -0.08f), new Vector3(0.24f, 0.24f, 0.1f));
                K.Visual(PrimitiveType.Cylinder, b.transform, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.17f, 0.02f, 0.17f), vent ? K.paintMat : K.rustMat);
                foreach (float a in new[] { 0f, 90f }) K.Visual(PrimitiveType.Cube, b.transform, new Vector3(0f, 0f, -0.03f), new Vector3(0f, 0f, a), new Vector3(0.15f, 0.025f, 0.025f), vent ? K.redGlow : K.darkMat);
                PuzzleKit.Label(go.transform, vent ? "VENT" : levers[l], new Vector3(x, 0.95f, -0.05f), 0.0016f, 24, Pale);
            }
            PuzzleKit.Finish(panel, go, solved, "Puzzle/DialClick");
            P6.SetArray(panel, "pressClips", HorrorSounds.Clips("PipeTurn").Cast<Object>().ToArray());
            P6.Set(panel, ("gauges", n), ("scale", scale), ("lampOn", K.greenGlow), ("lampOff", K.redGlow));
            PuzzleKit.SetInts(panel, "effects", effects);
            PuzzleKit.SetInts(panel, "starts", starts);
            PuzzleKit.SetInts(panel, "low", low);
            PuzzleKit.SetInts(panel, "high", high);
            P6.SetArray(panel, "needles", needles.ToArray());
            P6.SetArray(panel, "lamps", lamps.ToArray());
            return panel;
        }

        /// <summary>The start is what is left when the solution's switches are pressed on a full lamp, so it can always be solved.</summary>
        internal static LampsPanel Lamps(string name, Transform p, Vector3 wall, float yaw, string header, int[] solution, Light lamp, string solved)
        {
            bool[] cells = Enumerable.Repeat(true, 9).ToArray();
            foreach (int i in solution) LampsPanel.Turn(cells, 3, i);
            GameObject go = PuzzleKit.Base(name, p, wall, yaw, new Vector3(0f, 1.42f, 0f), new Vector2(0.95f, 1.08f), header);
            var panel = go.AddComponent<LampsPanel>();
            var bulbs = new List<Object>();
            for (int i = 0; i < 9; i++)
            {
                GameObject b = PuzzleKit.Button(go.transform, panel, i, "Switch lamp " + (i + 1), new Vector3((i % 3 - 1) * 0.27f, 1.65f - i / 3 * 0.27f, -0.07f), new Vector3(0.24f, 0.24f, 0.08f));
                K.Visual(PrimitiveType.Cylinder, b.transform, new Vector3(0f, 0f, 0.01f), new Vector3(90f, 0f, 0f), new Vector3(0.23f, 0.015f, 0.23f), K.rustMat);
                bulbs.Add(K.NoShadow(K.Visual(PrimitiveType.Sphere, b.transform, new Vector3(0f, 0f, -0.02f), Vector3.zero, new Vector3(0.17f, 0.17f, 0.07f), K.deadLamp)).GetComponent<Renderer>());
            }
            PuzzleKit.Finish(panel, go, solved, "Puzzle/BreakerFlip");
            P6.Set(panel, ("start", string.Concat(cells.Select(c => c ? '1' : '0'))), ("on", K.Glow("Puzzle_Bulb", new Color(3.2f, 2.9f, 2.2f))), ("off", K.deadLamp), ("lamp", lamp));
            P6.SetArray(panel, "bulbs", bulbs.ToArray());
            return panel;
        }

        /// <summary>One clip at the foot of each bed. answer: for each bed, the number of the chart that belongs there.</summary>
        internal static ChartPanel Charts(string name, Transform p, Vector3[] beds, float yaw, ItemData[] charts, string[] names, int[] answer, Door door, string solved)
        {
            var go = new GameObject(name);
            go.transform.SetParent(p, false);
            go.transform.position = beds[beds.Length / 2];
            var panel = go.AddComponent<ChartPanel>();
            var labels = new List<Object>();
            var sheets = new List<Object>();
            for (int i = 0; i < beds.Length; i++)
            {
                Transform holder = new GameObject("Bed_" + (i + 1)).transform;
                holder.SetParent(go.transform, false);
                holder.SetPositionAndRotation(beds[i], Quaternion.Euler(0f, yaw, 0f));
                GameObject b = PuzzleKit.Button(holder, panel, i, "Hang a chart on bed " + (i + 1), new Vector3(0f, 0.05f, 0f), new Vector3(0.5f, 0.6f, 0.2f));
                K.Visual(PrimitiveType.Cube, holder, new Vector3(0f, 0.02f, 0f), Vector3.zero, new Vector3(0.34f, 0.46f, 0.02f), K.woodMat);
                K.Visual(PrimitiveType.Cube, holder, new Vector3(0f, 0.24f, -0.015f), Vector3.zero, new Vector3(0.14f, 0.05f, 0.03f), K.rustMat);
                K.Visual(PrimitiveType.Cube, holder, new Vector3(0f, -0.4f, 0f), Vector3.zero, new Vector3(0.04f, 0.4f, 0.03f), K.rustMat);
                GameObject sheet = K.Visual(PrimitiveType.Cube, holder, new Vector3(0f, 0f, -0.014f), Vector3.zero, new Vector3(0.29f, 0.4f, 0.006f), K.paperMat);
                sheets.Add(sheet);
                labels.Add(PuzzleKit.Label(holder, "- no chart -", new Vector3(0f, 0.08f, -0.03f), 0.0011f, 38, new Color(0.35f, 0.06f, 0.04f)));
                PuzzleKit.Label(holder, "BED " + (i + 1), new Vector3(0f, 0.33f, -0.03f), 0.0014f, 34, Pale);
            }
            PuzzleKit.Finish(panel, go, solved, "Items/Paper");
            P6.Set(panel, ("door", door));
            P6.SetArray(panel, "charts", charts);
            P6.SetArray(panel, "labels", labels.ToArray());
            P6.SetArray(panel, "sheets", sheets.ToArray());
            PuzzleKit.SetInts(panel, "answer", answer);
            var so = new UnityEditor.SerializedObject(panel);
            var list = so.FindProperty("names");
            list.arraySize = names.Length;
            for (int i = 0; i < names.Length; i++) list.GetArrayElementAtIndex(i).stringValue = names[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return panel;
        }

        internal static TunerPanel Tuner(string name, Transform p, Vector3 at, float yaw, string header, int target, AudioClip voice, string solved)
        {
            GameObject go = PuzzleKit.Base(name, p, at, yaw, new Vector3(0f, 1.42f, 0f), new Vector2(1.3f, 0.72f), header);
            var panel = go.AddComponent<TunerPanel>();
            K.Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, 1.6f, -0.05f), Vector3.zero, new Vector3(0.96f, 0.1f, 0.02f), K.Lit("Puzzle_Dial", new Color(0.82f, 0.8f, 0.72f), 0f, 0.3f));
            for (int i = 0; i <= 20; i++) K.NoShadow(K.Visual(PrimitiveType.Cube, go.transform, new Vector3(-0.4f + i * 0.04f, 1.585f, -0.062f), Vector3.zero, new Vector3(0.004f, i % 5 == 0 ? 0.06f : 0.03f, 0.004f), K.darkMat));
            Transform needle = new GameObject("Needle").transform;
            needle.SetParent(go.transform, false);
            needle.localPosition = new Vector3(0f, 1.6f, -0.07f);
            K.NoShadow(K.Visual(PrimitiveType.Cube, needle, Vector3.zero, Vector3.zero, new Vector3(0.012f, 0.11f, 0.006f), K.redGlow));
            Text display = PuzzleKit.Label(go.transform, "88.0", new Vector3(0f, 1.44f, -0.05f), 0.0022f, 54, new Color(1f, 0.6f, 0.2f));
            string[] names = { "- 1", "- 0.1", "+ 0.1", "+ 1", "LISTEN" };
            for (int i = 0; i < 5; i++)
            {
                float x = (i - 2) * 0.24f;
                GameObject b = PuzzleKit.Button(go.transform, panel, i, i == 4 ? "Listen" : "Tune " + names[i], new Vector3(x, 1.26f, -0.07f), new Vector3(0.2f, 0.18f, 0.08f));
                K.Visual(PrimitiveType.Cube, b.transform, Vector3.zero, Vector3.zero, new Vector3(0.17f, 0.12f, 0.05f), i == 4 ? K.amberGlow : K.rustMat);
                PuzzleKit.Label(go.transform, names[i], new Vector3(x, 1.26f, -0.1f), 0.0014f, 26, i == 4 ? Color.black : Pale);
            }
            PuzzleKit.Finish(panel, go, solved, "Puzzle/DialClick");
            AudioSource Loop(string n, AudioClip clip)
            {
                var s = Phase25Kit.Speaker(new GameObject(n), 12f);
                s.transform.SetParent(go.transform, false);
                s.transform.localPosition = new Vector3(0f, 1.4f, -0.1f);
                s.clip = clip; s.loop = true; s.volume = 0.3f;
                return s;
            }
            P6.Set(panel, ("target", target), ("display", display), ("needle", needle), ("hiss", Loop("Hiss", SoundBuilder.Load("Ambience/ElectricBuzz"))), ("voice", Loop("Station", voice)));
            return panel;
        }
    }
}
