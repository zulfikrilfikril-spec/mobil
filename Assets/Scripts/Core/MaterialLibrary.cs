using System.Collections.Generic;
using UnityEngine;

namespace USR
{
    /// <summary>Membuat dan meng-cache material URP dari material dasar di Resources/Materials.</summary>
    public static class MaterialLibrary
    {
        private static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        private static Texture2D softCircle;

        private static Material Base(string resource, string shaderName)
        {
            Material m = Resources.Load<Material>("Materials/" + resource);
            if (m != null) return new Material(m);
            Shader s = Shader.Find(shaderName);
            if (s == null)
            {
                Debug.LogError("Material dasar tidak ada. Jalankan menu 'Ultimate Street Racing > 1. Setup Project'.");
                s = Shader.Find("Hidden/InternalErrorShader");
            }
            return new Material(s);
        }

        public static Material Lit(Color color, float metallic = 0f, float smoothness = 0.3f)
        {
            string key = "L" + color + metallic + "_" + smoothness;
            Material m;
            if (cache.TryGetValue(key, out m) && m != null) return m;
            m = Base("Base_Lit", "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            m.enableInstancing = true;
            cache[key] = m;
            return m;
        }

        /// <summary>Material baru (tidak di-cache), untuk cat mobil dan jalan basah.</summary>
        public static Material UniqueLit(Color color, float metallic, float smoothness)
        {
            Material m = new Material(Lit(color, metallic, smoothness));
            return m;
        }

        public static Material Emissive(Color color, float intensity = 2f)
        {
            string key = "E" + color + intensity;
            Material m;
            if (cache.TryGetValue(key, out m) && m != null) return m;
            m = Base("Base_Emissive", "Universal Render Pipeline/Lit");
            m.EnableKeyword("_EMISSION");
            m.SetColor("_BaseColor", color * 0.4f);
            m.SetColor("_EmissionColor", color * intensity);
            m.enableInstancing = true;
            cache[key] = m;
            return m;
        }

        public static Material Particle(bool additive)
        {
            string key = additive ? "PA" : "PS";
            Material m;
            if (cache.TryGetValue(key, out m) && m != null) return m;
            m = Base(additive ? "Base_ParticleAdd" : "Base_Particle", "Universal Render Pipeline/Particles/Unlit");
            m.SetTexture("_BaseMap", SoftCircle());
            cache[key] = m;
            return m;
        }

        public static Material Sky()
        {
            return Base("Base_Sky", "Skybox/Procedural");
        }

        public static Texture2D SoftCircle()
        {
            if (softCircle != null) return softCircle;
            const int n = 64;
            softCircle = new Texture2D(n, n, TextureFormat.RGBA32, false);
            softCircle.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 31.5f;
                    float a = Mathf.Clamp01(1f - d);
                    softCircle.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            softCircle.Apply();
            return softCircle;
        }
    }
}
