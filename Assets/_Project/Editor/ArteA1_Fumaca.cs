using System.Collections.Generic;
using System.Linq;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Room;
using LastResort.Style;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Fumaça da prova de arte (sem <c>-quit</c>): números do Civil iguais aos de antes, golpe real medido em jogo com o modelo novo,
    /// contagem da sala na hora da morte, corpo no chão sem colisor que some depois, filtro que troca suavemente e câmera que volta.
    /// </summary>
    public static partial class ArteA1
    {
        public static void SmokeTest() => RunScript("ArteA1", 110f, SmokeScript);

        static void Expect(List<string> errors, bool ok, string what) { if (!ok) errors.Add(what); }

        static IEnumerator<float> SmokeScript(List<string> errors)
        {
            var t = AssetDatabase.LoadAssetAtPath<EnemyTuning>("Assets/_Project/Dados/AjustesCivil.asset");
            var m = t.melee;
            Expect(errors, (m.timing.windup, m.timing.active, m.timing.recovery) == (0.55f, 0.12f, 0.7f), "Tempos do Civil mudaram");
            Expect(errors, (m.damage, m.reach, m.radius, m.arcDegrees, m.knockback, m.lungeDistance) == (12, 1f, 1f, 110f, 5f, 0.9f), "Golpe do Civil mudou");
            Expect(errors, (t.maxHealth, t.moveSpeed, t.attackRange, t.attackCooldown) == (40, 3.5f, 1.8f, 1.1f), "Vida, passo, alcance ou pausa do Civil mudaram");

            // Sala limpa: vitrine sem inimigos, porta aberta.
            var director = Object.FindAnyObjectByType<RoomDirector>();
            int stands = PersonLook.All.Count(l => l.name == "Vitrine");
            Expect(errors, stands == 4, "Esperava 4 Civis de vitrine, vi " + stands);
            Expect(errors, director.Status == RoomDirector.Outcome.Cleared && Civilians.Length == 0, "A sala limpa devia estar sem inimigos e com a porta aberta");

            NextRoom();
            yield return 1f;
            director = Object.FindAnyObjectByType<RoomDirector>();
            var player = Player;
            var civilians = Civilians;
            Expect(errors, civilians.Length == 3 && director.EnemiesLeft == 3, "Onda 1 devia ter 3 Civis: " + civilians.Length + "/" + director.EnemiesLeft);
            foreach (var c in civilians)
            {
                Expect(errors, c.GetComponentInChildren<CharacterAnimator>() != null, "Civil sem o modelo novo");
                Expect(errors, c.GetComponentsInChildren<Collider>().Length == 1, "O modelo trouxe colisor");
                Expect(errors, !c.transform.Find("Visual").GetComponentsInChildren<Renderer>().Any(r => r.enabled), "A forma cinza continua à mostra");
            }

            // Um golpe de verdade, do aviso ao fim: tempos medidos em jogo e o clipe no ponto que o combate manda.
            var foe = civilians[0];
            for (int i = 1; i < civilians.Length; i++) civilians[i].Combatant.ReceiveHit(new HitInfo(Team.Player, 1000, Vector3.forward, 0f, "fumaca"));
            Expect(errors, director.EnemiesLeft == 1, "A contagem da sala devia cair na hora da morte: " + director.EnemiesLeft);
            var bridge = foe.GetComponentInChildren<CharacterAnimator>();
            var acts = new HashSet<CharacterAct>();
            var spent = new float[4];
            int before = player.Combatant.Health.Current, mismatched = 0;
            var last = AttackPhase.Idle;
            float lastTime = Time.time, deadline = Time.unscaledTime + 25f, slowest = 0f;
            bool complete = false;
            while (Time.unscaledTime < deadline && !complete)
            {
                yield return 0f;
                float now = Time.time;
                if (last != AttackPhase.Idle) spent[(int)last] += now - lastTime;
                if (last != AttackPhase.Idle) slowest = Mathf.Max(slowest, now - lastTime);
                lastTime = now;
                acts.Add(bridge.Act);
                if (foe.Phase != AttackPhase.Idle)
                {
                    float want = StrikeClipTime.Evaluate(foe.Phase, foe.PhaseProgress);
                    if (bridge.Act != CharacterAct.Strike || Mathf.Abs(bridge.Animator.GetFloat(CharacterAnimator.StrikeTime) - want) > 1e-3f) mismatched++;
                }
                if (last == AttackPhase.Recovery && foe.Phase == AttackPhase.Idle) complete = true;
                last = foe.Phase;
            }
            float slack = slowest * 1.5f + 0.005f;
            string measured = $"aviso {spent[1]:F3}, impacto {spent[2]:F3}, recuperação {spent[3]:F3} (folga {slack:F3})";
            Debug.Log("[ArteA1] golpe medido: " + measured + "; ações vistas: " + string.Join(", ", acts));
            Expect(errors, complete, "O Civil não completou um golpe");
            Expect(errors, Mathf.Abs(spent[1] - 0.55f) <= slack && Mathf.Abs(spent[2] - 0.12f) <= slack && Mathf.Abs(spent[3] - 0.7f) <= slack, "Tempos do golpe em jogo: " + measured);
            Expect(errors, mismatched == 0, "Clipe fora do ponto do golpe em " + mismatched + " quadros");
            Expect(errors, before - player.Combatant.Health.Current == 12, "O golpe devia tirar 12: tirou " + (before - player.Combatant.Health.Current));
            Expect(errors, acts.Contains(CharacterAct.Move), "Não andou até o jogador");

            // Filtro: começa na sombra, troca aos poucos, chega à pessoa.
            Expect(errors, Mathf.Approximately(bridge.Look.Filter, 1f), "Devia nascer como sombra: " + bridge.Look.Filter);
            player.Combatant.GodMode = true;
            ArtProof.Set(false, true);
            yield return 0.4f;
            Expect(errors, bridge.Look.Filter > 0.2f && bridge.Look.Filter < 0.95f, "A troca devia ser gradual: " + bridge.Look.Filter);
            yield return 1.6f;
            Expect(errors, bridge.Look.Filter == 0f, "A troca não terminou: " + bridge.Look.Filter);
            Expect(errors, Mathf.Abs(Camera.main.orthographicSize - 6.5f) < 0.01f, "Câmera de perto: " + Camera.main.orthographicSize);
            ArtProof.Set(true, false);
            yield return 1f;
            Expect(errors, Mathf.Abs(Camera.main.orthographicSize - 8f) < 0.01f, "Câmera do jogo: " + Camera.main.orthographicSize);

            // Morte: o corpo fica, sem colisor, e some sozinho.
            foe.Combatant.ReceiveHit(new HitInfo(Team.Player, 1000, Vector3.forward, 5f, "fumaca"));
            yield return 3f;
            Expect(errors, foe == null, "O inimigo devia ter saído da cena como sempre");
            Expect(errors, bridge != null && bridge.Act == CharacterAct.Dead && bridge.GetComponentsInChildren<Collider>().Length == 0, "O corpo devia estar no chão, sem colisor");
            if (bridge != null) Expect(errors, bridge.Animator.GetBoneTransform(HumanBodyBones.Head).position.y < 0.5f, "O corpo não caiu: cabeça a " + bridge.Animator.GetBoneTransform(HumanBodyBones.Head).position.y);
            Expect(errors, director.EnemiesLeft == 4 && Civilians.Length == 4, "Onda 2 devia ter 4 Civis: " + director.EnemiesLeft + "/" + Civilians.Length);
            yield return 4.8f;
            Expect(errors, bridge == null, "O corpo devia ter sumido");
        }
    }
}
