using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Feedback;
using LastResort.Player;
using LastResort.Room;
using LastResort.Style;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Fumaça e capturas do elenco no atalho de arte (sem <c>-quit</c>). A fumaça mede, em luta de verdade, os tempos do golpe de cada
    /// um, o clipe no ponto que o combate manda, a boca do cano no disparo, a contagem na hora da morte e o corpo no chão.
    /// </summary>
    public static partial class ArteA2a
    {
        const string CastCaptureDir = @"C:\Projects\lastResort-builds\capturas-arte-a2a";

        static readonly (Type brain, string model, AttackTiming timing, float distance)[] Fighters =
        {
            (typeof(ChaserEnemy), "PerseguidoraVisual", new AttackTiming(0.55f, 0.12f, 0.7f), 1.5f),
            (typeof(ShooterEnemy), "AtiradorVisual", new AttackTiming(0.6f, 0.05f, 0.4f), 6f),
            (typeof(RamEnemy), "ArieteVisual", new AttackTiming(0.95f, 0.45f, 1.2f), 4f),
            (typeof(WelderEnemy), "SoldadoraVisual", new AttackTiming(0.8f, 0.05f, 0.5f), 5f),
            (typeof(CivilianEnemy), "CivilVisual", new AttackTiming(0.55f, 0.12f, 0.7f), 1.3f),
        };

        static PlayerController Hero => Object.FindAnyObjectByType<PlayerController>();
        static EnemyBrain[] Alive => Object.FindObjectsByType<EnemyBrain>().Where(e => !e.Combatant.IsDead).ToArray();
        static void Kill(EnemyBrain foe) => foe.Combatant.ReceiveHit(new HitInfo(Team.Player, 1000, -foe.transform.forward, 2f, "fumaca"));

        public static void SmokeTest() => ArteA1.RunScript("ArteA2a", 150f, SmokeScript, onlyCivilians: false);

        static IEnumerator<float> SmokeScript(List<string> errors)
        {
            void Expect(bool ok, string what) { if (!ok) errors.Add(what); }

            var stands = PersonLook.All.Where(l => l.name == "Vitrine").ToArray();
            int kinds = stands.Select(l => l.GetComponent<CharacterAnimator>().Animator.runtimeAnimatorController).Distinct().Count();
            Expect(stands.Length == 5 && kinds == 5, "Vitrine devia ter um de cada: " + stands.Length + "/" + kinds);

            ArteA1.NextRoom();
            yield return 1f;
            var director = Object.FindAnyObjectByType<RoomDirector>();
            Expect(Alive.Length == 4 && director.EnemiesLeft == 4, "Onda 1 devia ter 4: " + Alive.Length + "/" + director.EnemiesLeft);
            foreach (var foe in Alive) Kill(foe);
            Expect(director.EnemiesLeft == 0 || director.EnemiesLeft == 5, "A contagem devia cair na hora da morte: " + director.EnemiesLeft);
            float patience = Time.unscaledTime + 10f;
            while (Alive.Length < 5 && Time.unscaledTime < patience) yield return 0.1f;
            var foes = Alive;
            foreach (var foe in foes) foe.enabled = false;
            Expect(foes.Length == 5 && foes.Select(f => f.GetType()).Distinct().Count() == 5, "Onda 2 devia ter um de cada: " + string.Join(", ", foes.Select(f => f.GetType().Name)));
            yield return 0.2f;

            foreach (var (brain, model, timing, distance) in Fighters)
            {
                var foe = foes.FirstOrDefault(f => f.GetType() == brain);
                if (foe == null) continue;
                var bridge = foe.GetComponentInChildren<CharacterAnimator>();
                Expect(bridge != null && bridge.name.StartsWith(model, StringComparison.Ordinal), brain.Name + " sem o modelo " + model);
                if (bridge == null) continue;
                Expect(foe.GetComponentsInChildren<Collider>().Length == 1, model + " trouxe colisor");
                var warning = foe.transform.Find("Aviso");
                var grey = foe.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled && !r.transform.IsChildOf(bridge.transform) && (warning == null || !r.transform.IsChildOf(warning))).Select(r => r.name).ToArray();
                Expect(grey.Length == 0, model + ": forma cinza à mostra: " + string.Join(", ", grey));
                Expect(Mathf.Approximately(bridge.Look.Filter, 1f), model + " devia nascer como sombra");

                Face(foe, distance);
                foe.enabled = true;
                var spent = new float[4];
                var last = AttackPhase.Idle;
                float lastTime = Time.time, slowest = 0f, deadline = Time.unscaledTime + 12f, mouth = 9f;
                int wrong = 0;
                bool complete = false;
                var muzzle = foe.transform.Find("Boca") ?? foe.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Boca");
                while (!complete && Time.unscaledTime < deadline)
                {
                    yield return 0f;
                    float now = Time.time;
                    if (last != AttackPhase.Idle) { spent[(int)last] += now - lastTime; slowest = Mathf.Max(slowest, now - lastTime); }
                    lastTime = now;
                    if (foe.Phase != AttackPhase.Idle)
                    {
                        float want = StrikeClipTime.Evaluate(foe.Phase, foe.PhaseProgress);
                        if (bridge.Act != CharacterAct.Strike || Mathf.Abs(bridge.Animator.GetFloat(CharacterAnimator.StrikeTime) - want) > 1e-3f) wrong++;
                    }
                    if (brain == typeof(ShooterEnemy) && muzzle != null && last == AttackPhase.Windup && foe.Phase != AttackPhase.Idle)
                        mouth = Mathf.Min(mouth, Vector3.Distance(GunTip(bridge.gameObject), muzzle.position));
                    if (last == AttackPhase.Recovery && foe.Phase == AttackPhase.Idle) complete = true;
                    last = foe.Phase;
                }
                float slack = slowest * 1.5f + 0.005f;
                string measured = $"{model}: aviso {spent[1]:F3}, impacto {spent[2]:F3}, recuperação {spent[3]:F3} (folga {slack:F3})";
                Debug.Log("[ArteA2a] " + measured + (mouth < 9f ? $"; boca do cano a {mouth:F3} m do ponto do tiro" : ""));
                Expect(complete, model + " não completou um golpe");
                Expect(Mathf.Abs(spent[1] - timing.windup) <= slack && Mathf.Abs(spent[2] - timing.active) <= slack && Mathf.Abs(spent[3] - timing.recovery) <= slack, "Tempos: " + measured);
                Expect(wrong == 0, model + ": clipe fora do ponto em " + wrong + " quadros");
                if (brain == typeof(ShooterEnemy)) Expect(mouth < 0.1f, "A boca do cano não encontra o ponto do tiro: " + mouth);

                if (Alive.Length == 1) Object.FindAnyObjectByType<UpgradeScreen>().enabled = false; // a escolha pararia o tempo no meio da queda
                int before = director.EnemiesLeft;
                Kill(foe);
                Expect(director.EnemiesLeft == before - 1, model + ": a contagem devia cair na hora da morte");
                yield return 1.9f;
                Expect(foe == null, model + ": o inimigo devia ter saído da cena");
                Expect(bridge != null && bridge.Act == CharacterAct.Dead && bridge.GetComponentsInChildren<Collider>().Length == 0, model + ": o corpo devia estar no chão, sem colisor");
                if (bridge == null) continue;
                float head = bridge.Animator.GetBoneTransform(HumanBodyBones.Head).position.y - bridge.transform.position.y;
                var low = bridge.GetComponentsInChildren<SkinnedMeshRenderer>().Select(s => (s.name, y: World(s).Min(v => v.y) - bridge.transform.position.y)).ToArray();
                Debug.Log($"[ArteA2a] {model} no chão: cabeça a {head:F2} m; mais baixo {string.Join(", ", low.Select(l => $"{l.name} {l.y:F2}"))}");
                Expect(head < 0.6f, model + " não caiu: cabeça a " + head);
                Expect(low.All(l => l.y > -0.12f), model + " entrou no chão: " + string.Join(", ", low.Select(l => $"{l.name} {l.y:F2}")));
            }

            // O filtro (F1) troca o corpo de todos, aos poucos.
            ArteA1.NextRoom();
            yield return 1f;
            foreach (var foe in Alive) foe.enabled = false;
            ArtProof.Set(false);
            yield return 0.4f;
            Expect(Looks().All(l => l.Filter > 0.1f && l.Filter < 0.95f), "A troca devia ser gradual");
            yield return 1.6f;
            Expect(Looks().Length == 4 && Looks().All(l => l.Filter == 0f), "A troca não terminou em todos");
        }

        static PersonLook[] Looks() => PersonLook.All.Where(l => l.HasShadow).ToArray();

        /// <summary>Põe o inimigo à distância pedida do jogador, num rumo sem parede no meio, de frente para ele.</summary>
        static void Face(EnemyBrain foe, float distance)
        {
            var hero = Hero.transform.position;
            NavMesh.SamplePosition(hero, out var from, 2f, NavMesh.AllAreas);
            Vector3 best = from.position; float far = -1f;
            // De preferência para a esquerda e o alto da tela, onde a câmera mostra os dois de lado.
            foreach (float turn in new[] { -60f, -30f, 0f, 30f, 60f, 90f, -90f, 120f, -120f, 180f })
            {
                Vector3 way = Quaternion.Euler(0f, turn, 0f) * Vector3.forward, at = from.position + way * distance;
                float free = NavMesh.Raycast(from.position, at, out var hit, NavMesh.AllAreas) ? hit.distance : distance;
                if (free > far + 0.01f) { far = free; best = from.position + way * free; }
            }
            foe.GetComponent<NavMeshAgent>().Warp(best);
            Vector3 to = hero - best; to.y = 0f;
            foe.transform.rotation = Quaternion.LookRotation(to);
        }

        // ================================================================== Capturas

        public static void Capturas()
        {
            ShaderUtil.allowAsyncCompilation = false;
            ArteA1.RunScript("ArteA2a", 280f, CaptureScript, onlyCivilians: false);
        }

        static IEnumerator<float> CaptureScript(List<string> errors)
        {
            Directory.CreateDirectory(CastCaptureDir);
            ShaderUtil.allowAsyncCompilation = false;
            var views = new Etapa4_3a.GameViewSizes();
            views.Select(new Vector2Int(1920, 1080));
            void Shot(string name) => ScreenCapture.CaptureScreenshot(Path.Combine(CastCaptureDir, name + ".png"));
            foreach (bool on in new[] { false, true })
            {
                ArtProof.Set(on);
                yield return 1.7f;
                float patience = Time.unscaledTime + 60f;
                while (ShaderUtil.anythingCompiling && Time.unscaledTime < patience) yield return 0.2f;
            }
            Shot("01-vitrine-sombra"); yield return 0.3f;

            // Os cinco lado a lado, em cada fase do golpe, sem filtro e com filtro.
            var kit = Resources.Load<ArtProofKit>(ArtProof.KitPath);
            var cam = Camera.main;
            Vector3 right = Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized, middle = Hero.transform.position + Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized * 7f; // atrás da cápsula, no chão livre
            foreach (var beacon in Object.FindObjectsByType<ObjectiveBeacon>()) beacon.gameObject.SetActive(false);
            foreach (var old in PersonLook.All.ToArray()) if (old.HasShadow) old.gameObject.SetActive(false);
            foreach (var r in Hero.GetComponentsInChildren<Renderer>()) r.enabled = false;
            var row = new[] { kit.civilian }.Concat(kit.cast.Select(c => c.model)).Select((model, i) =>
                Object.Instantiate(model, middle + right * ((i - 2) * 1.55f), Quaternion.Euler(0f, cam.transform.eulerAngles.y + 205f, 0f)).GetComponent<CharacterAnimator>()).ToArray();
            Object.FindAnyObjectByType<RoomCamera>().enabled = false;
            var poses = new[]
            {
                ("0-parado", CharacterAct.Idle, 0f), ("1-andar", CharacterAct.Move, 0f), ("2-aviso-meio", CharacterAct.Strike, 0.25f), ("3-aviso-fim", CharacterAct.Strike, 0.48f),
                ("4-impacto", CharacterAct.Strike, 0.55f), ("5-recuperacao", CharacterAct.Strike, 0.8f), ("6-dano", CharacterAct.Hurt, 0.4f), ("7-caido", CharacterAct.Dead, 0f),
            };
            foreach (bool on in new[] { false, true })
            {
                ArtProof.Set(on); yield return 1.6f;
                foreach (var (name, act, at) in poses)
                {
                    foreach (var body in row) body.Pose(act, at);
                    yield return act == CharacterAct.Dead ? 1.7f : 0.5f;
                    foreach (var (tag, size) in new[] { ("perto", 2.1f), ("jogo", CameraSize) })
                    {
                        if (tag == "jogo" && !on) continue;
                        cam.orthographicSize = size;
                        cam.transform.position = middle + Vector3.up * 0.95f - cam.transform.forward * 30f;
                        yield return 0.05f;
                        Shot($"fila-{tag}-{(on ? "sombra" : "pessoa")}-{name}"); yield return 0.15f;
                    }
                }
            }

            // Luta de verdade: aviso com contorno, impacto, recuperação e queda de cada um, com o tempo parado para a foto.
            ArteA1.NextRoom(); yield return 1.2f;
            foreach (var foe in Alive) Kill(foe);
            float limit = Time.unscaledTime + 12f;
            while (Alive.Length < 5 && Time.unscaledTime < limit) yield return 0.1f;
            var foes = Alive;
            Hero.Combatant.ExternalInvulnerable = Hero.Combatant.GodMode = true;
            foreach (var foe in foes) foe.enabled = false;
            yield return 1f;
            Shot("20-luta-sombra"); yield return 0.2f;
            ArtProof.Set(false); yield return 1.6f;
            Shot("20-luta-pessoa"); yield return 0.2f;
            ArtProof.Set(true); yield return 5f; // os corpos da onda 1 somem
            foreach (var (brain, model, _, distance) in Fighters)
            {
                var foe = foes.First(f => f.GetType() == brain);
                Face(foe, distance);
                foe.enabled = true;
                Close(foe);
                foreach (var (tag, phase, at) in new[] { ("aviso", AttackPhase.Windup, 0.85f), ("impacto", AttackPhase.Active, 0.3f), ("recuperacao", AttackPhase.Recovery, 0.4f) })
                {
                    limit = Time.unscaledTime + 8f;
                    while (Time.unscaledTime < limit && !(foe.Phase == phase && foe.PhaseProgress >= at) && !(phase == AttackPhase.Active && foe.Phase == AttackPhase.Recovery)) yield return 0f;
                    Time.timeScale = 0f;
                    Close(foe); yield return 0.08f;
                    Shot($"luta-{model}-{tag}"); yield return 0.15f;
                    Time.timeScale = 1f;
                }
                if (Alive.Length == 1) Object.FindAnyObjectByType<UpgradeScreen>().enabled = false;
                Kill(foe); // ligado: desligado, o cérebro não ouve a própria morte
                Vector3 fell = foe.transform.position;
                yield return 1.6f;
                cam = Camera.main;
                cam.transform.position = fell + Vector3.up * 0.95f - cam.transform.forward * 30f; yield return 0.05f;
                Shot($"luta-{model}-caido"); yield return 0.15f;
            }
            views.Clean();

            void Close(EnemyBrain foe)
            {
                var follow = Object.FindAnyObjectByType<RoomCamera>();
                if (follow != null) follow.enabled = false;
                Camera.main.orthographicSize = 2.4f;
                Camera.main.transform.position = foe.transform.position + foe.transform.forward * 0.8f + Vector3.up * 0.95f - Camera.main.transform.forward * 30f;
            }
        }
    }
}
