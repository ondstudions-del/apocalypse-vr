using UnityEngine;

namespace Apocalypse.Weapons
{
    /// <summary>
    /// Mounts the realistic 3D assault-rifle.glb (by vinish.dev, CC BY 4.0) with realistic first-person
    /// tactical gloved arms & hands gripping the pistol grip and handguard, tactical wristwatch,
    /// exact muzzle tip, brass ejection port, animated magazine & charging handle, and tactical flashlight.
    /// </summary>
    public class RealisticWeaponView : MonoBehaviour
    {
        public Transform MuzzleTip { get; private set; }
        public Transform EjectionPort { get; private set; }
        public Transform MagazineTransform { get; private set; }
        public Transform ChargingHandleTransform { get; private set; }
        public Transform GunPivot { get; private set; }
        public Transform LeftHandTransform { get; private set; }

        private static Material _gunmetalMat;
        private static Material _darkPolymerMat;
        private static Material _chromeMat;
        private static Material _redDotMat;
        private static Material _sleeveMat;
        private static Material _gloveMat;
        private static Material _glovePadMat;
        private static Material _skinMat;
        private static Material _watchFaceMat;

        private void Awake()
        {
            BuildRealisticModel();
        }

        private void BuildRealisticModel()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (child.name == "RealisticGun") return;
                if (child.name == "KenneyView" || child.name == "Mesh")
                    child.gameObject.SetActive(false);
            }

            EnsureMaterials();

            var root = new GameObject("RealisticGun").transform;
            root.SetParent(transform, false);
            root.localPosition = new Vector3(0.22f, -0.21f, 0.48f);
            root.localRotation = Quaternion.identity;
            GunPivot = root;

            var glbPrefab = Resources.Load<GameObject>("Weapons/assault-rifle");
            if (glbPrefab != null)
            {
                MountGlbRifle(root, glbPrefab);
            }
            else
            {
                BuildProceduralFallback(root);
            }

            // Realistic first-person gloved tactical hands & forearms gripping the assault rifle
            BuildRealisticPlayerHands(root);

