using System.Collections.Generic;
using System.Linq;
using HorrorGame.Interaction;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using K = HorrorGame.EditorTools.Phase11LevelBuilder;
using Object = UnityEngine.Object;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Builds wall-panel puzzles: pipe router, button sequence, memory pattern and dial lock.
    /// Every panel stands at a wall point with its local -z facing the player; local +x is the
    /// player's right. yaw = the direction the player looks (into the wall).
    /// </summary>
    internal static class PuzzleKit
    {
        private static readonly Color Amber = new Color(1f, 0.75f, 0.4f), Pale = new Color(0.9f, 0.87f, 0.75f);

        // A matt, near-black face: the flashlight must not wash out the lettering.
        private static Material Plate => K.Lit("Puzzle_Plate", new Color(0.055f, 0.06f, 0.06f), 0f, 0.15f);
        private static Material Tile => K.Lit("Puzzle_Tile", new Color(0.12f, 0.125f, 0.13f), 0f, 0.2f);
        private static Material DryPipe => K.Lit("Puzzle_DryPipe", new Color(0.62f, 0.6f, 0.55f), 0.1f, 0.3f);

        // ============================================================================ router

        internal static RouterPanel Router(string name, Transform parent, Vector3 wall, float yaw, string header, string layout,
            int inletRow, int outletRow, Color flow, string solvedMessage)
        {
            string[] rows = layout.Split('/');
            int w = rows[0].Length, h = rows.Length;
            if (!Solvable(rows, inletRow, outletRow)) Debug.LogError($"[PuzzleKit] {name}: layout {layout} can't be solved!");

            const float cell = 0.21f;
            float top = 1.42f + (h - 1) * cell * 0.5f;
            GameObject go = Base(name, parent, wall, yaw, new Vector3(0f, 1.45f, 0f), new Vector2(w * cell + 0.5f, h * cell + 0.42f), header);
            var panel = go.AddComponent<RouterPanel>();
            Material wet = K.Glow("Puzzle_Flow_" + ColorUtility.ToHtmlStringRGB(flow), flow * 1.8f);
            var tiles = new List<Object>();
            for (int i = 0; i < w * h; i++)
            {
                char c = rows[i / w][i % w];
                var tile = new GameObject($"Tile_{i / w}_{i % w}");
                tile.transform.SetParent(go.transform, false);
                tile.transform.localPosition = new Vector3((i % w - (w - 1) * 0.5f) * cell, top - i / w * cell, -0.07f);
                K.Visual(PrimitiveType.Cube, tile.transform, Vector3.zero, Vector3.zero, new Vector3(cell - 0.012f, cell - 0.012f, 0.02f), c == '.' ? K.rustMat : Tile);
                Transform pipe = new GameObject("Pipe").transform;
                pipe.SetParent(tile.transform, false);
                pipe.localPosition = new Vector3(0f, 0f, -0.02f);
                int shape = RouterPanel.Shape(c);
                for (int bit = 0; bit < 4; bit++)
                {
                    if ((shape & (1 << bit)) == 0) continue;
                    Vector3 dir = bit == 0 ? Vector3.up : bit == 1 ? Vector3.right : bit == 2 ? Vector3.down : Vector3.left;
                    Vector3 size = bit % 2 == 0 ? new Vector3(0.05f, cell * 0.5f, 0.03f) : new Vector3(cell * 0.5f, 0.05f, 0.03f);
                    K.Visual(PrimitiveType.Cube, pipe, dir * cell * 0.24f, Vector3.zero, size, DryPipe);
                }
                if (shape != 0)
                {
                    K.Visual(PrimitiveType.Cylinder, pipe, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.06f, 0.018f, 0.06f), DryPipe);
                    tile.AddComponent<BoxCollider>().size = new Vector3(cell - 0.01f, cell - 0.01f, 0.06f);
                    Phase6GameLoopBuilder.Set(tile.AddComponent<PuzzleButton>(), ("panel", panel), ("index", i), ("prompt", "Turn pipe"));
                }
                tiles.Add(pipe);
            }
            float edge = w * cell * 0.5f;
            foreach ((int row, float side, string text) in new[] { (inletRow, -1f, "IN"), (outletRow, 1f, "OUT") })
            {
                float y = top - row * cell;
                K.Visual(PrimitiveType.Cube, go.transform, new Vector3(side * (edge + 0.06f), y, -0.08f), Vector3.zero, new Vector3(0.12f, 0.06f, 0.05f), side < 0f ? wet : K.amberGlow);
                Label(go.transform, text, new Vector3(side * (edge + 0.17f), y, -0.05f), 0.0016f, 24, Pale);
            }
            Finish(panel, go, solvedMessage, "Puzzle/DialClick");
            Phase6GameLoopBuilder.SetArray(panel, "pressClips", HorrorSounds.Clips("PipeTurn").Cast<Object>().ToArray());
            Phase6GameLoopBuilder.Set(panel, ("layout", layout), ("inletRow", inletRow), ("outletRow", outletRow),
                ("flowMaterial", wet), ("dryMaterial", DryPipe));
            Phase6GameLoopBuilder.SetArray(panel, "tiles", tiles.ToArray());
            return panel;
        }

        /// <summary>Is there any set of turns that connects the inlet to the outlet?</summary>
        private static bool Solvable(string[] rows, int inletRow, int outletRow)
        {
            int w = rows[0].Length, h = rows.Length;
            var seen = new HashSet<int>();
            // dir: 0 up, 1 right, 2 down, 3 left = the way the flow is moving as it enters the cell.
            bool Walk(int x, int y, int dir)
            {
                if (x == w && y == outletRow && dir == 1) return true;
                if (x < 0 || y < 0 || x >= w || y >= h || rows[y][x] == '.' || !seen.Add(y * w + x)) return false;
                bool ok = rows[y][x] == 'I' ? Step(x, y, dir) : Step(x, y, (dir + 1) % 4) || Step(x, y, (dir + 3) % 4);
                seen.Remove(y * w + x);
                return ok;
            }
            bool Step(int x, int y, int d) => Walk(x + (d == 1 ? 1 : d == 3 ? -1 : 0), y + (d == 2 ? 1 : d == 0 ? -1 : 0), d);
            return Walk(0, inletRow, 1);
        }

        // ============================================================================ sequence

        internal static SequencePanel Sequence(string name, Transform parent, Vector3 wall, float yaw, string header,
            string[] labels, int[] order, string solvedMessage)
        {
            float width = labels.Length * 0.26f + 0.2f;
            GameObject go = Base(name, parent, wall, yaw, new Vector3(0f, 1.42f, 0f), new Vector2(width, 0.8f), header);
            var panel = go.AddComponent<SequencePanel>();
            for (int i = 0; i < labels.Length; i++)
            {
                float x = (i - (labels.Length - 1) * 0.5f) * 0.26f;
                GameObject b = Button(go.transform, panel, i, "Press " + labels[i], new Vector3(x, 1.3f, -0.07f), new Vector3(0.18f, 0.2f, 0.08f));
                K.Visual(PrimitiveType.Cylinder, b.transform, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.15f, 0.02f, 0.15f), K.darkMat);
                K.Visual(PrimitiveType.Cylinder, b.transform, new Vector3(0f, 0f, -0.02f), new Vector3(90f, 0f, 0f), new Vector3(0.11f, 0.025f, 0.11f), K.rustMat);
                Label(go.transform, labels[i], new Vector3(x, 1.12f, -0.05f), 0.0016f, 26, Pale);
            }
            var lamps = new List<Object>();
            for (int i = 0; i < order.Length; i++)
                lamps.Add(Lamp(go.transform, new Vector3((i - (order.Length - 1) * 0.5f) * 0.14f, 1.56f, -0.05f)));
            Finish(panel, go, solvedMessage, "Puzzle/BreakerFlip");
            Phase6GameLoopBuilder.Set(panel, ("lampOn", K.greenGlow), ("lampOff", K.redGlow));
            Phase6GameLoopBuilder.SetArray(panel, "lamps", lamps.ToArray());
            SetInts(panel, "order", order);
            return panel;
        }

        // ============================================================================ memory

        internal static MemoryPanel Memory(string name, Transform parent, Vector3 wall, float yaw, string header, int[] rounds, string solvedMessage)
        {
            GameObject go = Base(name, parent, wall, yaw, new Vector3(0f, 1.42f, 0f), new Vector2(1.3f, 0.95f), header);
            var panel = go.AddComponent<MemoryPanel>();
            Material[] lit =
            {
                K.Glow("Puzzle_PadRed", new Color(3.2f, 0.25f, 0.15f)), K.Glow("Puzzle_PadAmber", new Color(3f, 1.7f, 0.2f)),
                K.Glow("Puzzle_PadGreen", new Color(0.3f, 2.8f, 0.6f)), K.Glow("Puzzle_PadBlue", new Color(0.3f, 0.9f, 3.4f)),
            };
            var pads = new List<Object>();
            for (int i = 0; i < 4; i++)
            {
                GameObject b = Button(go.transform, panel, i, "Press pad " + (i + 1), new Vector3((i - 1.5f) * 0.28f, 1.44f, -0.07f), new Vector3(0.24f, 0.24f, 0.08f));
                K.Visual(PrimitiveType.Cube, b.transform, new Vector3(0f, 0f, 0.01f), Vector3.zero, new Vector3(0.25f, 0.25f, 0.03f), K.darkMat);
                pads.Add(K.Visual(PrimitiveType.Cube, b.transform, new Vector3(0f, 0f, -0.02f), Vector3.zero, new Vector3(0.21f, 0.21f, 0.03f), K.deadLamp).GetComponent<Renderer>());
                Label(go.transform, (i + 1).ToString(), new Vector3((i - 1.5f) * 0.28f, 1.27f, -0.05f), 0.0016f, 26, Pale);
            }
            GameObject start = Button(go.transform, panel, -1, "Start the pattern", new Vector3(0f, 1.1f, -0.07f), new Vector3(0.3f, 0.13f, 0.08f));
            K.Visual(PrimitiveType.Cube, start.transform, Vector3.zero, Vector3.zero, new Vector3(0.28f, 0.11f, 0.05f), K.amberGlow);
            Label(go.transform, "START", new Vector3(0f, 1.1f, -0.105f), 0.0016f, 28, Color.black);
            var lamps = new List<Object>();
            for (int i = 0; i < rounds.Length; i++) lamps.Add(Lamp(go.transform, new Vector3((i - (rounds.Length - 1) * 0.5f) * 0.14f, 1.66f, -0.05f)));
            Finish(panel, go, solvedMessage, "Puzzle/DialClick");
            Phase6GameLoopBuilder.Set(panel, ("padDark", K.deadLamp), ("lampOn", K.greenGlow), ("lampOff", K.redGlow));
            Phase6GameLoopBuilder.SetArray(panel, "pads", pads.ToArray());
            Phase6GameLoopBuilder.SetArray(panel, "padLit", lit.Cast<Object>().ToArray());
            Phase6GameLoopBuilder.SetArray(panel, "roundLamps", lamps.ToArray());
            SetInts(panel, "rounds", rounds);
            return panel;
        }

        // ============================================================================ dial lock

        internal static DialLock Dials(string name, Transform parent, Vector3 wall, float yaw, string header, string code, Door door)
        {
            GameObject go = Base(name, parent, wall, yaw, new Vector3(0f, 1.4f, 0f), new Vector2(code.Length * 0.18f + 0.12f, 0.56f), header);
            var dialLock = go.AddComponent<DialLock>();
            var digits = new List<Object>();
            for (int i = 0; i < code.Length; i++)
            {
                float x = (i - (code.Length - 1) * 0.5f) * 0.18f;
                var knobGo = new GameObject("Dial_" + (i + 1));
                knobGo.transform.SetParent(go.transform, false);
                knobGo.transform.localPosition = new Vector3(x, 1.28f, -0.07f);
                knobGo.AddComponent<BoxCollider>().size = new Vector3(0.14f, 0.14f, 0.08f);
                Transform knob = new GameObject("Knob").transform;
                knob.SetParent(knobGo.transform, false);
                K.Visual(PrimitiveType.Cylinder, knob, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.1f, 0.025f, 0.1f), K.rustMat);
                K.Visual(PrimitiveType.Cube, knob, new Vector3(0f, 0.032f, -0.03f), Vector3.zero, new Vector3(0.012f, 0.035f, 0.01f), K.amberGlow);
                Phase6GameLoopBuilder.Set(knobGo.AddComponent<DialKnob>(), ("dialLock", dialLock), ("index", i), ("knob", knob), ("prompt", "Turn dial " + (i + 1)));
                digits.Add(Label(go.transform, "0", new Vector3(x, 1.45f, -0.05f), 0.0022f, 60, Pale));
            }
            Phase6GameLoopBuilder.Set(dialLock, ("code", code), ("door", door), ("audioSource", K.Audio3D(go, 10f)),
                ("clickClip", SoundBuilder.Load("Puzzle/DialClick")), ("solvedClip", SoundBuilder.Load("Puzzle/DialOpen")));
            Phase6GameLoopBuilder.SetArray(dialLock, "digitLabels", digits.ToArray());
            return dialLock;
        }

        // ============================================================================ shared

        internal static UnityEvent Solved(Component panel) => Phase6GameLoopBuilder.GetEvent(panel, "onSolved");

        internal static GameObject Base(string name, Transform parent, Vector3 wall, float yaw, Vector3 centre, Vector2 size, string header)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(wall, Quaternion.Euler(0f, yaw, 0f));
            K.Visual(PrimitiveType.Cube, go.transform, centre + new Vector3(0f, 0f, -0.02f), Vector3.zero, new Vector3(size.x + 0.06f, size.y + 0.06f, 0.03f), K.rustMat);
            K.Visual(PrimitiveType.Cube, go.transform, centre + new Vector3(0f, 0f, -0.03f), Vector3.zero, new Vector3(size.x, size.y, 0.03f), Plate);
            Label(go.transform, header, centre + new Vector3(0f, size.y * 0.5f - 0.055f, -0.05f), 0.0019f, 24, Amber);
            // A small work light, so the panel can be read in the dark and is easy to find.
            Light glow = K.Lamp("PanelLight", go.transform, go.transform.TransformPoint(centre + new Vector3(0f, size.y * 0.5f + 0.2f, -0.45f)),
                new Color(1f, 0.85f, 0.6f), 0.5f, 2f, false, false, false);
            glow.name = "PanelLight";
            return go;
        }

        internal static void Finish(PuzzlePanel panel, GameObject go, string solvedMessage, string pressClip)
        {
            Phase6GameLoopBuilder.Set(panel, ("audioSource", K.Audio3D(go, 16f)), ("solvedMessage", solvedMessage),
                ("pressClip", SoundBuilder.Load(pressClip)), ("wrongClip", SoundBuilder.Load("Puzzle/Missing")),
                ("solvedClip", SoundBuilder.Load("Puzzle/Solved")));
        }

        internal static GameObject Button(Transform parent, PuzzlePanel panel, int index, string prompt, Vector3 local, Vector3 size)
        {
            var b = new GameObject("Button_" + (index < 0 ? "Start" : (index + 1).ToString()));
            b.transform.SetParent(parent, false);
            b.transform.localPosition = local;
            b.AddComponent<BoxCollider>().size = size;
            Phase6GameLoopBuilder.Set(b.AddComponent<PuzzleButton>(), ("panel", panel), ("index", index), ("prompt", prompt));
            return b;
        }

        internal static Renderer Lamp(Transform parent, Vector3 local) =>
            K.Visual(PrimitiveType.Cube, parent, local, Vector3.zero, new Vector3(0.07f, 0.07f, 0.02f), K.redGlow).GetComponent<Renderer>();

        internal static Text Label(Transform parent, string text, Vector3 local, float scale, int size, Color color)
        {
            Text t = K.WorldText("Label", parent, Vector3.zero, Quaternion.identity, scale, size, color);
            Transform canvas = t.transform.parent; // place the canvas, not the text inside it
            canvas.localPosition = local;
            canvas.localRotation = Quaternion.identity;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.text = text;
            return t;
        }

        internal static void SetInts(Object target, string field, int[] values)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).intValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
