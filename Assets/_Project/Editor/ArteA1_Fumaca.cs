using System.Collections.Generic;
using System.Linq;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Player;
using LastResort.Room;
using LastResort.Style;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Fumaça da prova de arte (sem <c>-quit</c>): números do Civil iguais aos de antes, golpe real medido em jogo com o modelo novo,
    /// contagem da sala na hora da morte, corpo no chão sem colisor que some depois, filtro que troca suavemente e câmera que volta.
    /// </summary>
    public static partial class ArteA1
    {
        public static void SmokeTest() => RunScript("ArteA1", 170f, SmokeScript);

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
            ArtProof.Set(false);
            yield return 0.4f;
            Expect(errors, bridge.Look.Filter > 0.2f && bridge.Look.Filter < 0.95f, "A troca devia ser gradual: " + bridge.Look.Filter);
            yield return 1.6f;
            Expect(errors, bridge.Look.Filter == 0f, "A troca não terminou: " + bridge.Look.Filter);
            Expect(errors, Mathf.Abs(Camera.main.orthographicSize - 6.5f) < 0.01f, "Câmera do jogo: " + Camera.main.orthographicSize);
            ArtProof.Set(true);
            yield return 1f;

            // Morte: o corpo fica, sem colisor, e some sozinho.
            foe.Combatant.ReceiveHit(new HitInfo(Team.Player, 1000, Vector3.forward, 5f, "fumaca"));
            yield return 3f;
            Expect(errors, foe == null, "O inimigo devia ter saído da cena como sempre");
            Expect(errors, bridge != null && bridge.Act == CharacterAct.Dead && bridge.GetComponentsInChildren<Collider>().Length == 0, "O corpo devia estar no chão, sem colisor");
            if (bridge != null) Expect(errors, bridge.Animator.GetBoneTransform(HumanBodyBones.Head).position.y < 0.5f, "O corpo não caiu: cabeça a " + bridge.Animator.GetBoneTransform(HumanBodyBones.Head).position.y);
            Expect(errors, director.EnemiesLeft == 4 && Civilians.Length == 4, "Onda 2 devia ter 4 Civis: " + director.EnemiesLeft + "/" + Civilians.Length);
            yield return 4.8f;
            Expect(errors, bridge == null, "O corpo devia ter sumido");
            foreach (float wait in Steps(PlayerScript(errors, player))) yield return wait;
        }

        internal static IEnumerable<float> Steps(IEnumerator<float> steps) { while (steps.MoveNext()) yield return steps.Current; }

        const float RunMeters = 4.6f; // 0,75 s de corrida

        /// <summary>Metros livres de parede e bloco a partir de um ponto, na direção do comando (até 5).</summary>
        static float Free(Vector3 at, Vector2 move, Vector3 view)
        {
            Vector3 chest = new Vector3(at.x, 0.6f, at.z), way = CombatMath.CameraRelative(move, view);
            bool Solid(Collider c) => c.GetComponentInParent<Combatant>() == null;
            if (Physics.OverlapSphere(chest, 0.5f, ~0, QueryTriggerInteraction.Ignore).Any(Solid)) return 0f;
            var walls = Physics.SphereCastAll(chest, 0.5f, way, 5f, ~0, QueryTriggerInteraction.Ignore).Where(h => Solid(h.collider)).ToArray();
            return walls.Length == 0 ? 5f : walls.Min(h => h.distance);
        }

        /// <summary>Corre nas quatro direções olhando para o mesmo lado: passo para o lado certo e pé sem patinar.</summary>
        static IEnumerator<float> RunScript(List<string> errors, PlayerController player, EnemyBrain foe)
        {
            var bridge = player.GetComponentInChildren<CharacterAnimator>();
            var animator = bridge.Animator;
            var input = player.GetComponentInChildren<PlayerInputReader>();
            // O ponto mais aberto da sala: cada corrida (uns 4,5 m) passa por ele no meio do caminho, sem chegar a parede ou pilar.
            // Medido com a física, que é o que segura o jogador: a borda da NavMesh já apontou um ponto dentro de um bloco.
            Vector3 view = Camera.main.transform.forward, middle = player.transform.position;
            float open = -1f;
            for (int x = -7; x <= 7; x++)
                for (int z = -7; z <= 7; z++)
                {
                    if (!UnityEngine.AI.NavMesh.SamplePosition(new Vector3(x, 0f, z), out var spot, 0.5f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                    var at = new Vector3(spot.position.x, player.transform.position.y, spot.position.z);
                    float free = Mathf.Min(Free(at, Vector2.up, view), Free(at, Vector2.down, view), Free(at, Vector2.left, view), Free(at, Vector2.right, view));
                    if (free > open) { open = free; middle = at; }
                }
            Expect(errors, open >= RunMeters * 0.5f, "Sem espaço para correr na sala: " + open);
            // O alvo parado fica entre duas direções de corrida (elas são diagonais no mundo), fora do caminho das quatro.
            foe.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(middle + new Vector3(3f, 0f, 0f));
            string room = Object.FindAnyObjectByType<RoomLoader>().Current.DisplayName;
            // Correr nas quatro direções olhando para o mesmo lado.
            foreach (var (name, move) in new[] { ("frente", Vector2.up), ("trás", Vector2.down), ("direita", Vector2.right), ("esquerda", Vector2.left) })
            {
                Vector3 way = CombatMath.CameraRelative(move, Camera.main.transform.forward);
                player.GetComponent<CharacterController>().enabled = false;
                player.transform.position = middle - way * (RunMeters * 0.5f);
                player.GetComponent<CharacterController>().enabled = true;
                input.Script(move, Vector2.up);
                yield return 0.35f;
                var left = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                var right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
                Vector3 lastLeft = left.position, lastRight = right.position, lastRoot = player.transform.position, slide = Vector3.zero, travel = Vector3.zero;
                float until = Time.unscaledTime + 0.4f, planted = 0f;
                while (Time.unscaledTime < until)
                {
                    yield return 0f;
                    Vector3 l = left.position, r = right.position, root = player.transform.position;
                    bool useLeft = l.y < r.y;
                    if (Mathf.Min(l.y, r.y) - root.y < 0.145f) { slide += useLeft ? l - lastLeft : r - lastRight; travel += root - lastRoot; planted += Time.deltaTime; }
                    lastLeft = l; lastRight = r; lastRoot = root;
                }
                Vector3 local = bridge.transform.InverseTransformDirection(travel).normalized;
                float x = animator.GetFloat(CharacterAnimator.MoveX), z = animator.GetFloat(CharacterAnimator.MoveZ);
                float share = Vector3.Dot(slide, travel.normalized) / Mathf.Max(0.01f, travel.magnitude);
                Debug.Log($"[ArteA1] {room} (abertura {open:F1} m) correr {name}: {bridge.Act}, passo lado {x:F2} frente {z:F2}, corpo {local.x:F2}/{local.z:F2}, pé apoiado escorrega {share * 100f:F0}% do caminho ({planted:F2} s)");
                Expect(errors, bridge.Act == CharacterAct.Move && Mathf.Abs(x - move.x) < 0.25f && Mathf.Abs(z - move.y) < 0.25f, "Passo errado ao correr para " + name + " em " + room + ": " + bridge.Act + " " + x + "/" + z);
                Expect(errors, share < 0.25f, "O pé patina ou o passo está invertido ao correr para " + name + ": " + share);
            }
        }

        /// <summary>Os Civis mortos pelo roteiro deixam canos, e quem corre por cima pega um: o que se mede daqui em diante são os punhos.</summary>
        static IEnumerator<float> BareHands(PlayerController player)
        {
            foreach (var item in FloorWeapon.All.ToArray()) Object.Destroy(item.gameObject);
            yield return 0.3f; // um cano já no ar chega à mão antes
            player.SetWeapon(Resources.Load<ArtProofKit>(ArtProof.KitPath).weapon);
        }

        /// <summary>O protagonista com os punhos: resposta no mesmo quadro, passo para o lado certo, sem patinar, queda no chão.</summary>
        static IEnumerator<float> PlayerScript(List<string> errors, PlayerController player)
        {
            foreach (float wait in Steps(BareHands(player))) yield return wait;
            var tuning = player.Tuning;
            var hit = tuning.attack;
            Expect(errors, (hit.timing.windup, hit.timing.active, hit.timing.recovery, hit.damage) == (0.11f, 0.08f, 0.24f, 16), "Primeiro soco mudou");
            Expect(errors, tuning.dodgeDuration == 0.25f, "Esquiva do jogador mudou: " + tuning.dodgeDuration);
            var bridge = player.GetComponentInChildren<CharacterAnimator>();
            Expect(errors, bridge != null && !bridge.Look.HasShadow, "O jogador devia estar com o modelo, sem sombra");
            if (bridge == null) yield break;
            Expect(errors, !player.transform.Find("Corpo").GetComponentsInChildren<Renderer>().Any(r => r.enabled), "A cápsula do jogador continua à mostra");
            Expect(errors, bridge.GetComponentsInChildren<Collider>().Length == 0, "O modelo do jogador trouxe colisor");

            var foes = Civilians;
            for (int i = 1; i < foes.Length; i++) foes[i].Combatant.ReceiveHit(new HitInfo(Team.Player, 1000, Vector3.forward, 0f, "fumaca"));
            var foe = foes[0];
            foe.enabled = false; // alvo parado
            var input = player.GetComponentInChildren<PlayerInputReader>();
            var animator = bridge.Animator;

            foreach (float wait in Steps(RunScript(errors, player, foe))) yield return wait;
            foreach (float wait in Steps(BareHands(player))) yield return wait;

            // Golpe: clipe no ponto do combate, mesma duração, mesmo dano, no mesmo quadro do comando.
            input.Script(Vector2.zero, Vector2.up);
            yield return 0.3f;
            foe.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(player.transform.position + player.transform.forward * 1.1f);
            string strikeTime = CharacterAnimator.StrikeParameter(player.StrikeClip);
            yield return 0.1f;
            int before = foe.Combatant.Health.Current, wrong = 0;
            input.ScriptAttack();
            float started = -1f, total = 0f, slowest = 0f, limit = Time.unscaledTime + 3f;
            while (Time.unscaledTime < limit)
            {
                yield return 0f;
                if (player.Phase == AttackPhase.Idle) { if (started >= 0f) { total = Time.time - started; break; } continue; }
                if (started < 0f) started = Time.time;
                slowest = Mathf.Max(slowest, Time.deltaTime);
                float want = StrikeClipTime.Evaluate(player.Phase, player.PhaseProgress);
                if (bridge.Act != CharacterAct.Strike || Mathf.Abs(animator.GetFloat(strikeTime) - want) > 1e-3f) wrong++;
            }
            Debug.Log($"[ArteA1] golpe do jogador: {total:F3} s, dano {before - foe.Combatant.Health.Current}, quadros fora {wrong}");
            Expect(errors, started >= 0f && Mathf.Abs(total - 0.43f) <= slowest * 2f + 0.005f, "Duração do golpe do jogador: " + total);
            Expect(errors, before - foe.Combatant.Health.Current == 16, "O primeiro soco devia tirar 16: " + (before - foe.Combatant.Health.Current));
            Expect(errors, wrong == 0, "Clipe do jogador fora do ponto em " + wrong + " quadros");

            // Esquiva pela tecla de verdade.
            // Em batch o Editor não tem foco: sem isto o Input System descarta os eventos do teclado virtual.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keys = InputSystem.AddDevice<Keyboard>("arte-teclas");
            yield return 0.3f;
            input.Script(Vector2.right, Vector2.up);
            InputSystem.QueueStateEvent(keys, new KeyboardState(Key.Space));
            started = -1f; total = 0f; wrong = 0; slowest = 0f; limit = Time.unscaledTime + 2f;
            while (Time.unscaledTime < limit)
            {
                yield return 0f;
                if (!player.IsDodging) { if (started >= 0f) { total = Time.time - started; break; } continue; }
                if (started < 0f) started = Time.time;
                slowest = Mathf.Max(slowest, Time.deltaTime);
                if (bridge.Act != CharacterAct.Dodge || Mathf.Abs(animator.GetFloat(CharacterAnimator.DodgeTime) - player.DodgeProgress) > 1e-3f) wrong++;
            }
            InputSystem.QueueStateEvent(keys, new KeyboardState());
            Debug.Log($"[ArteA1] esquiva do jogador: {total:F3} s, quadros fora {wrong}");
            Expect(errors, started >= 0f && Mathf.Abs(total - 0.25f) <= slowest * 2f + 0.005f, "Duração da esquiva: " + total);
            Expect(errors, wrong == 0, "Esquiva fora do ponto em " + wrong + " quadros");

            // F1 de verdade: a tecla alterna o filtro.
            bool filter = ArtProof.FilterOn;
            InputSystem.QueueStateEvent(keys, new KeyboardState(Key.F1));
            yield return 0.2f;
            Expect(errors, ArtProof.FilterOn != filter, "F1 não alternou o filtro");
            InputSystem.RemoveDevice(keys);

            // Morte: quem cai é o clipe, o corpo do combate só gira por baixo.
            input.Script(Vector2.zero, Vector2.up);
            yield return 0.3f;
            player.Combatant.GodMode = false;
            player.Combatant.ExternalInvulnerable = false;
            player.Combatant.ReceiveHit(new HitInfo(Team.Enemy, 5000, Vector3.forward, 0f, "fumaca"));
            Expect(errors, player.IsDead, "O jogador devia ter morrido");
            yield return 1.5f;
            var head = animator.GetBoneTransform(HumanBodyBones.Head).position;
            Expect(errors, bridge.Act == CharacterAct.Dead && head.y > 0f && head.y < 0.6f && Vector3.Dot(bridge.transform.up, Vector3.up) > 0.99f, "O protagonista não caiu direito: cabeça a " + head.y);
        }
    }
}