            // Tactical underbarrel flashlight cutting through dense dark fog
            var flashGo = new GameObject("TacticalFlashlight");
            flashGo.transform.SetParent(root, false);
            flashGo.transform.localPosition = new Vector3(0f, -0.02f, 0.36f);
            flashGo.transform.localRotation = Quaternion.identity;
            var spot = flashGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(0.96f, 0.97f, 1f);
            spot.range = 42f;
            spot.spotAngle = 52f;
            spot.intensity = 5.4f;
            spot.shadows = LightShadows.None;
        }

        private void BuildRealisticPlayerHands(Transform root)
        {
            // RIGHT ARM & TRIGGER HAND (gripping pistol grip & trigger)
            var rightArm = new GameObject("RightPlayerArm").transform;
            rightArm.SetParent(root, false);
            rightArm.localPosition = new Vector3(0.015f, -0.095f, -0.085f);
            rightArm.localRotation = Quaternion.Euler(14f, -8f, -6f);

            // Rolled tactical jacket forearm sleeve
            var rSleeve = MakePart(rightArm, "R_Sleeve", PrimitiveType.Capsule, new Vector3(0.06f, -0.07f, -0.19f), new Vector3(0.088f, 0.16f, 0.088f), _sleeveMat);
            rSleeve.localRotation = Quaternion.Euler(78f, -18f, 0f);
            // Exposed tanned wrist band + glove cuff
            var rWrist = MakePart(rightArm, "R_Wrist", PrimitiveType.Cylinder, new Vector3(0.015f, -0.02f, -0.065f), new Vector3(0.068f, 0.045f, 0.068f), _skinMat);
            rWrist.localRotation = Quaternion.Euler(82f, -10f, 0f);
            MakePart(rightArm, "R_GloveCuff", PrimitiveType.Cube, new Vector3(0.008f, -0.012f, -0.038f), new Vector3(0.074f, 0.066f, 0.042f), _glovePadMat);
            // Gloved palm & reinforced carbon knuckle guard
            MakePart(rightArm, "R_Palm", PrimitiveType.Cube, new Vector3(0.002f, 0.004f, 0.008f), new Vector3(0.072f, 0.075f, 0.078f), _gloveMat);
            MakePart(rightArm, "R_KnuckleGuard", PrimitiveType.Cube, new Vector3(0.036f, 0.012f, 0.028f), new Vector3(0.016f, 0.065f, 0.046f), _glovePadMat);
            // Curled gripping fingers (middle, ring, pinky) + trigger finger reaching forward
            for (int f = 0; f < 3; f++)
            {
                MakePart(rightArm, $"R_Finger_{f}", PrimitiveType.Capsule,
                    new Vector3(-0.018f, -0.012f - f * 0.019f, 0.046f),
                    new Vector3(0.019f, 0.034f, 0.019f), _gloveMat)
                    .localRotation = Quaternion.Euler(0f, 0f, 88f);
            }
            // Trigger finger resting cleanly on trigger
            MakePart(rightArm, "R_TriggerFinger", PrimitiveType.Capsule, new Vector3(0.016f, 0.022f, 0.062f), new Vector3(0.018f, 0.036f, 0.018f), _gloveMat)
                .localRotation = Quaternion.Euler(82f, -12f, 0f);
            // Thumb wrapped over grip
            MakePart(rightArm, "R_Thumb", PrimitiveType.Capsule, new Vector3(-0.028f, 0.038f, 0.016f), new Vector3(0.021f, 0.038f, 0.021f), _gloveMat)
                .localRotation = Quaternion.Euler(52f, 35f, 15f);

            // LEFT ARM & SUPPORT HAND (gripping handguard/forend — animates during reload!)
            var leftArm = new GameObject("LeftPlayerArm").transform;
            leftArm.SetParent(root, false);
            leftArm.localPosition = new Vector3(-0.035f, -0.038f, 0.19f);
            leftArm.localRotation = Quaternion.Euler(6f, 18f, 24f);
            LeftHandTransform = leftArm;

            var lSleeve = MakePart(leftArm, "L_Sleeve", PrimitiveType.Capsule, new Vector3(-0.14f, -0.09f, -0.17f), new Vector3(0.090f, 0.19f, 0.090f), _sleeveMat);
            lSleeve.localRotation = Quaternion.Euler(72f, 36f, 0f);
            var lWrist = MakePart(leftArm, "L_Wrist", PrimitiveType.Cylinder, new Vector3(-0.048f, -0.025f, -0.062f), new Vector3(0.068f, 0.045f, 0.068f), _skinMat);
            lWrist.localRotation = Quaternion.Euler(75f, 30f, 0f);

            // Tactical military wristwatch on left wrist (classic CoD first-person realism!)
            MakePart(leftArm, "WatchStrap", PrimitiveType.Cube, new Vector3(-0.052f, -0.016f, -0.065f), new Vector3(0.074f, 0.072f, 0.022f), _darkPolymerMat);
            MakePart(leftArm, "WatchFace", PrimitiveType.Cylinder, new Vector3(-0.056f, 0.018f, -0.064f), new Vector3(0.036f, 0.008f, 0.036f), _watchFaceMat);

            MakePart(leftArm, "L_GloveCuff", PrimitiveType.Cube, new Vector3(-0.024f, -0.012f, -0.032f), new Vector3(0.074f, 0.064f, 0.042f), _glovePadMat);
            MakePart(leftArm, "L_Palm", PrimitiveType.Cube, new Vector3(0.008f, -0.006f, 0.014f), new Vector3(0.074f, 0.058f, 0.088f), _gloveMat);
            MakePart(leftArm, "L_KnucklePad", PrimitiveType.Cube, new Vector3(-0.028f, -0.008f, 0.024f), new Vector3(0.016f, 0.048f, 0.064f), _glovePadMat);

            // Curled left fingers wrapping up around the rifle handguard
            for (int f = 0; f < 4; f++)
            {
                MakePart(leftArm, $"L_Finger_{f}", PrimitiveType.Capsule,
                    new Vector3(0.034f, 0.014f, -0.018f + f * 0.021f),
                    new Vector3(0.018f, 0.036f, 0.018f), _gloveMat)
                    .localRotation = Quaternion.Euler(0f, 0f, -24f);
            }
            // Left thumb clamping over top side of handguard
            MakePart(leftArm, "L_Thumb", PrimitiveType.Capsule, new Vector3(-0.018f, 0.036f, 0.038f), new Vector3(0.021f, 0.042f, 0.021f), _gloveMat)
                .localRotation = Quaternion.Euler(78f, 22f, -18f);
        }

        private void MountGlbRifle(Transform root, GameObject prefab)
        {
            var model = Instantiate(prefab, root, false);
            model.name = "AssaultRifleGLB";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one * 0.95f;

            foreach (var col in model.GetComponentsInChildren<Collider>(true))
                Destroy(col);

            Transform ch = FindDeepChild(model.transform, "Charging_Handle");
            Transform mag = FindDeepChild(model.transform, "Magazine");
            if (ch != null && mag != null)
            {
                Vector3 chLocal = root.InverseTransformPoint(ch.position);
                Vector3 magLocal = root.InverseTransformPoint(mag.position);
                if (magLocal.z < chLocal.z)
                    model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }

            var rends = model.GetComponentsInChildren<Renderer>(true);
            float muzzleZ = 0.48f;
            float barrelY = 0.04f;
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                Vector3 localMin = root.InverseTransformPoint(b.min);
                Vector3 localMax = root.InverseTransformPoint(b.max);
                float centerY = (localMin.y + localMax.y) * 0.5f;
                model.transform.localPosition = new Vector3(0f, -centerY, 0.04f);

                muzzleZ = Mathf.Max(localMin.z, localMax.z) + 0.05f;
                barrelY = (localMax.y - centerY) * 0.32f;
            }

            MagazineTransform = mag;
            ChargingHandleTransform = ch;

            var tip = new GameObject("MuzzleTip").transform;
            tip.SetParent(root, false);
            tip.localPosition = new Vector3(0f, barrelY, muzzleZ);
            tip.localRotation = Quaternion.identity;
            MuzzleTip = tip;

            var eject = new GameObject("EjectionPort").transform;
            eject.SetParent(root, false);
            eject.localPosition = new Vector3(0.035f, barrelY + 0.01f, 0.04f);
            eject.localRotation = Quaternion.identity;
            EjectionPort = eject;
        }

        private void BuildProceduralFallback(Transform root)
        {
            MakePart(root, "Receiver", PrimitiveType.Cube, new Vector3(0f, 0.03f, 0.04f), new Vector3(0.058f, 0.068f, 0.34f), _gunmetalMat);
            MakePart(root, "LowerFrame", PrimitiveType.Cube, new Vector3(0f, -0.015f, 0.02f), new Vector3(0.052f, 0.042f, 0.28f), _darkPolymerMat);
            MakePart(root, "Handguard", PrimitiveType.Cube, new Vector3(0f, 0.025f, 0.24f), new Vector3(0.054f, 0.056f, 0.20f), _darkPolymerMat);
            MakePart(root, "TopRail", PrimitiveType.Cube, new Vector3(0f, 0.068f, 0.10f), new Vector3(0.028f, 0.012f, 0.36f), _gunmetalMat);

            var barrel = MakePart(root, "Barrel", PrimitiveType.Cylinder, new Vector3(0f, 0.032f, 0.38f), new Vector3(0.022f, 0.14f, 0.022f), _chromeMat);
            barrel.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var supp = MakePart(root, "Suppressor", PrimitiveType.Cylinder, new Vector3(0f, 0.032f, 0.47f), new Vector3(0.036f, 0.09f, 0.036f), _gunmetalMat);
            supp.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var grip = MakePart(root, "Grip", PrimitiveType.Cube, new Vector3(0f, -0.085f, -0.065f), new Vector3(0.042f, 0.12f, 0.055f), _darkPolymerMat);
            grip.localRotation = Quaternion.Euler(18f, 0f, 0f);

            var mag = MakePart(root, "Magazine", PrimitiveType.Cube, new Vector3(0f, -0.105f, 0.095f), new Vector3(0.034f, 0.14f, 0.056f), _gunmetalMat);
            mag.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            MagazineTransform = mag;

            MakePart(root, "OpticBase", PrimitiveType.Cube, new Vector3(0f, 0.085f, 0.04f), new Vector3(0.042f, 0.022f, 0.095f), _gunmetalMat);
            MakePart(root, "RedDot", PrimitiveType.Sphere, new Vector3(0f, 0.112f, 0.045f), Vector3.one * 0.0065f, _redDotMat);

            var tip = new GameObject("MuzzleTip").transform;
            tip.SetParent(root, false);
            tip.localPosition = new Vector3(0f, 0.032f, 0.56f);
            MuzzleTip = tip;

            var eject = new GameObject("EjectionPort").transform;
            eject.SetParent(root, false);
            eject.localPosition = new Vector3(0.035f, 0.04f, 0.06f);
            EjectionPort = eject;
        }

        private static Transform FindDeepChild(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (child.name.Equals(name, System.StringComparison.OrdinalIgnoreCase)) return child;
                var found = FindDeepChild(child, name);
                if (found != null) return found;
            }
            return null;
        }

        private static Transform MakePart(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var rend = go.GetComponent<MeshRenderer>();
            if (rend != null && mat != null) rend.sharedMaterial = mat;
            return go.transform;
        }

        private static void EnsureMaterials()
        {
            if (_gunmetalMat != null) return;
            var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var unlit = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");

            _gunmetalMat = CreateLit(lit, new Color(0.14f, 0.15f, 0.17f), 0.78f, 0.52f);
            _darkPolymerMat = CreateLit(lit, new Color(0.06f, 0.06f, 0.07f), 0.18f, 0.25f);
            _chromeMat = CreateLit(lit, new Color(0.28f, 0.29f, 0.32f), 0.9f, 0.65f);

            // Realistic tactical gloved player hands & military jacket sleeves
            _sleeveMat = CreateLit(lit, new Color(0.14f, 0.16f, 0.13f), 0.05f, 0.12f);     // dark olive combat jacket
            _gloveMat = CreateLit(lit, new Color(0.09f, 0.09f, 0.10f), 0.08f, 0.28f);      // matte black tactical leather
            _glovePadMat = CreateLit(lit, new Color(0.16f, 0.15f, 0.14f), 0.22f, 0.42f);   // reinforced carbon knuckles
            _skinMat = CreateLit(lit, new Color(0.58f, 0.43f, 0.34f), 0.02f, 0.24f);       // realistic weathered wrist skin

            _redDotMat = new Material(unlit) { color = new Color(1f, 0.1f, 0.08f, 1f) };
            _watchFaceMat = new Material(unlit) { color = new Color(0.18f, 0.78f, 0.42f, 1f) };
        }

        private static Material CreateLit(Shader shader, Color baseColor, float metallic, float smoothness)
        {
            var m = new Material(shader);
            m.color = baseColor;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseColor);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            return m;
        }
    }
}
