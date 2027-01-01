using UnityEngine;

namespace Apocalypse62.Enemy
{
    /// <summary>
    /// Membuat efek partikel ledakan (api oranye + asap gelap + kilatan cahaya) menggunakan
    /// komponen standar ParticleSystem Unity tanpa material bawaan rusak.
    /// </summary>
    public static class ExplosionEffectUtility
    {
        private static Texture2D _softCircleTex;

        public static void Spawn(Vector3 worldCenter)
        {
            Spawn(worldCenter, null, 1f);
        }

        public static void Spawn(Vector3 worldCenter, AudioClip explosionClip, float volume = 1f)
        {
            EnsureSoftParticleTexture();

            GameObject root = new GameObject("VFX_TabungGasExplosion");
            root.transform.position = worldCenter;

            float destroyDelay = 1.8f;
            if (explosionClip != null)
            {
                AudioSource src = root.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0.85f;
                src.rolloffMode = AudioRolloffMode.Linear;
                src.minDistance = 6f;
                src.maxDistance = 48f;
                src.PlayOneShot(explosionClip, Mathf.Clamp01(volume));
                destroyDelay = Mathf.Max(destroyDelay, explosionClip.length + 0.25f);
            }

            CreateBurstEmitter(
                root.transform,
                "FireBurst",
                new Color(1f, 0.52f, 0.08f, 0.95f),
                0.75f,
                0.48f,
                4.5f,
                10.5f,
                28,
                true);

            CreateBurstEmitter(
                root.transform,
                "CoreFlash",
                new Color(1f, 0.92f, 0.35f, 1f),
                0.55f,
                0.28f,
                2f,
                6f,
                16,
                true);

            CreateBurstEmitter(
                root.transform,
                "SmokeCloud",
                new Color(0.18f, 0.20f, 0.18f, 0.78f),
                1.25f,
                1.05f,
                1.8f,
                4.5f,
                18,
                false);

            GameObject lightGo = new GameObject("ExplosionFlash");
            lightGo.transform.SetParent(root.transform, false);
            Light flash = lightGo.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.color = new Color(1f, 0.58f, 0.15f);
            flash.range = 10f;
            flash.intensity = 4.2f;
            Object.Destroy(lightGo, 0.25f);

            Object.Destroy(root, destroyDelay);
        }

        private static void CreateBurstEmitter(
            Transform parent,
            string name,
            Color startColor,
            float startSize,
            float lifetime,
            float minSpeed,
            float maxSpeed,
            int burstCount,
            bool additive)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.duration = 0.5f;
            main.loop = false;
            main.startLifetime = lifetime;
            main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
            main.startSize = startSize;
            main.startColor = startColor;
            main.gravityModifier = additive ? 0.05f : -0.30f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burstCount) });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.30f;

            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            Shader shader = additive
                ? (Shader.Find("Legacy Shaders/Particles/Additive") ?? Shader.Find("Sprites/Default"))
                : (Shader.Find("Legacy Shaders/Particles/Alpha Blended") ?? Shader.Find("Sprites/Default"));

            Material mat = new Material(shader);
            mat.mainTexture = _softCircleTex;
            mat.color = Color.white;
            psr.material = mat;

            ps.Play();
        }

        private static void EnsureSoftParticleTexture()
        {
            if (_softCircleTex != null) return;

            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                    float alpha = Mathf.Pow(1f - d, 1.8f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            _softCircleTex = tex;
        }
    }
}
