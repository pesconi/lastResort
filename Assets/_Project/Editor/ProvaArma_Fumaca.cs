using System.Collections.Generic;
using System.Linq;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Feedback;
using LastResort.Hud;
using LastResort.Player;
using LastResort.Room;
using LastResort.Style;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Fumaça dos punhos (sem <c>-quit</c>), no atalho de arte e com o relógio fixo em 60 quadros: os três socos acertam um inimigo de verdade
    /// dentro do alcance e erram fora dele, a sequência emenda, espera e recomeça, e as fusões do golpe valem para o soco da vez. Depois, o cano e o rifle no chão.
    /// </summary>
    public static partial class ProvaArma
    {
        const float Dt = 1f / 60f;
        const int Plenty = 100000;

        public static void SmokeTest() => ArteA1.RunScript("ProvaArma", 300f, SmokeScript);

        static PlayerController Player => Object.FindAnyObjectByType<PlayerController>();
        static CivilianEnemy[] Foes => Object.FindObjectsByType<CivilianEnemy>().Where(c => !c.Combatant.IsDead).ToArray();

        /// <summary>Um golpe visto de fora: qual da sequência, quando começou e quanto dano saiu até o golpe seguinte.</summary>
        struct Seen
        {
            public int strike;
            public string clip;
            public float at;
            public int damage;
        }

        /// <summary>Sala vazia de ameaça: jogador num ponto aberto, inimigos de verdade parados e sem morrer.</summary>
        sealed class Ring
        {
            public PlayerController player;
            public PlayerInputReader input;
            public CharacterAnimator bridge;
            public List<CivilianEnemy> dummies;
            public Vector3 home;
            public Vector3 ahead = Vector3.forward;

            public CivilianEnemy Foe => dummies[0];
            public int Lost(int i = 0) => Plenty - dummies[i].Combatant.Health.Current;

            public Ring()
            {
                player = Player;
                input = player.GetComponentInChildren<PlayerInputReader>();
                bridge = player.GetComponentInChildren<CharacterAnimator>();
                player.Combatant.GodMode = true;
                foreach (var f in Object.FindObjectsByType<CombatFeedback>()) f.enabled = false; // o congelamento do impacto usa o relógio real
                dummies = Foes.ToList();
                foreach (var d in dummies)
                {
                    d.enabled = false;
                    d.GetComponent<NavMeshAgent>().enabled = false;
                }
                home = Open();
                Reset();
                Aim(ahead);
            }

            /// <summary>O ponto mais longe de parede e bloco.</summary>
            Vector3 Open()
            {
                Vector3 best = player.transform.position;
                float free = 0f;
                for (int x = -7; x <= 7; x++)
                    for (int z = -7; z <= 7; z++)
                    {
                        if (!NavMesh.SamplePosition(new Vector3(x, 0f, z), out var spot, 0.3f, NavMesh.AllAreas) || !NavMesh.FindClosestEdge(spot.position, out var edge, NavMesh.AllAreas)) continue;
                        if (edge.distance > free) { free = edge.distance; best = spot.position; }
                    }
                return new Vector3(best.x, player.transform.position.y, best.z);
            }

            public void Aim(Vector3 way, Vector2 move = default)
            {
                ahead = way;
                Vector3 view = CombatMath.Flatten(Camera.main.transform.forward), right = Vector3.Cross(Vector3.up, view);
                input.Script(move, new Vector2(Vector3.Dot(way, right), Vector3.Dot(way, view)));
            }

            public void Reset()
            {
                PlacePlayer(player, home);
                for (int i = 0; i < dummies.Count; i++)
                {
                    dummies[i].Combatant.Health.Reset(Plenty);
                    dummies[i].transform.position = home + new Vector3(100f + i * 5f, 0f, 0f);
                }
                Physics.SyncTransforms();
            }

            /// <summary>Põe um inimigo à frente do jogador, a tantos metros e de lado.</summary>
            public void Place(float distance, float side = 0f, int i = 0)
            {
                Vector3 at = player.transform.position;
                dummies[i].transform.position = new Vector3(at.x, dummies[i].transform.position.y, at.z) + ahead * distance + Vector3.Cross(Vector3.up, ahead) * side;
                Physics.SyncTransforms();
            }
        }

        static IEnumerable<float> Frames(int n) { for (int i = 0; i < n; i++) yield return 0f; }

        /// <summary>Aperta o ataque nestes quadros e anota cada golpe que sai.</summary>
        static IEnumerable<float> Watch(Ring ring, List<Seen> seen, int frames, System.Func<int, bool> press, System.Action<int> onStrike = null)
        {
            var was = AttackPhase.Idle;
            int strike = -1, lost = ring.Lost();
            for (int f = 0; f < frames; f++)
            {
                if (press(f)) ring.input.ScriptAttack();
                yield return 0f;
                var now = ring.player.Phase;
                if (now != AttackPhase.Idle && (was == AttackPhase.Idle || ring.player.Strike != strike || now == AttackPhase.Windup && was != AttackPhase.Windup))
                {
                    strike = ring.player.Strike;
                    seen.Add(new Seen { strike = strike, clip = ring.player.StrikeClip, at = f * Dt });
                    onStrike?.Invoke(strike);
                }
                was = now;
                if (seen.Count > 0 && ring.Lost() != lost)
                {
                    var last = seen[seen.Count - 1];
                    last.damage += ring.Lost() - lost;
                    seen[seen.Count - 1] = last;
                }
                lost = ring.Lost();
            }
        }

        static string Text(IEnumerable<Seen> seen) => string.Join(", ", seen.Select(s => $"{s.clip} em {s.at:F2} s ({s.damage})"));

        static IEnumerator<float> SmokeScript(List<string> errors)
        {
            void Expect(bool ok, string what) { if (!ok) errors.Add(what); }

            ArteA1.NextRoom();
            yield return 1f;
            Time.captureDeltaTime = Dt;
            var ring = new Ring();
            var player = ring.player;
            Expect(ring.dummies.Count >= 2, "Faltam inimigos na sala: " + ring.dummies.Count);

            // O protagonista novo, com os punhos, sem cano nem lâmina à mostra.
            var skins = ring.bridge.GetComponentsInChildren<SkinnedMeshRenderer>();
            Expect(ring.bridge.name == "ProtagonistaVisual", "Modelo do jogador: " + ring.bridge.name);
            Expect(skins.Single(s => s.name == "Cano").enabled == false && skins.Count(s => s.enabled) == 1, "Peças à mostra: " + string.Join(", ", skins.Where(s => s.enabled).Select(s => s.name)));
            var hud = Object.FindAnyObjectByType<CombatHud>();
            Expect(player.WeaponName == "Punhos" && hud.WeaponText == "Punhos" && hud.WeaponDrawing is FistGlyph, "HUD: " + hud.WeaponText + " / " + hud.WeaponDrawing);
            var strikes = Resources.Load<ArtProofKit>(ArtProof.KitPath).weapon.strikes;

            // Botão martelado: soco1, soco2, soco3 emendados e a sequência recomeça.
            ring.Reset();
            foreach (float w in Frames(20)) yield return w;
            ring.Place(1.1f);
            var seen = new List<Seen>();
            var clips = new List<string>();
            foreach (float w in Watch(ring, seen, 150, f => f % 8 == 0, s => { clips.Add(ring.bridge.Act + "/" + ring.player.StrikeClip); ring.Place(1.1f); })) yield return w;
            Debug.Log("[ProvaArma] martelando: " + Text(seen));
            Expect(seen.Take(6).Select(s => s.strike).SequenceEqual(new[] { 0, 1, 2, 0, 1, 2 }), "Sequência: " + Text(seen));
            if (seen.Count >= 4)
            {
                for (int i = 0; i < 3; i++) Expect(seen[i].damage == strikes[i].attack.damage, "Dano do " + strikes[i].clip + ": " + seen[i].damage);
                for (int i = 0; i < 2; i++)
                {
                    var t = strikes[i].attack.timing;
                    float want = t.windup + t.active + t.recovery * strikes[i].linkAt;
                    Expect(Mathf.Abs(seen[i + 1].at - seen[i].at - want) < 0.035f, $"Emenda depois do {strikes[i].clip}: {seen[i + 1].at - seen[i].at:F3} s, devia ser {want:F3}");
                }
                float cycle = seen[3].at - seen[0].at;
                Debug.Log($"[ProvaArma] ciclo {cycle:F2} s, {seen.Take(3).Sum(s => s.damage) / cycle:F1} de dano por segundo (lâmina {25f / 0.47f:F1})");
            }

            // Um só: volta ao parado e recomeça do primeiro. Dentro da tolerância depois do fim, segue a sequência.
            foreach (float w in Frames(90)) yield return w;
            Expect(player.Phase == AttackPhase.Idle && ring.bridge.Act == CharacterAct.Idle, "Devia estar parado: " + ring.bridge.Act);
            seen.Clear();
            foreach (float w in Watch(ring, seen, 110, f => f == 0 || f == 60)) yield return w;
            Expect(seen.Select(s => s.strike).SequenceEqual(new[] { 0, 0 }), "Socos separados deviam recomeçar: " + Text(seen));
            foreach (float w in Frames(60)) yield return w;
            seen.Clear();
            foreach (float w in Watch(ring, seen, 80, f => f == 0 || f == 32)) yield return w;
            Expect(seen.Select(s => s.strike).SequenceEqual(new[] { 0, 1 }), "Soco logo depois do fim devia seguir a sequência: " + Text(seen));
            // Um aperto adiantado (durante o primeiro soco) basta para o segundo.
            foreach (float w in Frames(60)) yield return w;
            seen.Clear();
            foreach (float w in Watch(ring, seen, 80, f => f == 0 || f == 6)) yield return w;
            Expect(seen.Select(s => s.strike).SequenceEqual(new[] { 0, 1 }), "Aperto adiantado devia guardar o segundo soco: " + Text(seen));

            // A esquiva corta a recuperação e recomeça a sequência.
            foreach (float w in Frames(60)) yield return w;
            seen.Clear();
            foreach (float w in Watch(ring, seen, 70, f => { if (f == 14) ring.input.ScriptDodge(); return f == 0 || f == 34; })) yield return w;
            Expect(seen.Select(s => s.strike).SequenceEqual(new[] { 0, 0 }), "Depois da esquiva devia ser o primeiro soco: " + Text(seen));

            // Alcance de cada soco, medido do centro do jogador no começo do golpe até o centro do inimigo.
            for (int which = 0; which < 3; which++)
            {
                float far = 0f, near = 0f;
                for (float d = 0.9f; d < 2.6f; d += 0.1f)
                {
                    ring.Reset();
                    foreach (float w in Frames(which == 0 ? 25 : 40)) yield return w;
                    int wanted = which;
                    float at = d;
                    seen.Clear();
                    foreach (float w in Watch(ring, seen, 20 + which * 18, f => f < 2 + which * 15 && f % 6 == 0, s => { if (s == wanted) ring.Place(at); })) yield return w;
                    bool hit = ring.Lost() == strikes[which].attack.damage;
                    if (hit) far = d; else if (near == 0f) near = d;
                    foreach (float w in Frames(30)) yield return w;
                }
                var a = strikes[which].attack;
                float radius = ring.Foe.GetComponent<CapsuleCollider>() != null ? ring.Foe.GetComponent<CapsuleCollider>().radius : 0.4f;
                float limit = a.reach + a.radius + a.lungeDistance + radius;
                Debug.Log($"[ProvaArma] alcance do {strikes[which].clip}: acerta até {far:F1} m, erra a partir de {near:F1} m (mão {a.reach + a.radius:F2} + avanço {a.lungeDistance:F2} + corpo do alvo {radius:F2} = {limit:F2})");
                Expect(far >= 1.1f && far <= limit + 0.01f && near > far && near - far < 0.11f, $"Alcance do {strikes[which].clip}: {far:F1} / {near:F1}, limite {limit:F2}");
            }

            foreach (float w in ArteA1.Steps(FusionScript(errors, ring))) yield return w;
            foreach (float w in ArteA1.Steps(FloorScript(errors, ring))) yield return w;
            foreach (float w in ArteA1.Steps(StainSmoke(errors))) yield return w;
            Time.captureDeltaTime = 0f;
        }

        /// <summary>As fusões que dependem do golpe, contra inimigos de verdade.</summary>
        static IEnumerator<float> FusionScript(List<string> errors, Ring ring)
        {
            var player = ring.player;
            var all = LoadAll<UpgradeData>("Assets/_Project/Dados/Fusoes").ToArray();
            var seen = new List<Seen>();
            void Use(params FusionEffect[] effects)
            {
                player.ApplyUpgrades(all.Where(u => effects.Contains(u.fusionEffect)).ToList());
                ring.Reset();
            }

            // Eco: 60% de novo em cada soco, mesmo quando o seguinte emenda antes da hora do eco.
            Use(FusionEffect.Eco);
            var tuning = player.Fusions.Tuning;
            foreach (float w in Frames(60)) yield return w;
            foreach (float w in Watch(ring, seen, 75, f => f < 34 && f % 8 == 0, _ => ring.Place(1.0f))) yield return w;
            int want = new[] { 16, 16, 28 }.Sum(d => d + Mathf.Max(1, Mathf.RoundToInt(d * tuning.ecoFraction)));
            if (ring.Lost() != want) errors.Add("Eco: sequência causou " + ring.Lost() + ", devia ser " + want + " | " + Text(seen));

            // Combo: soco que acerta recupera mais depressa, e o ciclo encurta.
            Use(FusionEffect.Combo);
            foreach (float w in Frames(60)) yield return w;
            seen.Clear();
            foreach (float w in Watch(ring, seen, 120, f => f % 6 == 0, _ => ring.Place(1.0f))) yield return w;
            float cycle = seen.Count > 3 ? seen[3].at - seen[0].at : 9f;
            Debug.Log($"[ProvaArma] Combo: ciclo {cycle:F2} s");
            if (cycle > 0.92f) errors.Add("Combo: ciclo de " + cycle);

            // Corrida: o bônus é do soco que sai depois da esquiva, só dele.
            Use(FusionEffect.Corrida);
            foreach (float w in Frames(90)) yield return w;
            ring.input.ScriptDodge();
            foreach (float w in Frames(30)) yield return w;
            seen.Clear();
            foreach (float w in Watch(ring, seen, 60, f => f == 0 || f == 8, _ => ring.Place(1.0f))) yield return w;
            if (seen.Count != 2 || seen[0].damage != Mathf.RoundToInt(16 * (1f + tuning.corridaBonus)) || seen[1].damage != 16) errors.Add("Corrida: " + Text(seen));

            // Ceifa: um soco que pega dois devolve a esquiva.
            Use(FusionEffect.Ceifa);
            foreach (float w in Frames(90)) yield return w;
            ring.input.ScriptDodge();
            foreach (float w in Frames(18)) yield return w;
            float before = player.DodgeReadiness;
            ring.Place(0.95f, -0.45f);
            ring.Place(0.95f, 0.45f, 1);
            ring.input.ScriptAttack();
            foreach (float w in Frames(14)) yield return w;
            if (before > 0.95f || player.DodgeReadiness < 0.99f) errors.Add($"Ceifa: esquiva {before:F2} antes, {player.DodgeReadiness:F2} depois; acertos {ring.Lost()} e {ring.Lost(1)}");
            Use();
        }
    }
}
