using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CluckOfTheColosseum
{
    public static class SpectatorRoosterMeshBuilder
    {
        private struct RoosterPalette
        {
            public Color body;
            public Color accent;
            public Color tail;
        }

        private static readonly RoosterPalette[] Palettes =
        {
            // Cream Leghorn
            new RoosterPalette { body = new Color(0.93f, 0.90f, 0.82f), accent = new Color(0.84f, 0.78f, 0.66f), tail = new Color(0.28f, 0.30f, 0.32f) },
            // Warm Ginger / Rhode Island
            new RoosterPalette { body = new Color(0.76f, 0.36f, 0.18f), accent = new Color(0.60f, 0.24f, 0.12f), tail = new Color(0.22f, 0.18f, 0.16f) },
            // Golden Buff
            new RoosterPalette { body = new Color(0.88f, 0.68f, 0.30f), accent = new Color(0.76f, 0.52f, 0.18f), tail = new Color(0.55f, 0.34f, 0.14f) },
            // Slate Blue-Grey
            new RoosterPalette { body = new Color(0.46f, 0.50f, 0.56f), accent = new Color(0.34f, 0.38f, 0.44f), tail = new Color(0.22f, 0.24f, 0.28f) },
            // Cinnamon Brown
            new RoosterPalette { body = new Color(0.58f, 0.38f, 0.24f), accent = new Color(0.44f, 0.27f, 0.16f), tail = new Color(0.26f, 0.17f, 0.11f) },
            // Dusty Tan
            new RoosterPalette { body = new Color(0.80f, 0.70f, 0.54f), accent = new Color(0.66f, 0.54f, 0.38f), tail = new Color(0.42f, 0.34f, 0.24f) },
            // Rusty Mahogany
            new RoosterPalette { body = new Color(0.62f, 0.22f, 0.17f), accent = new Color(0.46f, 0.16f, 0.12f), tail = new Color(0.18f, 0.22f, 0.24f) },
            // Charcoal Speckle
            new RoosterPalette { body = new Color(0.32f, 0.31f, 0.34f), accent = new Color(0.52f, 0.50f, 0.48f), tail = new Color(0.18f, 0.19f, 0.22f) }
        };

        private static readonly Color[] RomanAccentColors =
        {
            new Color(0.74f, 0.14f, 0.14f), // Imperial Crimson
            new Color(0.88f, 0.68f, 0.18f), // Colosseum Gold
            new Color(0.16f, 0.54f, 0.56f), // Roman Teal
            new Color(0.48f, 0.20f, 0.58f)  // Tyrian Purple
        };

        private static Mesh bodyMesh;
        private static Mesh headMesh;
        private static Mesh combMesh;
        private static Mesh wattleMesh;
        private static Mesh upperBeakMesh;
        private static Mesh lowerBeakMesh;
        private static Mesh leftWingMesh;
        private static Mesh rightWingMesh;
        private static Mesh tailMesh;
        private static Mesh legMesh;
        private static Mesh eyeMesh;
        private static Mesh headbandMesh;
        private static Mesh flagPoleMesh;
        private static Mesh flagClothMesh;

        private static Material[] bodyMaterials;
        private static Material[] accentMaterials;
        private static Material[] tailMaterials;
        private static Material[] romanClothMaterials;
        private static Material combMaterial;
        private static Material beakMaterial;
        private static Material eyeWhiteMaterial;
        private static Material eyePupilMaterial;
        private static Material woodMaterial;

        public static void EnsureAssets()
        {
            if (bodyMesh == null) bodyMesh = CreatePlumpBodyMesh();
            if (headMesh == null) headMesh = CreateEllipsoidMesh(0.20f, 0.21f, 0.22f, 10, 8, new Vector3(0f, 0.12f, 0.03f));
            if (combMesh == null) combMesh = CreateCombMesh();
            if (wattleMesh == null) wattleMesh = CreateWattleMesh();
            if (upperBeakMesh == null) upperBeakMesh = CreateBeakHalfMesh(upper: true);
            if (lowerBeakMesh == null) lowerBeakMesh = CreateBeakHalfMesh(upper: false);
            if (leftWingMesh == null) leftWingMesh = CreateWingMesh(isLeft: true);
            if (rightWingMesh == null) rightWingMesh = CreateWingMesh(isLeft: false);
            if (tailMesh == null) tailMesh = CreateTailFanMesh();
            if (legMesh == null) legMesh = CreateLegMesh();
            if (eyeMesh == null) eyeMesh = CreateEllipsoidMesh(0.052f, 0.058f, 0.042f, 8, 6, Vector3.zero);
            if (headbandMesh == null) headbandMesh = CreateHeadbandMesh();
            if (flagPoleMesh == null) flagPoleMesh = CreateCylinderMesh(0.022f, 0.85f, 6, new Vector3(0f, 0.42f, 0f));
            if (flagClothMesh == null) flagClothMesh = CreateFlagClothMesh();

            if (bodyMaterials == null || bodyMaterials.Length != Palettes.Length || bodyMaterials[0] == null)
            {
                bodyMaterials = new Material[Palettes.Length];
                accentMaterials = new Material[Palettes.Length];
                tailMaterials = new Material[Palettes.Length];
                for (int i = 0; i < Palettes.Length; i++)
                {
                    bodyMaterials[i] = CreateLitMaterial($"SpectatorBody_{i}", Palettes[i].body, 0.02f, 0.25f);
                    accentMaterials[i] = CreateLitMaterial($"SpectatorAccent_{i}", Palettes[i].accent, 0.02f, 0.28f);
                    tailMaterials[i] = CreateLitMaterial($"SpectatorTail_{i}", Palettes[i].tail, 0.05f, 0.35f);
                }
            }

            if (romanClothMaterials == null || romanClothMaterials.Length != RomanAccentColors.Length || romanClothMaterials[0] == null)
            {
                romanClothMaterials = new Material[RomanAccentColors.Length];
                for (int i = 0; i < RomanAccentColors.Length; i++)
                {
                    romanClothMaterials[i] = CreateLitMaterial($"SpectatorCloth_{i}", RomanAccentColors[i], 0.05f, 0.25f);
                }
            }

            if (combMaterial == null) combMaterial = CreateLitMaterial("SpectatorComb", new Color(0.90f, 0.12f, 0.14f), 0.02f, 0.32f);
            if (beakMaterial == null) beakMaterial = CreateLitMaterial("SpectatorBeak", new Color(0.96f, 0.68f, 0.14f), 0.05f, 0.42f);
            if (eyeWhiteMaterial == null) eyeWhiteMaterial = CreateLitMaterial("SpectatorEyeWhite", new Color(0.98f, 0.98f, 0.95f), 0f, 0.6f);
            if (eyePupilMaterial == null) eyePupilMaterial = CreateLitMaterial("SpectatorEyePupil", new Color(0.06f, 0.06f, 0.08f), 0.1f, 0.85f);
            if (woodMaterial == null) woodMaterial = CreateLitMaterial("SpectatorWood", new Color(0.46f, 0.30f, 0.16f), 0f, 0.2f);
        }

        public static SpectatorRooster BuildSpectatorInstance(
            Transform parent,
            string objName,
            int paletteIndex,
            bool wearHeadband,
            bool holdFlag,
            int romanAccentIndex,
            bool castShadows)
        {
            EnsureAssets();

            int pIdx = Mathf.Abs(paletteIndex) % Palettes.Length;
            int rIdx = Mathf.Abs(romanAccentIndex) % RomanAccentColors.Length;
            ShadowCastingMode shadowMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;

            GameObject root = new GameObject(objName);
            root.transform.SetParent(parent, false);

            // Legs grounded at y = 0
            CreatePart(root.transform, "LeftLeg", legMesh, beakMaterial, new Vector3(-0.13f, 0f, 0.02f), Quaternion.identity, Vector3.one, shadowMode);
            CreatePart(root.transform, "RightLeg", legMesh, beakMaterial, new Vector3(0.13f, 0f, 0.02f), Quaternion.identity, Vector3.one, shadowMode);

            // Body pivot (squash, hop & bounce live here)
            GameObject bodyPivot = new GameObject("BodyPivot");
            bodyPivot.transform.SetParent(root.transform, false);
            bodyPivot.transform.localPosition = new Vector3(0f, 0.34f, 0f);

            CreatePart(bodyPivot.transform, "Body", bodyMesh, bodyMaterials[pIdx], Vector3.zero, Quaternion.identity, Vector3.one, shadowMode);

            // Tail pivot at rump
            GameObject tailPivot = new GameObject("TailPivot");
            tailPivot.transform.SetParent(bodyPivot.transform, false);
            tailPivot.transform.localPosition = new Vector3(0f, 0.30f, -0.30f);
            CreatePart(tailPivot.transform, "TailFan", tailMesh, tailMaterials[pIdx], Vector3.zero, Quaternion.identity, Vector3.one, shadowMode);

            // Articulated left & right wings
            GameObject leftWingPivot = new GameObject("LeftWingPivot");
            leftWingPivot.transform.SetParent(bodyPivot.transform, false);
            leftWingPivot.transform.localPosition = new Vector3(-0.31f, 0.34f, 0.02f);
            CreatePart(leftWingPivot.transform, "LeftWing", leftWingMesh, accentMaterials[pIdx], Vector3.zero, Quaternion.identity, Vector3.one, shadowMode);

            GameObject rightWingPivot = new GameObject("RightWingPivot");
            rightWingPivot.transform.SetParent(bodyPivot.transform, false);
            rightWingPivot.transform.localPosition = new Vector3(0.31f, 0.34f, 0.02f);
            CreatePart(rightWingPivot.transform, "RightWing", rightWingMesh, accentMaterials[pIdx], Vector3.zero, Quaternion.identity, Vector3.one, shadowMode);

            // Optional waving Roman mini-flag attached to right wing
            Transform flagPivot = null;
            if (holdFlag)
            {
                GameObject fp = new GameObject("FlagPivot");
                fp.transform.SetParent(rightWingPivot.transform, false);
                fp.transform.localPosition = new Vector3(0.16f, -0.05f, 0.12f);
                fp.transform.localRotation = Quaternion.Euler(14f, 0f, -18f);
                CreatePart(fp.transform, "FlagPole", flagPoleMesh, woodMaterial, Vector3.zero, Quaternion.identity, Vector3.one, ShadowCastingMode.Off);
                CreatePart(fp.transform, "FlagCloth", flagClothMesh, romanClothMaterials[rIdx], new Vector3(0f, 0.72f, 0f), Quaternion.identity, Vector3.one, ShadowCastingMode.Off);
                flagPivot = fp.transform;
            }

            // Articulated Head Pivot
            GameObject headPivot = new GameObject("HeadPivot");
            headPivot.transform.SetParent(bodyPivot.transform, false);
            headPivot.transform.localPosition = new Vector3(0f, 0.56f, 0.16f);

            CreatePart(headPivot.transform, "Head", headMesh, bodyMaterials[pIdx], Vector3.zero, Quaternion.identity, Vector3.one, shadowMode);
            CreatePart(headPivot.transform, "Comb", combMesh, combMaterial, new Vector3(0f, 0.28f, 0.03f), Quaternion.identity, Vector3.one, shadowMode);
            CreatePart(headPivot.transform, "Wattle", wattleMesh, combMaterial, new Vector3(0f, 0.01f, 0.21f), Quaternion.identity, Vector3.one, ShadowCastingMode.Off);

            // Expressive cartoon eyes
            CreatePart(headPivot.transform, "EyeL_White", eyeMesh, eyeWhiteMaterial, new Vector3(-0.135f, 0.16f, 0.145f), Quaternion.identity, Vector3.one, ShadowCastingMode.Off);
            CreatePart(headPivot.transform, "EyeR_White", eyeMesh, eyeWhiteMaterial, new Vector3(0.135f, 0.16f, 0.145f), Quaternion.identity, Vector3.one, ShadowCastingMode.Off);
            CreatePart(headPivot.transform, "EyeL_Pupil", eyeMesh, eyePupilMaterial, new Vector3(-0.148f, 0.165f, 0.182f), Quaternion.identity, new Vector3(0.56f, 0.56f, 0.56f), ShadowCastingMode.Off);
            CreatePart(headPivot.transform, "EyeR_Pupil", eyeMesh, eyePupilMaterial, new Vector3(0.148f, 0.165f, 0.182f), Quaternion.identity, new Vector3(0.56f, 0.56f, 0.56f), ShadowCastingMode.Off);

            // Optional Roman headband
            if (wearHeadband)
            {
                CreatePart(headPivot.transform, "Headband", headbandMesh, romanClothMaterials[rIdx], new Vector3(0f, 0.215f, 0.03f), Quaternion.identity, Vector3.one, ShadowCastingMode.Off);
            }

            // Upper Beak + Hinged Lower Beak (opens when shouting gibberish!)
            CreatePart(headPivot.transform, "UpperBeak", upperBeakMesh, beakMaterial, new Vector3(0f, 0.105f, 0.21f), Quaternion.identity, Vector3.one, shadowMode);

            GameObject lowerBeakPivot = new GameObject("LowerBeakPivot");
            lowerBeakPivot.transform.SetParent(headPivot.transform, false);
            lowerBeakPivot.transform.localPosition = new Vector3(0f, 0.088f, 0.20f);
            CreatePart(lowerBeakPivot.transform, "LowerBeak", lowerBeakMesh, beakMaterial, Vector3.zero, Quaternion.identity, Vector3.one, ShadowCastingMode.Off);

            // Bubble anchor right above comb
            GameObject bubbleAnchor = new GameObject("BubbleAnchor");
            bubbleAnchor.transform.SetParent(headPivot.transform, false);
            bubbleAnchor.transform.localPosition = new Vector3(0f, 0.62f, 0.06f);

            SpectatorRooster spectator = root.AddComponent<SpectatorRooster>();
            spectator.ConfigureRig(
                bodyPivot.transform,
                headPivot.transform,
                lowerBeakPivot.transform,
                leftWingPivot.transform,
                rightWingPivot.transform,
                tailPivot.transform,
                flagPivot,
                bubbleAnchor.transform);

            return spectator;
        }

        private static void CreatePart(
            Transform parent,
            string partName,
            Mesh mesh,
            Material mat,
            Vector3 localPos,
            Quaternion localRot,
            Vector3 localScale,
            ShadowCastingMode shadowMode)
        {
            GameObject go = new GameObject(partName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;

            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;

            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadowMode;
            mr.receiveShadows = true;
        }

        private static Material CreateLitMaterial(string matName, Color color, float metallic, float smoothness)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            Material mat = new Material(shader);
            mat.name = matName;
            mat.enableInstancing = true;

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            return mat;
        }

        // Sculpted plump rooster torso (puffed proud chest + tapered rump)
        private static Mesh CreatePlumpBodyMesh()
        {
            const int slices = 12;
            const int stacks = 9;
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            for (int yIdx = 0; yIdx <= stacks; yIdx++)
            {
                float v = (float)yIdx / stacks;
                float phi = v * Mathf.PI;
                float sinPhi = Mathf.Sin(phi);
                float cosPhi = Mathf.Cos(phi);

                float y = (1f - cosPhi) * 0.34f; // 0.0 to 0.68
                // Plump chest bulge in middle-upper front, narrower neck top
                float rx = sinPhi * Mathf.Lerp(0.32f, 0.25f, v * 0.6f);
                float rz = sinPhi * Mathf.Lerp(0.38f, 0.29f, v * 0.55f);
                float zOffset = Mathf.Sin(v * Mathf.PI) * 0.05f + (v > 0.5f ? (v - 0.5f) * 0.14f : 0f);

                for (int xIdx = 0; xIdx <= slices; xIdx++)
                {
                    float u = (float)xIdx / slices;
                    float theta = u * Mathf.PI * 2f;
                    float x = Mathf.Cos(theta) * rx;
                    float z = Mathf.Sin(theta) * rz + zOffset;
                    // Puff chest slightly forward on +Z hemisphere
                    if (z > 0f)
                    {
                        z *= 1.12f;
                    }

                    verts.Add(new Vector3(x, y, z));
                }
            }

            int ringStride = slices + 1;
            for (int yIdx = 0; yIdx < stacks; yIdx++)
            {
                for (int xIdx = 0; xIdx < slices; xIdx++)
                {
                    int a = yIdx * ringStride + xIdx;
                    int b = a + 1;
                    int c = a + ringStride;
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            return FinalizeMesh("SpectatorBodyMesh", verts, tris);
        }

        private static Mesh CreateEllipsoidMesh(float rx, float ry, float rz, int slices, int stacks, Vector3 offset)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            for (int yIdx = 0; yIdx <= stacks; yIdx++)
            {
                float phi = ((float)yIdx / stacks) * Mathf.PI;
                float sinPhi = Mathf.Sin(phi);
                float cosPhi = Mathf.Cos(phi);

                for (int xIdx = 0; xIdx <= slices; xIdx++)
                {
                    float theta = ((float)xIdx / slices) * Mathf.PI * 2f;
                    Vector3 p = new Vector3(
                        Mathf.Cos(theta) * sinPhi * rx,
                        -cosPhi * ry,
                        Mathf.Sin(theta) * sinPhi * rz) + offset;
                    verts.Add(p);
                }
            }

            int stride = slices + 1;
            for (int yIdx = 0; yIdx < stacks; yIdx++)
            {
                for (int xIdx = 0; xIdx < slices; xIdx++)
                {
                    int a = yIdx * stride + xIdx;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            return FinalizeMesh("EllipsoidMesh", verts, tris);
        }

        // Scalloped 3-lobe rooster comb crest
        private static Mesh CreateCombMesh()
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            AppendBox(verts, tris, new Vector3(0f, 0.07f, 0.08f), new Vector3(0.06f, 0.14f, 0.09f), Quaternion.Euler(14f, 0f, 0f));
            AppendBox(verts, tris, new Vector3(0f, 0.10f, 0.00f), new Vector3(0.065f, 0.19f, 0.10f), Quaternion.Euler(-4f, 0f, 0f));
            AppendBox(verts, tris, new Vector3(0f, 0.08f, -0.09f), new Vector3(0.055f, 0.16f, 0.095f), Quaternion.Euler(-22f, 0f, 0f));

            return FinalizeMesh("SpectatorCombMesh", verts, tris);
        }

        private static Mesh CreateWattleMesh()
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            AppendBox(verts, tris, new Vector3(-0.032f, -0.04f, 0f), new Vector3(0.045f, 0.10f, 0.055f), Quaternion.Euler(10f, 0f, 8f));
            AppendBox(verts, tris, new Vector3(0.032f, -0.04f, 0f), new Vector3(0.045f, 0.10f, 0.055f), Quaternion.Euler(10f, 0f, -8f));

            return FinalizeMesh("SpectatorWattleMesh", verts, tris);
        }

        // Sharp curved pyramid beak half pointing +Z
        private static Mesh CreateBeakHalfMesh(bool upper)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            float w = upper ? 0.075f : 0.062f;
            float h = upper ? 0.062f : 0.042f;
            float len = upper ? 0.21f : 0.16f;
            float tipY = upper ? -0.035f : 0.005f;

            Vector3 bTop = new Vector3(0f, upper ? h : 0.006f, 0f);
            Vector3 bBot = new Vector3(0f, upper ? -0.005f : -h, 0f);
            Vector3 bLeft = new Vector3(-w, upper ? 0.006f : -0.006f, 0f);
            Vector3 bRight = new Vector3(w, upper ? 0.006f : -0.006f, 0f);
            Vector3 tip = new Vector3(0f, tipY, len);

            AddTriangle(verts, tris, bTop, tip, bRight);
            AddTriangle(verts, tris, bRight, tip, bBot);
            AddTriangle(verts, tris, bBot, tip, bLeft);
            AddTriangle(verts, tris, bLeft, tip, bTop);
            // Back cap
            AddTriangle(verts, tris, bTop, bRight, bBot);
            AddTriangle(verts, tris, bTop, bBot, bLeft);

            return FinalizeMesh(upper ? "UpperBeakMesh" : "LowerBeakMesh", verts, tris);
        }

        // Sculpted curved wing paddle anchored at shoulder (0,0,0)
        private static Mesh CreateWingMesh(bool isLeft)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            float side = isLeft ? -1f : 1f;
            // Upper wing blade
            AppendBox(verts, tris, new Vector3(side * 0.07f, -0.09f, -0.02f), new Vector3(0.10f, 0.28f, 0.34f), Quaternion.Euler(14f, side * -10f, side * 12f));
            // Lower wing primary feather tip
            AppendBox(verts, tris, new Vector3(side * 0.09f, -0.22f, -0.14f), new Vector3(0.07f, 0.18f, 0.26f), Quaternion.Euler(28f, side * -14f, side * 16f));

            return FinalizeMesh(isLeft ? "LeftWingMesh" : "RightWingMesh", verts, tris);
        }

        // 3 fanned arched rooster sickle tail feathers
        private static Mesh CreateTailFanMesh()
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            float[] yawAngles = { -22f, 0f, 22f };
            float[] heights = { 0.34f, 0.42f, 0.34f };

            for (int i = 0; i < 3; i++)
            {
                Quaternion baseYaw = Quaternion.Euler(0f, yawAngles[i], 0f);
                // Lower plume segment rising up-back
                Vector3 p1 = baseYaw * new Vector3(0f, 0.14f, -0.08f);
                Quaternion r1 = baseYaw * Quaternion.Euler(-38f, 0f, 0f);
                AppendBox(verts, tris, p1, new Vector3(0.06f, heights[i], 0.11f), r1);

                // Curved sickle tip arching back
                Vector3 p2 = baseYaw * new Vector3(0f, 0.28f + (i == 1 ? 0.05f : 0f), -0.24f);
                Quaternion r2 = baseYaw * Quaternion.Euler(-78f, 0f, 0f);
                AppendBox(verts, tris, p2, new Vector3(0.05f, 0.24f, 0.09f), r2);
            }

            return FinalizeMesh("SpectatorTailMesh", verts, tris);
        }

        private static Mesh CreateLegMesh()
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            // Tarsus shaft
            AppendBox(verts, tris, new Vector3(0f, 0.19f, 0f), new Vector3(0.055f, 0.36f, 0.055f), Quaternion.identity);
            // 3 toes splayed forward on stone ledge
            AppendBox(verts, tris, new Vector3(0f, 0.025f, 0.09f), new Vector3(0.045f, 0.04f, 0.18f), Quaternion.identity);
            AppendBox(verts, tris, new Vector3(-0.06f, 0.025f, 0.07f), new Vector3(0.04f, 0.04f, 0.15f), Quaternion.Euler(0f, -26f, 0f));
            AppendBox(verts, tris, new Vector3(0.06f, 0.025f, 0.07f), new Vector3(0.04f, 0.04f, 0.15f), Quaternion.Euler(0f, 26f, 0f));

            return FinalizeMesh("SpectatorLegMesh", verts, tris);
        }

        private static Mesh CreateHeadbandMesh()
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            const int segs = 12;
            const float radius = 0.205f;
            const float halfH = 0.028f;
            for (int i = 0; i < segs; i++)
            {
                float a0 = (i / (float)segs) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)segs) * Mathf.PI * 2f;
                Vector3 p00 = new Vector3(Mathf.Cos(a0) * radius, -halfH, Mathf.Sin(a0) * radius);
                Vector3 p01 = new Vector3(Mathf.Cos(a0) * radius, halfH, Mathf.Sin(a0) * radius);
                Vector3 p10 = new Vector3(Mathf.Cos(a1) * radius, -halfH, Mathf.Sin(a1) * radius);
                Vector3 p11 = new Vector3(Mathf.Cos(a1) * radius, halfH, Mathf.Sin(a1) * radius);

                AddQuad(verts, tris, p00, p01, p11, p10);
                AddQuad(verts, tris, p10, p11, p01, p00);
            }

            return FinalizeMesh("SpectatorHeadbandMesh", verts, tris);
        }

        private static Mesh CreateCylinderMesh(float radius, float height, int sides, Vector3 offset)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            float halfH = height * 0.5f;

            for (int i = 0; i < sides; i++)
            {
                float a0 = (i / (float)sides) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
                Vector3 b0 = new Vector3(Mathf.Cos(a0) * radius, -halfH, Mathf.Sin(a0) * radius) + offset;
                Vector3 t0 = new Vector3(Mathf.Cos(a0) * radius, halfH, Mathf.Sin(a0) * radius) + offset;
                Vector3 b1 = new Vector3(Mathf.Cos(a1) * radius, -halfH, Mathf.Sin(a1) * radius) + offset;
                Vector3 t1 = new Vector3(Mathf.Cos(a1) * radius, halfH, Mathf.Sin(a1) * radius) + offset;
                AddQuad(verts, tris, b0, t0, t1, b1);
            }

            return FinalizeMesh("FlagPoleMesh", verts, tris);
        }

        private static Mesh CreateFlagClothMesh()
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            // Triangular Roman pennant fluttering sideways
            Vector3 topLeft = new Vector3(0f, 0.14f, 0f);
            Vector3 botLeft = new Vector3(0f, -0.14f, 0f);
            Vector3 tip = new Vector3(0.42f, 0.02f, -0.05f);

            AddTriangle(verts, tris, topLeft, tip, botLeft);
            AddTriangle(verts, tris, topLeft, botLeft, tip);

            return FinalizeMesh("FlagClothMesh", verts, tris);
        }

        private static void AppendBox(List<Vector3> verts, List<int> tris, Vector3 center, Vector3 size, Quaternion rot)
        {
            Vector3 h = size * 0.5f;
            Vector3[] c =
            {
                new Vector3(-h.x, -h.y, -h.z),
                new Vector3( h.x, -h.y, -h.z),
                new Vector3( h.x,  h.y, -h.z),
                new Vector3(-h.x,  h.y, -h.z),
                new Vector3(-h.x, -h.y,  h.z),
                new Vector3( h.x, -h.y,  h.z),
                new Vector3( h.x,  h.y,  h.z),
                new Vector3(-h.x,  h.y,  h.z)
            };

            for (int i = 0; i < 8; i++)
            {
                c[i] = rot * c[i] + center;
            }

            AddQuad(verts, tris, c[0], c[3], c[2], c[1]); // Back
            AddQuad(verts, tris, c[5], c[6], c[7], c[4]); // Front
            AddQuad(verts, tris, c[4], c[7], c[3], c[0]); // Left
            AddQuad(verts, tris, c[1], c[2], c[6], c[5]); // Right
            AddQuad(verts, tris, c[3], c[7], c[6], c[2]); // Top
            AddQuad(verts, tris, c[4], c[0], c[1], c[5]); // Bottom
        }

        private static void AddQuad(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int start = verts.Count;
            verts.Add(a);
            verts.Add(b);
            verts.Add(c);
            verts.Add(d);
            tris.Add(start);
            tris.Add(start + 1);
            tris.Add(start + 2);
            tris.Add(start);
            tris.Add(start + 2);
            tris.Add(start + 3);
        }

        private static void AddTriangle(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c)
        {
            int start = verts.Count;
            verts.Add(a);
            verts.Add(b);
            verts.Add(c);
            tris.Add(start);
            tris.Add(start + 1);
            tris.Add(start + 2);
        }

        private static Mesh FinalizeMesh(string meshName, List<Vector3> verts, List<int> tris)
        {
            Mesh mesh = new Mesh();
            mesh.name = meshName;
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
