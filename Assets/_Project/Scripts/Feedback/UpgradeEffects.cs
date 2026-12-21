using System.Collections.Generic;
using LastResort.Core;
using LastResort.Data;
using LastResort.Player;
using UnityEngine;

namespace LastResort.Feedback
{
    /// <summary>
    /// Efeito visível das melhorias da tentativa: o golpe ganha um arco colorido (roxo) com o alcance e a abertura reais,
    /// e a esquiva deixa rastro (ciano; verde para as melhorias do corpo). Quanto mais melhorias do grupo, mais forte.
    /// Cores longe do laranja dos projéteis e do vermelho dos avisos. Zera quando a tentativa recomeça (a lista fica vazia
    /// e o jogador novo nasce sem o componente ligado). Só desenha: nenhum número de combate passa por aqui.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UpgradeEffects : MonoBehaviour
    {
        const int ArcPoints = 24;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        PlayerController player;
        LineRenderer arc;
        TrailRenderer trail;
        Material lineMaterial;
        bool ownsMaterial;
        MaterialPropertyBlock block;
        int attackCount, dodgeCount, bodyCount;
        Color arcColor, trailColor;

        public bool SwingEffectOn => attackCount > 0;
        public bool DodgeEffectOn => dodgeCount + bodyCount > 0;
        public int AttackCount => attackCount;
        public int DodgeCount => dodgeCount;
        public int BodyCount => bodyCount;
        public Color ArcColor => arcColor;
        public Color TrailColor => trailColor;
        public bool ArcVisible => arc != null && arc.enabled;
        public bool TrailEmitting => trail != null && trail.emitting;

        /// <summary>Conta as melhorias por grupo e refaz cores e tamanhos.</summary>
        public void Refresh(PlayerController owner, IReadOnlyList<UpgradeData> upgrades)
        {
            player = owner;
            Count(upgrades, out attackCount, out dodgeCount, out bodyCount);
            EnsureParts();

            float attackStrength = Mathf.Clamp01(attackCount / 6f);
            arcColor = Color.Lerp(Color.Lerp(UpgradeInfo.AttackColor, Color.white, 0.25f), UpgradeInfo.AttackColor, attackStrength);
            arc.widthMultiplier = 0.07f + 0.08f * attackStrength;
            Paint(arc, arcColor);

            // Esquiva e corpo dividem o rastro: o que tem mais melhorias manda na cor.
            Color target = dodgeCount >= bodyCount ? UpgradeInfo.DodgeColor : UpgradeInfo.BodyColor;
            float strength = Mathf.Clamp01((dodgeCount + bodyCount) / 6f);
            trailColor = target;
            trail.time = 0.3f + 0.25f * strength;
            trail.widthMultiplier = 0.7f + 0.4f * strength;
            trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
            Paint(trail, target);
            trail.Clear();

            // Tinge o golpe base, sem tocar no material compartilhado.
            var swing = player != null ? player.SwingVisual : null;
            if (swing != null && swing.TryGetComponent<Renderer>(out var r))
            {
                block ??= new MaterialPropertyBlock();
                block.SetColor(BaseColorId, attackCount > 0 ? Color.Lerp(new Color(1f, 1f, 0.85f), arcColor, 0.6f) : new Color(1f, 1f, 0.85f));
                r.SetPropertyBlock(block);
            }
            UpdateParts();
        }

        /// <summary>Conta as melhorias de cada grupo (cada número que ela muda conta uma vez).</summary>
        public static void Count(IReadOnlyList<UpgradeData> upgrades, out int attack, out int dodge, out int body)
        {
            attack = dodge = body = 0;
            if (upgrades == null) return;
            foreach (var u in upgrades)
            {
                if (u == null) continue;
                foreach (var m in u.modifiers)
                {
                    // Só conta o que melhora: o lado ruim de uma troca não liga efeito.
                    bool up = m.operation == UpgradeOperation.Multiply ? m.value > 1f : m.value > 0f;
                    bool good = up == IsHigherBetter(m.stat);
                    if (!good) continue;
                    switch (UpgradeInfo.CategoryOf(m.stat))
                    {
                        case UpgradeCategory.Attack: attack++; break;
                        case UpgradeCategory.Dodge: dodge++; break;
                        default: body++; break;
                    }
                }
            }
        }

        static bool IsHigherBetter(UpgradeStat stat) =>
            stat != UpgradeStat.AttackWindup && stat != UpgradeStat.AttackRecovery
            && stat != UpgradeStat.DodgeCooldown && stat != UpgradeStat.StaggerTime;

        void EnsureParts()
        {
            if (lineMaterial == null)
            {
                // Usa o material do golpe (já no jogo, sem procurar shader em tempo de execução) e pinta por MaterialPropertyBlock.
                var swingRenderer = player != null && player.SwingVisual != null ? player.SwingVisual.GetComponent<Renderer>() : null;
                lineMaterial = swingRenderer != null ? swingRenderer.sharedMaterial : new Material(Shader.Find("Sprites/Default"));
                ownsMaterial = swingRenderer == null;
            }
            if (arc == null)
            {
                var go = new GameObject("EfeitoGolpe");
                go.transform.SetParent(transform, false);
                arc = go.AddComponent<LineRenderer>();
                arc.useWorldSpace = false;
                arc.positionCount = ArcPoints;
                arc.sharedMaterial = lineMaterial;
                arc.numCapVertices = 4;
                arc.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                arc.receiveShadows = false;
                arc.alignment = LineAlignment.TransformZ;
                arc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                arc.enabled = false;
            }
            if (trail == null)
            {
                var go = new GameObject("EfeitoEsquiva");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, 0.15f, 0f);
                trail = go.AddComponent<TrailRenderer>();
                trail.sharedMaterial = lineMaterial;
                trail.minVertexDistance = 0.05f;
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                trail.receiveShadows = false;
                trail.alignment = LineAlignment.View;
                trail.emitting = false;
            }
        }

        void Paint(Renderer target, Color color)
        {
            var b = new MaterialPropertyBlock();
            b.SetColor(BaseColorId, color);
            target.SetPropertyBlock(b);
        }

        void Update() => UpdateParts();

        void UpdateParts()
        {
            if (player == null || arc == null) return;
            // Arco: aparece só enquanto o golpe está na janela de impacto, com o alcance e a abertura de agora.
            bool swinging = player.SwingVisual != null && player.SwingVisual.activeSelf;
            bool show = attackCount > 0 && swinging;
            if (show) RebuildArc();
            arc.enabled = show;
            trail.emitting = (dodgeCount + bodyCount) > 0 && player.IsDodging;
            if (!trail.emitting && !player.IsDodging) trail.autodestruct = false;
        }

        void RebuildArc()
        {
            var t = player.Tuning.attack;
            float radius = t.reach + t.radius;
            float half = t.arcDegrees * 0.5f * Mathf.Deg2Rad;
            for (int i = 0; i < ArcPoints; i++)
            {
                float a = Mathf.Lerp(-half, half, i / (float)(ArcPoints - 1));
                if (player.SwingAtTheEdge) radius = CombatMath.StrikeEdge(t.reach, t.radius, a);
                // Espaço local do filho (rodado em X): x = lado, y = para a frente (-z do filho vira z do jogador).
                arc.SetPosition(i, new Vector3(Mathf.Sin(a) * radius, Mathf.Cos(a) * radius, -0.05f));
            }
        }

        void OnDestroy()
        {
            if (ownsMaterial && lineMaterial != null) Destroy(lineMaterial);
        }
    }
}
