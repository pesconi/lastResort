using System.Collections.Generic;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Feedback;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// Mancha de fogo no chão (3.7f). Aviso: anel azul-claro com um miolo que enche; depois acende (laranja, tremulando) e fere
    /// quem estiver dentro, no ritmo do tempo intocável de quem foi ferido. Reaproveita o ciclo das placas do chefão
    /// (<see cref="TrapCycle"/>): aviso, aceso e fim.
    /// </summary>
    public sealed class FirePatch : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly float NeverIdle = 1e6f;

        FireField field;
        TrapCycle cycle;
        Transform ring, fill, flame;
        readonly List<Renderer> ringParts = new List<Renderer>();
        Renderer fillR, flameR;
        MaterialPropertyBlock block;
        readonly Collider[] found = new Collider[8];
        bool ignited, extinguished;

        public object Owner { get; private set; }
        public TrapState State => cycle.State;
        public bool IsLive => !extinguished;
        public int HitsDealt { get; private set; }
        public float Radius => field.Tuning.radius;

        public static FirePatch Create(FireField field, Vector3 position, object owner)
        {
            var go = new GameObject("Mancha de fogo");
            go.transform.position = position;
            var patch = go.AddComponent<FirePatch>();
            patch.field = field;
            patch.Owner = owner;
            patch.Build();
            return patch;
        }

        void Build()
        {
            var t = field.Tuning;
            cycle = new TrapCycle(0f);
            float d = t.radius * 2f;
            // Anel de 24 segmentos, miolo que enche (aviso) e chama (aceso).
            ring = new GameObject("Anel").transform;
            ring.SetParent(transform, false);
            const int Segments = 24;
            float chord = 2f * Mathf.PI * (t.radius - 0.06f) / Segments * 1.08f;
            for (int i = 0; i < Segments; i++)
            {
                float a = i * Mathf.PI * 2f / Segments;
                var seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                seg.name = "Trecho";
                Destroy(seg.GetComponent<Collider>());
                seg.transform.SetParent(ring, false);
                seg.transform.localPosition = new Vector3(Mathf.Sin(a) * (t.radius - 0.06f), 0.03f, Mathf.Cos(a) * (t.radius - 0.06f));
                seg.transform.localRotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg + 90f, 0f);
                seg.transform.localScale = new Vector3(0.12f, 0.02f, chord);
                var sr = seg.GetComponent<Renderer>();
                sr.sharedMaterial = field.WarnMaterial;
                sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                sr.receiveShadows = false;
                ringParts.Add(sr);
            }
            fill = Disc("Miolo", 0.04f, 0.01f, field.WarnMaterial, out fillR);
            flame = Disc("Chama", 0.05f, d - 0.1f, field.FireMaterial, out flameR);
            flame.gameObject.SetActive(false);
            block = new MaterialPropertyBlock();
        }

        Transform Disc(string name, float height, float diameter, Material material, out Renderer renderer)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, height, 0f);
            go.transform.localScale = new Vector3(diameter, 0.005f, diameter);
            renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go.transform;
        }

        void Update()
        {
            if (extinguished) return;
            var t = field.Tuning;
            cycle.Tick(Time.deltaTime, NeverIdle, t.warnSeconds, t.burnSeconds);
            switch (cycle.State)
            {
                case TrapState.Warn:
                    float fillSize = Mathf.Max(0.01f, (t.radius * 2f - 0.24f) * cycle.Progress);
                    fill.localScale = new Vector3(fillSize, 0.005f, fillSize);
                    foreach (var part in ringParts) Paint(part, t.warnColor, t.glow * (0.6f + 0.4f * Mathf.Sin(Time.time * 18f)));
                    Paint(fillR, t.warnColor, t.glow * 0.7f);
                    break;
                case TrapState.Active:
                    if (!ignited) Ignite();
                    float flicker = 0.85f + 0.15f * Mathf.Sin(Time.time * 23f) + 0.05f * Mathf.Sin(Time.time * 57f);
                    float size = (t.radius * 2f - 0.1f) * (0.96f + 0.04f * flicker);
                    flame.localScale = new Vector3(size, 0.005f, size);
                    Paint(flameR, t.fireColor, t.glow * flicker);
                    Burn();
                    break;
                default:
                    Extinguish();
                    break;
            }
        }

        void Ignite()
        {
            ignited = true;
            ring.gameObject.SetActive(false);
            fill.gameObject.SetActive(false);
            flame.gameObject.SetActive(true);
            AudioService.Play(SoundCue.FireIgnite);
        }

        void Burn()
        {
            var t = field.Tuning;
            int n = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * 0.5f, t.radius, found, field.Targets,
                QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                if (!CombatantRegistry.TryGet(found[i], out var target) || target.Team != Team.Player) continue;
                Vector3 away = target.transform.position - transform.position;
                away.y = 0f;
                var hit = new HitInfo(Team.Enemy, t.damage, away.sqrMagnitude > 0.0001f ? away.normalized : Vector3.forward,
                    t.knockback, FireField.SourceName);
                // O tempo intocável do combatente decide quando o próximo acerto vale.
                if (target.ReceiveHit(hit)) { HitsDealt++; field.HitsDealt++; }
            }
        }

        void Paint(Renderer r, Color color, float glow)
        {
            r.GetPropertyBlock(block);
            block.SetColor(BaseColorId, color);
            block.SetColor(EmissionId, color * glow);
            r.SetPropertyBlock(block);
        }

        /// <summary>Apaga a mancha agora.</summary>
        public void Extinguish()
        {
            if (extinguished) return;
            extinguished = true;
            if (field != null) field.Forget(this);
            Destroy(gameObject);
        }
    }
}
