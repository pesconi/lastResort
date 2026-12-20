using System.Collections.Generic;
using LastResort.Data;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LastResort.Room
{
    /// <summary>
    /// Aplica a <see cref="SectorLook"/> do setor à cena já carregada: luzes de poça, névoa, ambiente e as superfícies da casca
    /// ("Arena"). Cria cópias dos materiais (nunca altera o asset); cada cena carrega só um setor, então basta aplicar uma vez.
    /// </summary>
    public static class SectorLookApplier
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public static void Apply(SectorLook look)
        {
            if (look == null || !look.enabled) return;
            RenderSettings.ambientLight = look.ambient;
            RenderSettings.fogColor = look.fog;
            var camera = Camera.main;
            if (camera != null) camera.backgroundColor = look.fog;

            var visual = GameObject.Find("Visual");
            if (visual != null && visual.TryGetComponent<Volume>(out var volume))
            {
                var profile = volume.profile; // cópia só desta cena; o asset não muda
                if (profile.TryGet<ColorAdjustments>(out var color))
                {
                    color.colorFilter.value = look.colorFilter;
                    color.saturation.value = look.saturation;
                }
                if (profile.TryGet<SplitToning>(out var split)) split.shadows.value = look.shadowTone;
            }

            var pools = GameObject.Find("Iluminacao");
            if (pools != null)
                foreach (var light in pools.GetComponentsInChildren<Light>(true)) Tint(light, look);
            var sun = GameObject.Find("Luz Direcional");
            if (sun != null && sun.TryGetComponent<Light>(out var sunLight)) Tint(sunLight, look);

            var copies = new Dictionary<Material, Material>();
            if (pools != null)
                foreach (var renderer in pools.GetComponentsInChildren<Renderer>(true)) Retint(renderer, copies, look.glowTint);
            var arena = GameObject.Find("Arena");
            if (arena != null)
                foreach (var renderer in arena.GetComponentsInChildren<Renderer>(true))
                    Retint(renderer, copies, IsGlow(renderer.sharedMaterial) ? look.glowTint : look.surfaceTint);
        }

        static void Tint(Light light, SectorLook look) => light.color = Color.Lerp(light.color, look.lightColor, look.lightMix);

        static bool IsGlow(Material material)
        {
            if (material == null) return false;
            string shader = material.shader.name;
            return shader.Contains("Unlit") || shader.Contains("Atmosfera");
        }

        static void Retint(Renderer renderer, Dictionary<Material, Material> copies, Color tint)
        {
            var shared = renderer.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < shared.Length; i++)
            {
                var original = shared[i];
                if (original == null || !original.HasProperty(BaseColor)) continue;
                if (!copies.TryGetValue(original, out var copy))
                {
                    copy = new Material(original) { name = original.name + " (setor)" };
                    var c = original.GetColor(BaseColor);
                    copy.SetColor(BaseColor, new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a));
                    copies[original] = copy;
                }
                shared[i] = copy;
                changed = true;
            }
            if (changed) renderer.sharedMaterials = shared;
        }
    }
}
