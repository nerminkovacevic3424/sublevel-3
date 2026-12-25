using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HorrorGame.Core
{
    /// <summary>
    /// Loading screen + shader warm-up. Load(scene) fades to a painting (Resources/Loading) with a
    /// progress bar and a survival tip, loads the scene in the background, then - still behind the
    /// screen - shows every material in the new scene to the camera for a few frames so the
    /// GPU compiles its shaders now instead of stuttering (or showing placeholder colours)
    /// the first time you see each object. Then fades back in.
    /// The overlay builds itself in code and survives scene changes; nothing to set up.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class SceneLoader : MonoBehaviour
    {
        private const float FadeTime = 0.35f;
        private const float MinShowTime = 2.6f;
        private const int WarmupFrames = 3;

        private static readonly string[] Tips =
        {
            "Gunshots carry. Every monster on the floor will hear them.",
            "Crouch-walking is almost silent. Running is not.",
            "Your flashlight battery drains faster than you think. Turn it off in lit rooms.",
            "Stalkers lose interest if you break line of sight and stay still.",
            "Brutes are slow to turn. Get behind them.",
            "Crawlers die fast but come in groups. The shotgun is your friend.",
            "Read every note. The codes are never written on the door.",
            "Medkits take time to apply. Find a corner first.",
            "Doors slow monsters down - but only for a moment.",
            "Checkpoints save automatically. Look for the green lamp.",
            "The fire axe never runs out of ammo.",
            "A flare lights the room and burns whatever it hits.",
            "You hear the Warden's keys before you see him. Get into a locker, and hold still.",
            "He opens lockers. Not all of them.",
            "Goggles show you the dark without showing you to the dark.",
            "They were miners, policemen, soldiers. Some still wear the badge.",
            "The one with the pickaxe has a longer reach than you think.",
            "A helmet lamp in the dark is not a rescue party.",
            "Don't fight the Warden. Slam a door and run.",
            "You can run further than you think. Not further than he can.",
        };

        /// <summary>The paintings, by file name in Resources/Loading. A new game always opens with the forest.</summary>
        private static readonly string[] Paintings = { "Load_Miner", "Load_Soldier", "Load_Crawler", "Load_Howler", "Load_Core", "Load_Forest" };
        private const string FirstPainting = "Load_Forest";
        private const float ZoomPerSecond = 0.006f;

        private static SceneLoader instance;
        private static int lastPainting = -1;
        private RawImage painting;
        private AspectRatioFitter paintingFit;
        private float zoom;
        private CanvasGroup group;
        private Image bar;
        private Text tip;
        private Text status;
        private bool busy;

        public static bool IsLoading => instance != null && instance.busy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { instance = null; lastPainting = -1; }

        /// <summary>Load a scene by name behind the loading screen.</summary>
        public static void Load(string scene)
        {
            if (instance == null) Create();
            if (instance.busy) return;
            instance.StartCoroutine(instance.LoadRoutine(scene));
        }

        /// <summary>Warm up the shaders of the scene that is already open (first scene of the game).</summary>
        public static void WarmUpCurrent()
        {
            if (instance == null) Create();
            if (instance.busy) return;
            instance.StartCoroutine(instance.WarmUpOnly());
        }

        /// <summary>Another painting than last time. Only the one on screen is kept in memory.</summary>
        private void ShowPainting()
        {
            int pick = HorrorGame.Story.IntroSequence.Requested ? System.Array.IndexOf(Paintings, FirstPainting) : Random.Range(0, Paintings.Length);
            if (pick == lastPainting) pick = (pick + 1) % Paintings.Length;
            lastPainting = pick;
            var texture = Resources.Load<Texture2D>("Loading/" + Paintings[pick]);
            painting.texture = texture;
            painting.enabled = texture != null;
            if (texture != null) paintingFit.aspectRatio = texture.width / (float)texture.height;
            zoom = 1f;
        }

        private void HidePainting()
        {
            var texture = painting.texture;
            painting.texture = null;
            painting.enabled = false;
            if (texture != null) Resources.UnloadAsset(texture);
        }

        /// <summary>The camera creeps closer while you wait.</summary>
        private void Update()
        {
            if (!painting.enabled) return;
            zoom = Mathf.Min(zoom + ZoomPerSecond * Mathf.Min(Time.unscaledDeltaTime, 0.05f), 1.15f);
            painting.rectTransform.localScale = new Vector3(zoom, zoom, 1f);
        }

        private IEnumerator LoadRoutine(string scene)
        {
            busy = true;
            ShowPainting();
            float shownAt = Time.unscaledTime;
            tip.text = Tips[Random.Range(0, Tips.Length)];
            status.text = "LOADING";
            bar.fillAmount = 0f;
            yield return Fade(1f);
            AudioListener.pause = true;

            AsyncOperation op = SceneManager.LoadSceneAsync(scene);
            if (op == null) { yield return Fade(0f); HidePainting(); busy = false; AudioListener.pause = false; yield break; }
            op.allowSceneActivation = false;
            while (op.progress < 0.9f)
            {
                bar.fillAmount = Mathf.MoveTowards(bar.fillAmount, op.progress / 0.9f * 0.7f, Time.unscaledDeltaTime * 2f);
                yield return null;
            }
            op.allowSceneActivation = true;
            while (!op.isDone) yield return null;
            bar.fillAmount = 0.75f;

            status.text = "PREPARING";
            yield return WarmUp(0.75f);
            while (Time.unscaledTime - shownAt < MinShowTime)
            {
                bar.fillAmount = Mathf.MoveTowards(bar.fillAmount, 1f, Time.unscaledDeltaTime * 2f);
                yield return null;
            }
            bar.fillAmount = 1f;
            AudioListener.pause = false;
            yield return Fade(0f);
            HidePainting();
            busy = false;
        }

        private IEnumerator WarmUpOnly()
        {
            busy = true;
            ShowPainting();
            tip.text = Tips[Random.Range(0, Tips.Length)];
            status.text = "PREPARING";
            group.alpha = 1f;
            group.blocksRaycasts = true;
            yield return WarmUp(0f);
            yield return Fade(0f);
            HidePainting();
            busy = false;
        }

        /// <summary>
        /// Puts a tiny quad with each distinct material in front of the main camera for a few
        /// frames (the overlay hides them), so every shader variant the scene's lighting needs
        /// gets compiled and uploaded now.
        /// </summary>
        private IEnumerator WarmUp(float barFrom)
        {
            yield return null; // let Awake/Start of the new scene run
            Camera cam = Camera.main;
            if (cam == null) yield break;

            var materials = new HashSet<Material>();
            foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                foreach (Material m in r.sharedMaterials)
                    if (m != null) materials.Add(m);
            }

            var holder = new GameObject("ShaderWarmup").transform;
            holder.SetParent(cam.transform, false);
            holder.localPosition = new Vector3(0f, 0f, Mathf.Max(cam.nearClipPlane * 4f, 0.3f));
            Mesh quad = BuildQuad();
            int i = 0, columns = Mathf.CeilToInt(Mathf.Sqrt(Mathf.Max(materials.Count, 1)));
            float cell = 0.2f / columns;
            foreach (Material m in materials)
            {
                var go = new GameObject("W");
                go.transform.SetParent(holder, false);
                go.transform.localPosition = new Vector3((i % columns - columns * 0.5f) * cell, (i / columns - columns * 0.5f) * cell, 0f);
                go.transform.localScale = Vector3.one * cell * 0.9f;
                go.AddComponent<MeshFilter>().sharedMesh = quad;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = m;
                mr.shadowCastingMode = ShadowCastingMode.On;
                i++;
            }
            for (int f = 0; f < WarmupFrames; f++)
            {
                bar.fillAmount = Mathf.Lerp(barFrom, 0.95f, (f + 1f) / WarmupFrames);
                yield return null;
            }
            Destroy(holder.gameObject);
            Destroy(quad);
        }

        private static Mesh BuildQuad()
        {
            var mesh = new Mesh { name = "WarmupQuad" };
            mesh.SetVertices(new List<Vector3> { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) });
            mesh.SetUVs(0, new List<Vector2> { Vector2.zero, Vector2.right, Vector2.up, Vector2.one });
            mesh.SetNormals(new List<Vector3> { Vector3.back, Vector3.back, Vector3.back, Vector3.back });
            mesh.SetTriangles(new[] { 0, 2, 1, 2, 3, 1 }, 0);
            mesh.RecalculateTangents();
            return mesh;
        }

        private IEnumerator Fade(float target)
        {
            group.blocksRaycasts = true;
            float start = group.alpha;
            for (float t = 0f; t < FadeTime; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(start, target, t / FadeTime);
                yield return null;
            }
            group.alpha = target;
            group.blocksRaycasts = target > 0.5f;
        }

        // ------------------------------------------------------------------ overlay

        private static void Create()
        {
            var go = new GameObject("LoadingScreen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            DontDestroyOnLoad(go);
            go.layer = 5;
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            instance = go.AddComponent<SceneLoader>();
            instance.group = go.GetComponent<CanvasGroup>();
            instance.group.alpha = 0f;
            instance.group.blocksRaycasts = false;
            go.AddComponent<GraphicRaycaster>();

            Font font = Resources.Load<Font>("Fonts/Loading");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Image bg = NewImage("Background", go.transform, new Color(0.012f, 0.011f, 0.012f, 1f));
            Stretch(bg.rectTransform, Vector2.zero, Vector2.one);
            var art = new GameObject("Painting", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            art.transform.SetParent(go.transform, false);
            instance.painting = art.GetComponent<RawImage>();
            instance.painting.raycastTarget = false;
            instance.painting.enabled = false;
            instance.paintingFit = art.GetComponent<AspectRatioFitter>();
            instance.paintingFit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; // fills any screen shape
            // Dark at the foot and on the left, where the words are.
            Shade("ShadeFoot", go.transform, new Vector2(1f, 0.5f), true);
            Shade("ShadeLeft", go.transform, new Vector2(0.55f, 1f), false);

            Text title = NewText("Title", go.transform, font, 54, TextAnchor.LowerLeft, new Color(0.72f, 0.1f, 0.07f));
            Place(title.rectTransform, new Vector2(120f, 190f), new Vector2(1200f, 80f));
            title.text = "SUBLEVEL 3";
            instance.status = NewText("Status", go.transform, font, 20, TextAnchor.LowerLeft, new Color(0.75f, 0.72f, 0.66f));
            Place(instance.status.rectTransform, new Vector2(124f, 150f), new Vector2(600f, 30f));

            Image track = NewImage("BarTrack", go.transform, new Color(1f, 1f, 1f, 0.08f));
            Place(track.rectTransform, new Vector2(124f, 130f), new Vector2(560f, 4f));
            instance.bar = NewImage("Bar", track.transform, new Color(0.8f, 0.14f, 0.09f, 1f));
            Stretch(instance.bar.rectTransform, Vector2.zero, Vector2.one);
            instance.bar.type = Image.Type.Filled;
            instance.bar.fillMethod = Image.FillMethod.Horizontal;
            instance.bar.sprite = WhiteSprite();
            instance.bar.fillAmount = 0f;

            instance.tip = NewText("Tip", go.transform, font, 22, TextAnchor.UpperLeft, new Color(0.62f, 0.6f, 0.56f));
            Place(instance.tip.rectTransform, new Vector2(124f, 52f), new Vector2(1300f, 60f));
            instance.tip.fontStyle = FontStyle.Italic;
        }

        /// <summary>Black that fades out upwards, or to the right.</summary>
        private static void Shade(string name, Transform parent, Vector2 size, bool upwards)
        {
            const int Steps = 64;
            var ramp = new Texture2D(upwards ? 1 : Steps, upwards ? Steps : 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = name };
            var pixels = new Color[Steps];
            for (int i = 0; i < Steps; i++) pixels[i] = new Color(0f, 0f, 0f, 0.88f * Mathf.Pow(1f - i / (Steps - 1f), 1.5f));
            ramp.SetPixels(pixels);
            ramp.Apply(false, true);
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<RawImage>();
            image.texture = ramp;
            image.raycastTarget = false;
            Stretch(image.rectTransform, Vector2.zero, size);
        }

        private static Sprite whiteSprite;
        private static Sprite WhiteSprite()
        {
            if (whiteSprite != null) return whiteSprite;
            Texture2D tex = Texture2D.whiteTexture;
            whiteSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            return whiteSprite;
        }

        private static Image NewImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = true;
            return img;
        }

        private static Text NewText(string name, Transform parent, Font font, int size, TextAnchor anchor, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        private static void Stretch(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// <summary>Bottom-left anchored rect.</summary>
        private static void Place(RectTransform rt, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }
    }
}
