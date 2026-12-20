using UnityEngine;

namespace LastResort.Feedback
{
    /// <summary>
    /// Anel que cresce no chão e some (fatia 4.3d): mostra onde uma fusão disparou (Revide, Lâmina fantasma, Armadura, Eco).
    /// Só desenha; usa o material do golpe do jogador, pintado por MaterialPropertyBlock (sem procurar shader em tempo de execução).
    /// </summary>
    public sealed class FusionPulse : MonoBehaviour
    {
        const int Points = 28;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        LineRenderer line;
        MaterialPropertyBlock block;
        float radius, life, age;
        Color color;

        /// <summary>Cria um anel em <paramref name="position"/> que cresce até <paramref name="radius"/> em <paramref name="seconds"/>.</summary>
        public static FusionPulse Spawn(Material material, Vector3 position, float radius, Color color, float seconds = 0.35f)
        {
            if (material == null) return null;
            var go = new GameObject("FusaoAnel");
            go.transform.position = new Vector3(position.x, position.y + 0.1f, position.z);
            var pulse = go.AddComponent<FusionPulse>();
            pulse.radius = radius;
            pulse.life = Mathf.Max(0.05f, seconds);
            pulse.color = color;
            pulse.line = go.AddComponent<LineRenderer>();
            pulse.line.useWorldSpace = false;
            pulse.line.loop = true;
            pulse.line.positionCount = Points;
            pulse.line.sharedMaterial = material;
            pulse.line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pulse.line.receiveShadows = false;
            pulse.line.alignment = LineAlignment.TransformZ;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            pulse.block = new MaterialPropertyBlock();
            pulse.Apply(0f);
            return pulse;
        }

        void Update()
        {
            age += Time.unscaledDeltaTime;
            float t = age / life;
            if (t >= 1f) { Destroy(gameObject); return; }
            Apply(t);
        }

        void Apply(float t)
        {
            float r = Mathf.Lerp(0.2f, radius, 1f - (1f - t) * (1f - t));
            for (int i = 0; i < Points; i++)
            {
                float a = i / (float)Points * Mathf.PI * 2f;
                line.SetPosition(i, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f));
            }
            line.widthMultiplier = Mathf.Lerp(0.18f, 0.04f, t);
            block.SetColor(BaseColorId, new Color(color.r, color.g, color.b, 1f - t));
            line.SetPropertyBlock(block);
        }
    }
}
