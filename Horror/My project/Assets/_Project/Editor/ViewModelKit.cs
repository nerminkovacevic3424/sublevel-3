using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Builds the first-person weapon models from primitives, with gloved hands and jacket
    /// sleeves holding them. Model space: +z forward (barrel), +y up, +x right; metres.
    /// Parts never cast shadows or have colliders. Hand/arm groups are named "Hand..."/"Arm..."
    /// so icon rendering can skip them.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ViewModelKit
    {
        public struct Spec
        {
            public Vector3 rest;        // model position in the camera
            public Vector3 muzzle;      // barrel tip in model space (guns)
            public float sightHeight;   // height of the sights above the model origin
            public float aimPull;       // how far the gun comes to the eye when aiming (0 = the default)
            public Vector3 euler;       // rest rotation: a slight inward yaw shows the side of the gun
        }

        private const string MatDir = "Assets/_Project/Materials/ViewModels";
        private static Material blued, steel, polymer, wood, brass, rubber, glove, sleeve, red, orange, tritium, darkHole, tape, rust, shellRed;

        private static void LoadMaterials()
        {
            blued = Lit("VM_Blued", new Color(0.3f, 0.31f, 0.33f), 0.65f, 0.58f);
            steel = Lit("VM_Steel", new Color(0.46f, 0.47f, 0.48f), 0.95f, 0.6f);
            polymer = Lit("VM_Polymer", new Color(0.2f, 0.2f, 0.21f), 0f, 0.42f);
            wood = Lit("VM_Wood", new Color(0.42f, 0.22f, 0.1f), 0f, 0.5f);
            brass = Lit("VM_Brass", new Color(0.82f, 0.6f, 0.25f), 1f, 0.72f);
            rubber = Lit("VM_Rubber", new Color(0.12f, 0.12f, 0.12f), 0f, 0.2f);
            glove = Lit("VM_Glove", new Color(0.16f, 0.14f, 0.12f), 0f, 0.35f);
            sleeve = Lit("VM_Sleeve", new Color(0.22f, 0.24f, 0.18f), 0f, 0.15f);
            red = Lit("VM_RedPaint", new Color(0.62f, 0.06f, 0.04f), 0.3f, 0.5f);
            orange = Lit("VM_Orange", new Color(0.95f, 0.38f, 0.05f), 0f, 0.45f);
            tape = Lit("VM_Tape", new Color(0.14f, 0.14f, 0.15f), 0f, 0.3f);
            rust = Lit("VM_Rust", new Color(0.4f, 0.22f, 0.13f), 0.5f, 0.3f);
            shellRed = Lit("VM_ShellRed", new Color(0.6f, 0.08f, 0.06f), 0f, 0.55f);
            darkHole = Lit("VM_Hole", new Color(0.01f, 0.01f, 0.01f), 0f, 0f);
            tritium = Glow("VM_Tritium", new Color(0.5f, 3f, 0.7f));
        }

        /// <summary>Replaces the model's parts (keeps its Muzzle) and returns where things go.</summary>
        public static Spec Build(string weapon, Transform model)
        {
            if (blued == null) LoadMaterials();
            if (WeaponArt.Has(weapon) && WeaponArt.Has("Arms")) return WeaponArt.Build(weapon, model);
            // No downloaded model: simple shapes.
            for (int i = model.childCount - 1; i >= 0; i--)
                if (model.GetChild(i).name != "Muzzle") Object.DestroyImmediate(model.GetChild(i).gameObject);
            model.localRotation = Quaternion.identity;
            switch (weapon)
            {
                case "Pistol": return Pistol(model);
                case "Shotgun": return Shotgun(model);
                case "Revolver": return Revolver(model);
                case "SMG": return Smg(model);
                case "FlareGun": return FlareGun(model);
                case "Pipe": return Pipe(model);
                case "FireAxe": return Axe(model);
                default: Debug.LogWarning("[ViewModelKit] No model for " + weapon); return new Spec { rest = model.localPosition };
            }
        }

        // ============================================================================ guns

        private static Spec Pistol(Transform m)
        {
            Transform g = Group("Gun", m);
            C(g, new Vector3(0f, 0.03f, 0.02f), new Vector3(0.026f, 0.03f, 0.185f), blued);           // slide
            for (int i = 0; i < 5; i++) C(g, new Vector3(0f, 0.03f, -0.065f + i * 0.006f), new Vector3(0.0275f, 0.026f, 0.0025f), polymer);
            C(g, new Vector3(0.0125f, 0.04f, 0.035f), new Vector3(0.003f, 0.01f, 0.032f), darkHole);    // ejection port
            C(g, new Vector3(0f, 0.006f, 0.015f), new Vector3(0.024f, 0.022f, 0.17f), polymer);       // frame
            C(g, new Vector3(0f, -0.008f, 0.075f), new Vector3(0.021f, 0.008f, 0.05f), polymer);      // rail
            Cyl(g, new Vector3(0f, 0.03f, 0.113f), new Vector3(90f, 0f, 0f), new Vector3(0.013f, 0.003f, 0.013f), steel);
            Cyl(g, new Vector3(0f, 0.03f, 0.1155f), new Vector3(90f, 0f, 0f), new Vector3(0.008f, 0.0015f, 0.008f), darkHole);
            TriggerGuard(g, new Vector3(0f, -0.006f, 0.02f), polymer);
            C(g, new Vector3(0f, -0.05f, -0.052f), new Vector3(0.026f, 0.1f, 0.043f), polymer, new Vector3(16f, 0f, 0f)); // grip
            C(g, new Vector3(0f, -0.1f, -0.067f), new Vector3(0.028f, 0.009f, 0.046f), polymer, new Vector3(16f, 0f, 0f)); // baseplate
            Sights(g, 0.045f, 0.105f, -0.065f);
            RightHand(m, new Vector3(0f, -0.048f, -0.052f), 16f);
            LeftSupport(m, new Vector3(-0.024f, -0.06f, -0.035f));
            return new Spec { rest = new Vector3(0.12f, -0.12f, 0.34f), muzzle = new Vector3(0f, 0.03f, 0.118f), sightHeight = 0.05f, euler = new Vector3(0f, -5f, 0f) };
        }

        private static Spec Revolver(Transform m)
        {
            Transform g = Group("Gun", m);
            Cyl(g, new Vector3(0f, 0.03f, 0.09f), new Vector3(90f, 0f, 0f), new Vector3(0.017f, 0.075f, 0.017f), steel);   // barrel
            C(g, new Vector3(0f, 0.016f, 0.09f), new Vector3(0.014f, 0.014f, 0.135f), steel);                              // underlug
            Cyl(g, new Vector3(0f, 0.03f, 0.166f), new Vector3(90f, 0f, 0f), new Vector3(0.009f, 0.0015f, 0.009f), darkHole);
            Transform cyl = Group("Cylinder", g);
            cyl.localPosition = new Vector3(0f, 0.02f, -0.012f);
            Cyl(cyl, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.04f, 0.022f, 0.04f), steel);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                Cyl(cyl, new Vector3(Mathf.Cos(a) * 0.0205f, Mathf.Sin(a) * 0.0205f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.007f, 0.0225f, 0.007f), darkHole);
            }
            C(g, new Vector3(0f, 0.02f, -0.015f), new Vector3(0.022f, 0.05f, 0.078f), steel);             // frame
            C(g, new Vector3(0f, 0.042f, -0.012f), new Vector3(0.018f, 0.008f, 0.085f), steel);           // top strap
            C(g, new Vector3(0f, 0.042f, -0.062f), new Vector3(0.008f, 0.02f, 0.012f), blued, new Vector3(-30f, 0f, 0f)); // hammer
            TriggerGuard(g, new Vector3(0f, -0.01f, -0.02f), steel);
            C(g, new Vector3(0f, -0.034f, -0.062f), new Vector3(0.027f, 0.085f, 0.04f), wood, new Vector3(20f, 0f, 0f)); // grip
            C(g, new Vector3(0f, 0.044f, 0.16f), new Vector3(0.004f, 0.012f, 0.012f), steel);
            C(g, new Vector3(0f, 0.051f, 0.157f), new Vector3(0.0042f, 0.004f, 0.006f), orange);           // front insert
            RightHand(m, new Vector3(0f, -0.034f, -0.062f), 20f);
            LeftSupport(m, new Vector3(-0.024f, -0.045f, -0.045f));
            return new Spec { rest = new Vector3(0.12f, -0.12f, 0.34f), muzzle = new Vector3(0f, 0.03f, 0.168f), sightHeight = 0.05f, euler = new Vector3(0f, -5f, 0f) };
        }

        private static Spec FlareGun(Transform m)
        {
            Transform g = Group("Gun", m);
            Cyl(g, new Vector3(0f, 0.03f, 0.07f), new Vector3(90f, 0f, 0f), new Vector3(0.028f, 0.08f, 0.028f), orange);
            Cyl(g, new Vector3(0f, 0.03f, 0.151f), new Vector3(90f, 0f, 0f), new Vector3(0.021f, 0.002f, 0.021f), darkHole);
            Cyl(g, new Vector3(0f, 0.03f, 0.0f), new Vector3(90f, 0f, 0f), new Vector3(0.031f, 0.006f, 0.031f), orange); // hinge ring
            C(g, new Vector3(0f, 0.022f, -0.035f), new Vector3(0.03f, 0.048f, 0.07f), orange);
            C(g, new Vector3(0f, 0.052f, -0.068f), new Vector3(0.01f, 0.02f, 0.014f), steel, new Vector3(-25f, 0f, 0f)); // hammer
            TriggerGuard(g, new Vector3(0f, -0.006f, -0.03f), orange);
            C(g, new Vector3(0f, -0.034f, -0.064f), new Vector3(0.03f, 0.09f, 0.044f), orange, new Vector3(18f, 0f, 0f));
            C(g, new Vector3(0f, -0.034f, -0.064f), new Vector3(0.032f, 0.065f, 0.034f), polymer, new Vector3(18f, 0f, 0f)); // grip panels
            C(g, new Vector3(0f, 0.06f, 0.1f), new Vector3(0.005f, 0.012f, 0.01f), orange);
            RightHand(m, new Vector3(0f, -0.034f, -0.064f), 18f);
            LeftSupport(m, new Vector3(-0.026f, -0.045f, -0.048f));
            return new Spec { rest = new Vector3(0.12f, -0.12f, 0.34f), muzzle = new Vector3(0f, 0.03f, 0.155f), sightHeight = 0.06f, euler = new Vector3(0f, -5f, 0f) };
        }

        private static Spec Shotgun(Transform m)
        {
            Transform g = Group("Gun", m);
            Cyl(g, new Vector3(0f, 0.032f, 0.2f), new Vector3(90f, 0f, 0f), new Vector3(0.023f, 0.26f, 0.023f), blued);    // barrel
            Cyl(g, new Vector3(0f, 0.032f, 0.461f), new Vector3(90f, 0f, 0f), new Vector3(0.016f, 0.002f, 0.016f), darkHole);
            Cyl(g, new Vector3(0f, 0.006f, 0.18f), new Vector3(90f, 0f, 0f), new Vector3(0.02f, 0.21f, 0.02f), steel);      // mag tube
            Transform pump = Group("Pump", g);
            pump.localPosition = new Vector3(0f, 0.006f, 0.16f);
            Cyl(pump, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.036f, 0.075f, 0.036f), wood);
            for (int i = 0; i < 5; i++) Cyl(pump, new Vector3(0f, 0f, -0.06f + i * 0.03f), new Vector3(90f, 0f, 0f), new Vector3(0.0375f, 0.004f, 0.0375f), polymer);
            C(g, new Vector3(0f, 0.022f, -0.075f), new Vector3(0.042f, 0.062f, 0.17f), blued);               // receiver
            C(g, new Vector3(0.0215f, 0.03f, -0.06f), new Vector3(0.002f, 0.018f, 0.06f), darkHole);           // port
            TriggerGuard(g, new Vector3(0f, -0.012f, -0.1f), blued);
            C(g, new Vector3(0f, -0.038f, -0.18f), new Vector3(0.036f, 0.075f, 0.06f), wood, new Vector3(25f, 0f, 0f));  // wrist
            C(g, new Vector3(0f, -0.03f, -0.31f), new Vector3(0.04f, 0.08f, 0.26f), wood, new Vector3(-6f, 0f, 0f));    // stock
            C(g, new Vector3(0f, -0.045f, -0.44f), new Vector3(0.043f, 0.095f, 0.016f), rubber, new Vector3(-6f, 0f, 0f));
            Sph(g, new Vector3(0f, 0.058f, 0.455f), 0.007f, brass);
            for (int i = 0; i < 4; i++) // side saddle shells
            {
                Vector3 p = new Vector3(0.026f, 0.022f, -0.04f - i * 0.026f);
                Cyl(g, p, Vector3.zero, new Vector3(0.019f, 0.022f, 0.019f), shellRed);
                Cyl(g, p + new Vector3(0f, -0.025f, 0f), Vector3.zero, new Vector3(0.02f, 0.006f, 0.02f), brass);
            }
            RightHand(m, new Vector3(0f, -0.038f, -0.18f), 25f);
            LeftForegrip(m, new Vector3(0f, -0.012f, 0.16f));
            return new Spec { rest = new Vector3(0.14f, -0.14f, 0.34f), muzzle = new Vector3(0f, 0.032f, 0.47f), sightHeight = 0.062f, euler = new Vector3(0f, -3f, 0f) };
        }

        private static Spec Smg(Transform m)
        {
            Transform g = Group("Gun", m);
            C(g, new Vector3(0f, 0.022f, 0f), new Vector3(0.04f, 0.058f, 0.22f), blued);                 // receiver
            C(g, new Vector3(0f, 0.055f, 0f), new Vector3(0.018f, 0.008f, 0.19f), steel);                // top rail
            for (int i = 0; i < 9; i++) C(g, new Vector3(0f, 0.06f, -0.08f + i * 0.02f), new Vector3(0.02f, 0.003f, 0.006f), blued);
            Cyl(g, new Vector3(0f, 0.025f, 0.165f), new Vector3(90f, 0f, 0f), new Vector3(0.028f, 0.065f, 0.028f), blued); // shroud
            for (int i = 0; i < 4; i++) C(g, new Vector3(0.0141f, 0.025f, 0.125f + i * 0.025f), new Vector3(0.002f, 0.008f, 0.012f), darkHole);
            Cyl(g, new Vector3(0f, 0.025f, 0.24f), new Vector3(90f, 0f, 0f), new Vector3(0.016f, 0.012f, 0.016f), steel);
            Cyl(g, new Vector3(0f, 0.025f, 0.2525f), new Vector3(90f, 0f, 0f), new Vector3(0.01f, 0.001f, 0.01f), darkHole);
            C(g, new Vector3(0f, -0.065f, 0.035f), new Vector3(0.022f, 0.12f, 0.034f), blued, new Vector3(10f, 0f, 0f));   // magazine
            C(g, new Vector3(0f, -0.125f, 0.024f), new Vector3(0.025f, 0.008f, 0.04f), blued, new Vector3(10f, 0f, 0f));
            C(g, new Vector3(0f, -0.048f, -0.075f), new Vector3(0.028f, 0.09f, 0.04f), polymer, new Vector3(18f, 0f, 0f));  // grip
            TriggerGuard(g, new Vector3(0f, -0.006f, -0.035f), polymer);
            C(g, new Vector3(0f, -0.035f, 0.14f), new Vector3(0.022f, 0.06f, 0.026f), polymer);                             // foregrip
            C(g, new Vector3(0.026f, 0.004f, -0.14f), new Vector3(0.007f, 0.012f, 0.2f), steel);                           // folded stock
            C(g, new Vector3(-0.026f, 0.004f, -0.14f), new Vector3(0.007f, 0.012f, 0.2f), steel);
            Cyl(g, new Vector3(0f, 0.07f, -0.085f), new Vector3(90f, 0f, 0f), new Vector3(0.016f, 0.004f, 0.016f), blued);   // rear aperture
            C(g, new Vector3(0f, 0.068f, 0.155f), new Vector3(0.004f, 0.022f, 0.004f), blued);                              // front post
            Sph(g, new Vector3(0f, 0.08f, 0.153f), 0.0035f, tritium);
            RightHand(m, new Vector3(0f, -0.048f, -0.075f), 18f);
            LeftVertical(m, new Vector3(0f, -0.04f, 0.14f));
            return new Spec { rest = new Vector3(0.13f, -0.13f, 0.34f), muzzle = new Vector3(0f, 0.025f, 0.255f), sightHeight = 0.07f, euler = new Vector3(0f, -4f, 0f) };
        }

        // ============================================================================ melee

        private static Spec Pipe(Transform m)
        {
            Transform g = Group("Weapon", m);
            g.localRotation = Quaternion.Euler(55f, 0f, 0f);
            Cyl(g, new Vector3(0f, 0.12f, 0f), Vector3.zero, new Vector3(0.032f, 0.28f, 0.032f), rust);
            Cyl(g, new Vector3(0f, 0.41f, 0f), Vector3.zero, new Vector3(0.05f, 0.03f, 0.05f), rust);      // coupling
            Cyl(g, new Vector3(0f, 0.44f, 0f), Vector3.zero, new Vector3(0.036f, 0.012f, 0.036f), steel);
            Cyl(g, new Vector3(0f, -0.1f, 0f), Vector3.zero, new Vector3(0.037f, 0.07f, 0.037f), tape);    // taped grip
            Cyl(g, new Vector3(0f, -0.175f, 0f), Vector3.zero, new Vector3(0.04f, 0.006f, 0.04f), tape);
            RightHandAlong(m, g, new Vector3(0f, -0.1f, 0f));
            return new Spec { rest = new Vector3(0.2f, -0.2f, 0.34f) };
        }

        private static Spec Axe(Transform m)
        {
            Transform g = Group("Weapon", m);
            g.localRotation = Quaternion.Euler(55f, 0f, 0f);
            Cyl(g, new Vector3(0f, 0.1f, 0f), Vector3.zero, new Vector3(0.03f, 0.31f, 0.03f), wood);       // handle
            Cyl(g, new Vector3(0f, -0.12f, 0f), Vector3.zero, new Vector3(0.034f, 0.08f, 0.034f), tape);
            Transform head = Group("Head", g);
            head.localPosition = new Vector3(0f, 0.38f, 0f);
            C(head, new Vector3(-0.03f, 0f, 0f), new Vector3(0.14f, 0.075f, 0.022f), red);                // cheek
            C(head, new Vector3(-0.115f, 0f, 0f), new Vector3(0.05f, 0.12f, 0.02f), red);                 // blade root
            C(head, new Vector3(-0.145f, 0f, 0f), new Vector3(0.016f, 0.135f, 0.012f), steel);            // sharpened edge
            C(head, new Vector3(0.07f, -0.01f, 0f), new Vector3(0.09f, 0.028f, 0.018f), red, new Vector3(0f, 0f, -12f)); // pick
            C(head, new Vector3(0.118f, -0.022f, 0f), new Vector3(0.02f, 0.016f, 0.012f), steel, new Vector3(0f, 0f, -12f));
            RightHandAlong(m, g, new Vector3(0f, -0.12f, 0f));
            return new Spec { rest = new Vector3(0.25f, -0.3f, 0.42f), euler = new Vector3(0f, -8f, -6f) };
        }

        // ============================================================================ hands

        /// <summary>A gloved right hand wrapped around a pistol grip (gripTilt degrees from vertical).</summary>
        private static void RightHand(Transform m, Vector3 grip, float gripTilt)
        {
            Transform h = Group("Hand_R", m);
            h.localPosition = grip;
            h.localRotation = Quaternion.Euler(gripTilt, 0f, 0f);
            C(h, new Vector3(0.024f, 0.005f, -0.006f), new Vector3(0.024f, 0.085f, 0.06f), glove);          // back of hand
            for (int i = 0; i < 4; i++) // fingers wrapped around the front of the grip
            {
                float y = 0.028f - i * 0.02f;
                C(h, new Vector3(0.004f, y, 0.029f), new Vector3(0.046f, 0.017f, 0.02f), glove);
                C(h, new Vector3(-0.019f, y, 0.016f), new Vector3(0.012f, 0.016f, 0.03f), glove);
            }
            Limb(h, new Vector3(-0.012f, 0.045f, 0.0f), new Vector3(-0.02f, 0.04f, 0.045f), 0.009f, glove);  // thumb
            Limb(h, new Vector3(0.02f, 0.035f, 0.022f), new Vector3(0.0f, 0.075f, 0.03f), 0.0085f, glove);   // index on frame
            Transform arm = Group("Arm_R", m);
            Vector3 wrist = grip + Quaternion.Euler(gripTilt, 0f, 0f) * new Vector3(0.02f, -0.045f, -0.025f);
            Limb(arm, wrist, wrist + new Vector3(0.025f, -0.05f, -0.06f), 0.026f, glove);                    // cuff
            Limb(arm, wrist + new Vector3(0.02f, -0.04f, -0.05f), wrist + new Vector3(0.15f, -0.24f, -0.42f), 0.04f, sleeve);
        }

        /// <summary>The left hand cupping the right (two-handed pistol grip).</summary>
        private static void LeftSupport(Transform m, Vector3 at)
        {
            Transform h = Group("Hand_L", m);
            h.localPosition = at;
            C(h, new Vector3(-0.01f, 0f, 0f), new Vector3(0.026f, 0.075f, 0.06f), glove, new Vector3(16f, 0f, 12f));
            for (int i = 0; i < 3; i++) C(h, new Vector3(0.016f, 0.012f - i * 0.02f, 0.022f), new Vector3(0.05f, 0.017f, 0.02f), glove, new Vector3(16f, 0f, 0f));
            Transform arm = Group("Arm_L", m);
            Limb(arm, at + new Vector3(-0.02f, -0.04f, -0.02f), at + new Vector3(-0.045f, -0.08f, -0.08f), 0.026f, glove);
            Limb(arm, at + new Vector3(-0.04f, -0.07f, -0.07f), at + new Vector3(-0.24f, -0.26f, -0.38f), 0.04f, sleeve);
        }

        /// <summary>The left hand under a pump or handguard, fingers curled up its side.</summary>
        private static void LeftForegrip(Transform m, Vector3 at)
        {
            Transform h = Group("Hand_L", m);
            h.localPosition = at;
            C(h, new Vector3(0f, -0.03f, 0f), new Vector3(0.06f, 0.022f, 0.085f), glove);                    // palm under
            for (int i = 0; i < 4; i++) C(h, new Vector3(0.03f, 0.0f, -0.03f + i * 0.02f), new Vector3(0.016f, 0.04f, 0.017f), glove);
            Limb(h, new Vector3(-0.03f, -0.015f, -0.02f), new Vector3(-0.03f, 0.015f, 0.03f), 0.009f, glove); // thumb
            Transform arm = Group("Arm_L", m);
            Limb(arm, at + new Vector3(-0.01f, -0.045f, -0.03f), at + new Vector3(-0.04f, -0.08f, -0.08f), 0.027f, glove);
            Limb(arm, at + new Vector3(-0.035f, -0.075f, -0.07f), at + new Vector3(-0.26f, -0.3f, -0.4f), 0.042f, sleeve);
        }

        /// <summary>The left hand around a vertical foregrip.</summary>
        private static void LeftVertical(Transform m, Vector3 at)
        {
            Transform h = Group("Hand_L", m);
            h.localPosition = at;
            C(h, new Vector3(-0.024f, 0f, -0.004f), new Vector3(0.024f, 0.07f, 0.055f), glove);
            for (int i = 0; i < 3; i++) C(h, new Vector3(-0.004f, 0.02f - i * 0.02f, 0.025f), new Vector3(0.046f, 0.017f, 0.02f), glove);
            Limb(h, new Vector3(0.014f, 0.035f, -0.005f), new Vector3(0.02f, 0.035f, 0.035f), 0.009f, glove);
            Transform arm = Group("Arm_L", m);
            Limb(arm, at + new Vector3(-0.02f, -0.04f, -0.02f), at + new Vector3(-0.05f, -0.08f, -0.07f), 0.026f, glove);
            Limb(arm, at + new Vector3(-0.045f, -0.07f, -0.06f), at + new Vector3(-0.26f, -0.3f, -0.42f), 0.04f, sleeve);
        }

        /// <summary>A right fist around a shaft (melee); the shaft runs along the group's local y.</summary>
        private static void RightHandAlong(Transform m, Transform shaft, Vector3 localOnShaft)
        {
            Transform h = Group("Hand_R", shaft);
            h.localPosition = localOnShaft;
            C(h, new Vector3(0.026f, 0f, 0f), new Vector3(0.026f, 0.085f, 0.058f), glove);
            for (int i = 0; i < 4; i++) C(h, new Vector3(0.004f, 0.03f - i * 0.02f, 0.028f), new Vector3(0.05f, 0.017f, 0.02f), glove);
            Limb(h, new Vector3(-0.015f, 0.04f, -0.01f), new Vector3(-0.025f, 0.045f, 0.03f), 0.009f, glove);
            Transform arm = Group("Arm_R", m);
            Vector3 wrist = m.InverseTransformPoint(h.TransformPoint(new Vector3(0.025f, -0.05f, -0.01f)));
            Limb(arm, wrist, wrist + new Vector3(0.02f, -0.04f, -0.06f), 0.027f, glove);
            Limb(arm, wrist + new Vector3(0.015f, -0.035f, -0.05f), wrist + new Vector3(0.15f, -0.26f, -0.42f), 0.042f, sleeve);
        }

        // ============================================================================ pieces

        private static void TriggerGuard(Transform g, Vector3 at, Material mat)
        {
            C(g, at + new Vector3(0f, -0.028f, 0f), new Vector3(0.02f, 0.005f, 0.048f), mat);
            C(g, at + new Vector3(0f, -0.014f, 0.023f), new Vector3(0.02f, 0.03f, 0.005f), mat, new Vector3(-12f, 0f, 0f));
            C(g, at + new Vector3(0f, -0.012f, 0.003f), new Vector3(0.005f, 0.02f, 0.006f), steel, new Vector3(12f, 0f, 0f)); // trigger
        }

        private static void Sights(Transform g, float top, float frontZ, float rearZ)
        {
            C(g, new Vector3(0f, top + 0.004f, frontZ), new Vector3(0.004f, 0.007f, 0.005f), polymer);
            Sph(g, new Vector3(0f, top + 0.006f, frontZ - 0.003f), 0.0028f, tritium);
            for (int s = -1; s <= 1; s += 2)
            {
                C(g, new Vector3(s * 0.008f, top + 0.004f, rearZ), new Vector3(0.007f, 0.008f, 0.006f), polymer);
                Sph(g, new Vector3(s * 0.008f, top + 0.006f, rearZ + 0.0035f), 0.0026f, tritium);
            }
        }

        private static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.gameObject.layer = parent.gameObject.layer;
            return t;
        }

        private static GameObject Make(PrimitiveType type, Transform parent, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
            return go;
        }

        private static void C(Transform p, Vector3 pos, Vector3 size, Material m, Vector3 euler = default) => Make(PrimitiveType.Cube, p, pos, euler, size, m);

        /// <summary>Cylinder: scale.x/z = diameter, scale.y = half its length (Unity's cylinder is 2 units tall).</summary>
        private static void Cyl(Transform p, Vector3 pos, Vector3 euler, Vector3 scale, Material m) => Make(PrimitiveType.Cylinder, p, pos, euler, scale, m);

        private static void Sph(Transform p, Vector3 pos, float diameter, Material m) => Make(PrimitiveType.Sphere, p, pos, Vector3.zero, Vector3.one * diameter, m);

        /// <summary>A capsule from a to b (both in the parent's space) with the given radius.</summary>
        private static void Limb(Transform p, Vector3 a, Vector3 b, float radius, Material m)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            GameObject go = Make(PrimitiveType.Capsule, p, (a + b) * 0.5f, Vector3.zero,
                new Vector3(radius * 2f, (len + radius * 2f) * 0.5f, radius * 2f), m);
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
        }

        private static Material Lit(string name, Color color, float metallic, float smoothness)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/_Project/Materials", "ViewModels");
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material Glow(string name, Color hdr)
        {
            Material mat = Lit(name, Color.black, 0f, 0.5f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", hdr);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Forget cached materials (the builder calls this once per run).</summary>
        public static void Reset() => blued = null;
    }
}
