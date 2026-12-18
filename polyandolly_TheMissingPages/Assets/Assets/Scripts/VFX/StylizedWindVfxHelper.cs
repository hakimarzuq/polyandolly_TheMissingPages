using UnityEngine;

namespace PolyAndOlly.VFX
{
    /// <summary>
    /// Configures Wind Zone and Updraft ParticleSystems with stylized Tearaway wind ribbons
    /// and fluttering papercraft debris, replacing default/untextured square quads at both edit-time and runtime.
    /// </summary>
    public static class StylizedWindVfxHelper
    {
        public const string WindRibbonMaterialResourcesPath = "VFX/Materials/Mat_VFX_WindRibbon";

        public static bool IsMissingOrDefaultParticleMaterial(ParticleSystemRenderer renderer)
        {
            if (renderer == null) return false;
            Material mat = renderer.sharedMaterial;
            if (mat == null) return true;

            string matName = mat.name;
            if (matName.IndexOf("Default-Particle", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            if (renderer.renderMode == ParticleSystemRenderMode.Mesh && renderer.mesh != null)
            {
                return false;
            }

            // Catch inline/untextured URP particle materials (rendered as flat squares).
            if (mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") == null)
            {
                return true;
            }

            if (mat.HasProperty("_MainTex") && mat.GetTexture("_MainTex") == null && !mat.HasProperty("_BaseMap"))
            {
                return true;
            }

            return false;
        }

        public static void ConfigureHorizontalWind(
            ParticleSystem ps,
            BoxCollider triggerBox,
            Vector3 localWindDirection,
            Material windRibbonMat = null,
            Material paperMeshMat = null,
            Mesh paperMesh = null)
        {
            if (ps == null) return;

            ResolveAssets(ref windRibbonMat, ref paperMeshMat, ref paperMesh);

            Vector3 dir = localWindDirection.sqrMagnitude > 0.0001f ? localWindDirection.normalized : Vector3.right;
            Vector3 boxCenter = triggerBox != null ? triggerBox.center : new Vector3(0f, 1.8f, 0f);
            Vector3 boxSize = triggerBox != null ? triggerBox.size : new Vector3(5.5f, 3.6f, 9.5f);

            float travelSpan = Mathf.Max(4.0f,
                Mathf.Abs(dir.x) * boxSize.x + Mathf.Abs(dir.y) * boxSize.y + Mathf.Abs(dir.z) * boxSize.z);
            Vector3 lateralAxis = Vector3.Cross(Vector3.up, dir);
            if (lateralAxis.sqrMagnitude < 0.001f) lateralAxis = Vector3.forward;
            lateralAxis.Normalize();
            float lateralSpan = Mathf.Max(3.5f,
                Mathf.Abs(lateralAxis.x) * boxSize.x + Mathf.Abs(lateralAxis.z) * boxSize.z);
            float heightSpan = Mathf.Clamp(boxSize.y * 0.65f, 1.4f, 3.2f);

            // Emit from upwind edge across full bridge length along local +Z (= dir).
            ps.transform.localPosition = boxCenter - dir * (travelSpan * 0.54f + 0.35f) + Vector3.down * 0.1f;
            ps.transform.localRotation = Quaternion.LookRotation(dir, Vector3.up);
            ps.transform.localScale = Vector3.one;

            var main = ps.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startSpeed = new ParticleSystem.MinMaxCurve(9.5f, 13.5f);
            float meanLifetime = (travelSpan + 1.6f) / 11.2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(meanLifetime * 0.85f, meanLifetime * 1.15f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.42f, 0.64f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.82f, 0.99f, 1.0f, 0.90f),
                new Color(1.0f, 0.98f, 0.92f, 0.82f));
            main.maxParticles = Mathf.Clamp(Mathf.RoundToInt(lateralSpan * 8f), 90, 220);

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = Mathf.Clamp(lateralSpan * 3.6f, 26f, 84f);

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.position = Vector3.zero;
            shape.rotation = Vector3.zero;
            shape.scale = new Vector3(lateralSpan * 0.92f, heightSpan, 0.35f);

            ConfigureWindFadeCurves(ps, 0.78f);
            ConfigureNoise(ps, 0.45f, 0.65f, 0.75f);

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.lengthScale = 3.6f;
                renderer.velocityScale = 0.12f;
                renderer.cameraVelocityScale = 0f;
                if (windRibbonMat != null) renderer.sharedMaterial = windRibbonMat;
            }

            ConfigurePaperDebrisChild(
                ps.transform,
                "WindPaperLeaves",
                ParticleSystemShapeType.Box,
                new Vector3(lateralSpan * 0.90f, heightSpan, 0.35f),
                main.startSpeed,
                meanLifetime * 1.05f,
                Mathf.Clamp(lateralSpan * 0.95f, 8f, 24f),
                0f,
                paperMeshMat,
                paperMesh);
        }

        public static void ConfigureAnimatedWindSpell(
            ParticleSystem ps,
            BoxCollider triggerBox,
            Vector3 localWindDirection,
            Material windSpellMat)
        {
            if (ps == null) return;

            Material dummyWind = null;
            Material paperMat = null;
            Mesh leafMesh = null;
            ResolveAssets(ref dummyWind, ref paperMat, ref leafMesh);

            Vector3 dir = localWindDirection.sqrMagnitude > 0.0001f ? localWindDirection.normalized : Vector3.right;
            Vector3 boxCenter = triggerBox != null ? triggerBox.center : new Vector3(0f, 1.5f, 0f);
            Vector3 boxSize = triggerBox != null ? triggerBox.size : new Vector3(5.0f, 4.0f, 22.0f);

            float travelSpan = Mathf.Max(4.0f,
                Mathf.Abs(dir.x) * boxSize.x + Mathf.Abs(dir.y) * boxSize.y + Mathf.Abs(dir.z) * boxSize.z);
            Vector3 lateralAxis = Vector3.Cross(Vector3.up, dir);
            if (lateralAxis.sqrMagnitude < 0.001f) lateralAxis = Vector3.forward;
            lateralAxis.Normalize();
            float lateralSpan = Mathf.Max(3.5f,
                Mathf.Abs(lateralAxis.x) * boxSize.x + Mathf.Abs(lateralAxis.z) * boxSize.z);
            float heightSpan = Mathf.Clamp(boxSize.y * 0.65f, 1.4f, 3.0f);

            // Spawn along upwind half of bridge and sweep across full width along local +Z (= dir).
            ps.transform.localPosition = boxCenter - dir * (travelSpan * 0.34f) + Vector3.up * 0.15f;
            ps.transform.localRotation = Quaternion.LookRotation(dir, Vector3.up);
            ps.transform.localScale = Vector3.one;

            var main = ps.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startSpeed = new ParticleSystem.MinMaxCurve(5.2f, 7.2f);
            float meanLifetime = Mathf.Clamp((travelSpan + 1.4f) / 6.2f, 0.88f, 1.18f);
            main.startLifetime = new ParticleSystem.MinMaxCurve(meanLifetime * 0.88f, meanLifetime * 1.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(4.0f, 5.2f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.90f, 0.97f, 1.0f, 0.95f),
                new Color(1.0f, 1.0f, 1.0f, 1.0f));
            main.maxParticles = 48;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = Mathf.Clamp(lateralSpan * 0.72f, 12.0f, 18.0f);

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.position = new Vector3(0f, 0f, 0.25f);
            shape.rotation = Vector3.zero;
            shape.scale = new Vector3(lateralSpan * 0.88f, heightSpan * 0.72f, 1.4f);

            // 4 columns x 2 rows (8-frame sheet): curveMultiplier MUST be 1.0f so animation plays 01..08!
            var tsa = ps.textureSheetAnimation;
            tsa.enabled = true;
            tsa.mode = ParticleSystemAnimationMode.Grid;
            tsa.numTilesX = 4;
            tsa.numTilesY = 2;
            tsa.animation = ParticleSystemAnimationType.WholeSheet;
            tsa.timeMode = ParticleSystemAnimationTimeMode.Lifetime;
            tsa.frameOverTime = new ParticleSystem.MinMaxCurve(1.0f, AnimationCurve.Linear(0f, 0f, 1f, 0.999f));
            tsa.cycleCount = 1;

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var alphaGrad = new Gradient();
            alphaGrad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.96f, 0.12f),
                    new GradientAlphaKey(0.96f, 0.72f),
                    new GradientAlphaKey(0f, 1f)
                });
            colLife.color = alphaGrad;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1.0f, new AnimationCurve(
                new Keyframe(0f, 0.82f),
                new Keyframe(0.55f, 1.04f),
                new Keyframe(1f, 0.94f)));

            ConfigureNoise(ps, 0.30f, 0.48f, 0.65f);

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                renderer.alignment = ParticleSystemRenderSpace.View;
                renderer.flip = dir.x < 0f ? new Vector3(1f, 0f, 0f) : Vector3.zero;
                if (windSpellMat != null) renderer.sharedMaterial = windSpellMat;
            }

            Transform leaves = ps.transform.Find("WindPaperLeaves");
            if (leaves != null)
            {
                leaves.gameObject.SetActive(false);
            }

            ConfigurePaperDebrisChild(
                ps.transform,
                "BlizzardSnowWisps",
                ParticleSystemShapeType.Box,
                new Vector3(lateralSpan * 0.90f, heightSpan, 0.8f),
                new ParticleSystem.MinMaxCurve(8.0f, 11.8f),
                meanLifetime * 0.75f,
                Mathf.Clamp(lateralSpan * 0.85f, 10f, 20f),
                0f,
                paperMat,
                leafMesh,
                snowyPalette: true);
        }

        public static void ConfigureVerticalWindSpell(
            ParticleSystem ps,
            BoxCollider updraftBox,
            Material windSpellMat,
            float emissionRate = 11.0f,
            float simSpeed = 1.0f,
            bool addPaperWisps = false,
            bool playOnAwake = false)
        {
            if (ps == null) return;

            Material dummyWind = null;
            Material paperMat = null;
            Mesh leafMesh = null;
            ResolveAssets(ref dummyWind, ref paperMat, ref leafMesh);

            ps.gameObject.SetActive(true);

            float radius = updraftBox != null
                ? Mathf.Clamp(Mathf.Min(updraftBox.size.x, updraftBox.size.z) * 0.34f, 2.2f, 4.2f)
                : 3.2f;
            float heightSpan = updraftBox != null ? updraftBox.size.y : 14.0f;

            if (updraftBox != null)
            {
                Vector3 centerWorld = updraftBox.transform.TransformPoint(updraftBox.center);
                Vector3 bottomWorld = centerWorld - Vector3.up * (heightSpan * 0.44f);
                ps.transform.position = bottomWorld;
            }
            ps.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            ps.transform.localScale = Vector3.one;

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = playOnAwake;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.simulationSpeed = Mathf.Max(0.25f, simSpeed);
            main.startSpeed = new ParticleSystem.MinMaxCurve(8.2f, 11.4f);
            float meanLifetime = Mathf.Clamp((heightSpan * 0.96f) / 9.2f, 0.95f, 1.55f);
            main.startLifetime = new ParticleSystem.MinMaxCurve(meanLifetime * 0.85f, meanLifetime * 1.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(3.4f, 4.6f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-Mathf.PI * 0.5f - 0.08f, -Mathf.PI * 0.5f + 0.08f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.90f, 0.97f, 1.0f, 0.95f),
                new Color(1.0f, 1.0f, 1.0f, 1.0f));
            main.maxParticles = 48;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = emissionRate;

            // Cone emits along local +Z (= straight UP +Y when rotated -90 X), unlike Circle which shoots radially sideways!
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 3.5f;
            shape.radius = radius;
            shape.radiusThickness = 0.85f;
            shape.position = Vector3.zero;
            shape.rotation = Vector3.zero;

            // Match ConfigureAnimatedWindSpell 4x2 (8-frame sheet) with curveMultiplier = 1.0f!
            var tsa = ps.textureSheetAnimation;
            tsa.enabled = true;
            tsa.mode = ParticleSystemAnimationMode.Grid;
            tsa.numTilesX = 4;
            tsa.numTilesY = 2;
            tsa.animation = ParticleSystemAnimationType.WholeSheet;
            tsa.timeMode = ParticleSystemAnimationTimeMode.Lifetime;
            tsa.frameOverTime = new ParticleSystem.MinMaxCurve(1.0f, AnimationCurve.Linear(0f, 0f, 1f, 0.999f));
            tsa.cycleCount = 1;

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var alphaGrad = new Gradient();
            alphaGrad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.96f, 0.12f),
                    new GradientAlphaKey(0.96f, 0.72f),
                    new GradientAlphaKey(0f, 1f)
                });
            colLife.color = alphaGrad;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.82f),
                new Keyframe(0.55f, 1.04f),
                new Keyframe(1f, 0.94f)));

            var vel = ps.velocityOverLifetime;
            vel.enabled = false;
            ConfigureNoise(ps, 0.28f, 0.45f, 0.65f);

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                renderer.alignment = ParticleSystemRenderSpace.View;
                renderer.flip = Vector3.zero;
                if (windSpellMat != null) renderer.sharedMaterial = windSpellMat;
            }

            Transform swirl = ps.transform.Find("UpdraftPaperSwirl");
            if (swirl != null)
            {
                swirl.gameObject.SetActive(false);
            }

            if (addPaperWisps && paperMat != null && leafMesh != null)
            {
                ConfigurePaperDebrisChild(
                    ps.transform,
                    "BlizzardSnowWisps",
                    ParticleSystemShapeType.Cone,
                    new Vector3(radius * 0.90f, 0f, 0f),
                    new ParticleSystem.MinMaxCurve(7.5f, 10.5f),
                    meanLifetime * 0.85f,
                    12f,
                    1.8f,
                    paperMat,
                    leafMesh,
                    snowyPalette: true);
            }
        }

        public static void ConfigureVerticalUpdraft(
            ParticleSystem ps,
            BoxCollider updraftBox,
            Material windRibbonMat = null,
            Material paperMeshMat = null,
            Mesh paperMesh = null)
        {
            if (ps == null) return;

            ResolveAssets(ref windRibbonMat, ref paperMeshMat, ref paperMesh);

            float radius = updraftBox != null ? Mathf.Clamp(Mathf.Min(updraftBox.size.x, updraftBox.size.z) * 0.36f, 2.2f, 4.5f) : 3.8f;
            float heightSpan = updraftBox != null ? updraftBox.size.y : 18.0f;

            // Keep parent UpdraftParticles rotated (-90, 0, 0) so local +Z points straight Up (+Y).
            ps.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ps.transform.localScale = Vector3.one;

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startSpeed = new ParticleSystem.MinMaxCurve(11.5f, 15.0f);
            float meanLifetime = Mathf.Clamp(heightSpan / 13.0f, 1.05f, 1.55f);
            main.startLifetime = new ParticleSystem.MinMaxCurve(meanLifetime * 0.85f, meanLifetime * 1.15f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.48f, 0.72f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.55f, 0.98f, 1.0f, 0.92f),
                new Color(0.95f, 1.0f, 0.88f, 0.85f));
            main.maxParticles = 160;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 48f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 4.5f;
            shape.radius = radius;
            shape.radiusThickness = 0.85f;

            // Column axis is local +Z when rotated (-90, 0, 0), so orbitalZ creates a vertical thermal helix.
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.orbitalX = 0f;
            vel.orbitalY = 0f;
            vel.orbitalZ = 2.1f;
            vel.radial = -0.35f;

            ConfigureWindFadeCurves(ps, 0.82f);
            ConfigureNoise(ps, 0.38f, 0.8f, 0.9f);

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.lengthScale = 3.2f;
                renderer.velocityScale = 0.11f;
                renderer.cameraVelocityScale = 0f;
                if (windRibbonMat != null) renderer.sharedMaterial = windRibbonMat;
            }

            ConfigurePaperDebrisChild(
                ps.transform,
                "UpdraftPaperSwirl",
                ParticleSystemShapeType.Cone,
                new Vector3(radius * 0.92f, 0f, 0f),
                new ParticleSystem.MinMaxCurve(9.5f, 13.0f),
                meanLifetime * 1.12f,
                16f,
                2.5f,
                paperMeshMat,
                paperMesh);
        }

        private static VFXLibrarySO LoadLibrary()
        {
            return Application.isPlaying
                ? VFXManager.Library
                : Resources.Load<VFXLibrarySO>(VFXManager.ResourcesLibraryPath);
        }

        private static void ResolveAssets(ref Material windRibbonMat, ref Material paperMeshMat, ref Mesh paperMesh)
        {
            VFXLibrarySO lib = LoadLibrary();
            if (lib == null) return;

            if (windRibbonMat == null) windRibbonMat = lib.windRibbonMaterial;
            if (paperMeshMat == null) paperMeshMat = lib.paperDebrisMaterial;
            if (paperMesh == null) paperMesh = lib.origamiTriangleMesh != null ? lib.origamiTriangleMesh : lib.paperStripMesh;
        }

        private static void ConfigureWindFadeCurves(ParticleSystem ps, float peakAlpha)
        {
            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(peakAlpha, 0.18f),
                    new GradientAlphaKey(peakAlpha, 0.72f),
                    new GradientAlphaKey(0f, 1f)
                });
            colLife.color = grad;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.35f),
                new Keyframe(0.25f, 1.0f),
                new Keyframe(0.8f, 0.9f),
                new Keyframe(1f, 0.15f)));
        }

        private static void ConfigureNoise(ParticleSystem ps, float strength, float frequency, float scrollSpeed)
        {
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = strength;
            noise.frequency = frequency;
            noise.scrollSpeed = scrollSpeed;
            noise.damping = true;
            noise.quality = ParticleSystemNoiseQuality.Medium;
        }

        private static void ConfigurePaperDebrisChild(
            Transform parent,
            string childName,
            ParticleSystemShapeType shapeType,
            Vector3 shapeScaleOrRadius,
            ParticleSystem.MinMaxCurve startSpeed,
            float lifetime,
            float rate,
            float orbitalZ,
            Material paperMat,
            Mesh paperMesh,
            bool snowyPalette = false)
        {
            if (paperMat == null || paperMesh == null) return;

            Transform childT = parent.Find(childName);
            GameObject childGO = childT != null ? childT.gameObject : new GameObject(childName);
            if (childT == null)
            {
                childGO.transform.SetParent(parent, false);
            }
            childGO.transform.localPosition = Vector3.zero;
            childGO.transform.localRotation = Quaternion.identity;
            childGO.transform.localScale = Vector3.one;

            ParticleSystem parentPs = parent.GetComponent<ParticleSystem>();
            ParticleSystem childPs = childGO.GetComponent<ParticleSystem>();
            if (childPs == null) childPs = childGO.AddComponent<ParticleSystem>();
            if (childPs == null) return;
            var main = childPs.main;
            main.loop = true;
            main.playOnAwake = parentPs != null && parentPs.main.playOnAwake;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startSpeed = startSpeed;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.85f, lifetime * 1.15f);
            main.startSize = snowyPalette ? new ParticleSystem.MinMaxCurve(0.08f, 0.16f) : new ParticleSystem.MinMaxCurve(0.14f, 0.24f);
            main.startRotation3D = true;
            main.startRotationX = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startRotationY = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.maxParticles = 60;

            var colorGrad = new Gradient();
            colorGrad.SetKeys(
                snowyPalette
                    ? new[]
                    {
                        new GradientColorKey(new Color(0.95f, 0.99f, 1.00f), 0f),
                        new GradientColorKey(new Color(0.76f, 0.94f, 1.00f), 0.5f),
                        new GradientColorKey(new Color(1.00f, 1.00f, 1.00f), 1f)
                    }
                    : new[]
                    {
                        new GradientColorKey(new Color(0.55f, 0.94f, 0.58f), 0f),
                        new GradientColorKey(new Color(1.00f, 0.96f, 0.82f), 0.5f),
                        new GradientColorKey(new Color(0.52f, 0.94f, 1.00f), 1f)
                    },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            main.startColor = new ParticleSystem.MinMaxGradient(colorGrad) { mode = ParticleSystemGradientMode.RandomColor };

            var emission = childPs.emission;
            emission.enabled = true;
            emission.rateOverTime = rate;

            var shape = childPs.shape;
            shape.enabled = true;
            shape.shapeType = shapeType;
            if (shapeType == ParticleSystemShapeType.Circle)
            {
                shape.radius = shapeScaleOrRadius.x;
            }
            else if (shapeType == ParticleSystemShapeType.Cone)
            {
                shape.angle = 5.0f;
                shape.radius = shapeScaleOrRadius.x;
                shape.radiusThickness = 0.85f;
            }
            else
            {
                shape.scale = shapeScaleOrRadius;
            }

            if (orbitalZ > 0f)
            {
                var vel = childPs.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.Local;
                vel.orbitalX = 0f;
                vel.orbitalY = 0f;
                vel.orbitalZ = orbitalZ;
            }

            var rot = childPs.rotationOverLifetime;
            rot.enabled = true;
            rot.separateAxes = true;
            rot.x = new ParticleSystem.MinMaxCurve(-4.5f, 4.5f);
            rot.y = new ParticleSystem.MinMaxCurve(-5.0f, 5.0f);
            rot.z = new ParticleSystem.MinMaxCurve(-5.5f, 5.5f);

            var sol = childPs.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.2f),
                new Keyframe(0.15f, 1.0f),
                new Keyframe(0.82f, 0.9f),
                new Keyframe(1f, 0f)));

            ConfigureNoise(childPs, 0.95f, 0.85f, 1.0f);

            var renderer = childPs.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.renderMode = ParticleSystemRenderMode.Mesh;
                renderer.mesh = paperMesh;
                renderer.sharedMaterial = paperMat;
            }
        }

        public static void ConfigureSparkleParticles(ParticleSystem ps, Material sparkleMat = null)
        {
            if (ps == null) return;

            if (sparkleMat == null)
            {
                VFXLibrarySO lib = LoadLibrary();
                if (lib != null) sparkleMat = lib.sparkleStarMaterial;
            }

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.25f),
                new Keyframe(0.25f, 1.0f),
                new Keyframe(1f, 0f)));

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            colLife.color = grad;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                if (sparkleMat != null) renderer.sharedMaterial = sparkleMat;
            }
        }
    }
}
