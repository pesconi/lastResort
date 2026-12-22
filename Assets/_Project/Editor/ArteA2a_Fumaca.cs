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

        /// <summary>Os três da segunda leva, que vêm na segunda sala (o Guarda na segunda onda dela).</summary>
        static readonly (Type brain, string model, AttackTiming timing, float distance) RunnerFighter = (typeof(RunnerEnemy), "CorredorVisual", new AttackTiming(0.4f, 0.1f, 0.5f), 1.3f),
            ShieldFighter = (typeof(ShieldEnemy), "EscudeiraVisual", new AttackTiming(0.7f, 0.12f, 0.95f), 1.6f),
            SlamFighter = (typeof(GuardEnemy), "GuardaVisual", new AttackTiming(0.85f, 0.15f, 0.95f), 2f),
            JumpFighter = (typeof(GuardEnemy), "GuardaVisual", new AttackTiming(1.2f, 0.5f, 1.7f), 7f);

        static PlayerController Hero => Object.FindAnyObjectByType<PlayerController>();
        static EnemyBrain[] Alive => Object.FindObjectsByType<EnemyBrain>().Where(e => !e.Combatant.IsDead).ToArray();
        /// <summary>De frente, menos em quem tem escudo: nela o golpe vem por trás, senão a guarda o segura.</summary>
        static void Kill(EnemyBrain foe)
        {
            foe.enabled = true; // desligado, o cérebro não ouve a própria morte
            foe.Combatant.ReceiveHit(new HitInfo(Team.Player, 1000, foe is ShieldEnemy ? foe.transform.forward : -foe.transform.forward, 2f, "fumaca"));
        }

        static bool Poke(EnemyBrain foe) // golpe fraco, de frente
        {
            int before = foe.Combatant.Health.Current;
            foe.Combatant.ReceiveHit(new HitInfo(Team.Player, 1, -foe.transform.forward, 0f, "fumaca"));
            return foe.Combatant.Health.Current < before;
        }

        public static void SmokeTest() => ArteA1.RunScript("ArteA2a", 270f, SmokeScript, onlyCivilians: false);

        static IEnumerator<float> SmokeScript(List<string> errors)
        {
            void Expect(bool ok, string what) { if (!ok) errors.Add(what); }

            var stands = PersonLook.All.Where(l => l.name == "Vitrine").ToArray();
            int kinds = stands.Select(l => l.GetComponent<CharacterAnimator>().Animator.runtimeAnimatorController).Distinct().Count();
            Expect(stands.Length == 8 && kinds == 8, "Vitrine devia ter um de cada: " + stands.Length + "/" + kinds);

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
                var duel = Duel(foe, model, timing, distance);
                while (duel.MoveNext()) yield return duel.Current;
                var fall = Fall(foe, model);
                while (fall.MoveNext()) yield return fall.Current;
            }

            // Segunda sala: Escudeira, um bando de Corredor e o Civil; depois, com o Guarda pesado.
            ArteA1.NextRoom();
            yield return 1f;
            Hero.Combatant.GodMode = true;
            director = Object.FindAnyObjectByType<RoomDirector>();
            foreach (var foe in Alive) foe.enabled = false;
            Expect(Alive.Count(f => f is ShieldEnemy) == 1 && Alive.Count(f => f is RunnerEnemy) == 5 && Alive.Count(f => f is CivilianEnemy) == 1 && Alive.Length == 7,
                "Sala 2, onda 1: " + string.Join(", ", Alive.Select(f => f.GetType().Name)));

            // O filtro (F1) troca o corpo de todos, aos poucos.
            ArtProof.Set(false);
            yield return 0.4f;
            Expect(Looks().All(l => l.Filter > 0.1f && l.Filter < 0.95f), "A troca devia ser gradual");
            yield return 1.6f;
            Expect(Looks().Length == 7 && Looks().All(l => l.Filter == 0f), "A troca não terminou em todos: " + Looks().Length);
            ArtProof.Set(true);
            yield return 1.6f;

            var shield = Alive.OfType<ShieldEnemy>().FirstOrDefault();
            var runner = Alive.OfType<RunnerEnemy>().OrderByDescending(f => f.IsEngaged).FirstOrDefault();
            if (shield == null || runner == null) yield break;
            var shieldLook = shield.GetComponentInChildren<PersonLook>();
            Expect(!Poke(shield) && shieldLook.ShieldFlashing, "Golpe de frente devia parar no escudo e clareá-lo");
            yield return 0.3f;
            Expect(!shieldLook.ShieldFlashing, "O clarão do escudo devia apagar");
            foreach (var step in new[] { Duel(shield, ShieldFighter.model, ShieldFighter.timing, ShieldFighter.distance), Fall(shield, ShieldFighter.model),
                Duel(runner, RunnerFighter.model, RunnerFighter.timing, RunnerFighter.distance), Fall(runner, RunnerFighter.model) })
                while (step.MoveNext()) yield return step.Current;
            foreach (var foe in Alive) Kill(foe);
            patience = Time.unscaledTime + 10f;
            while (!Alive.Any(f => f is GuardEnemy) && Time.unscaledTime < patience) yield return 0.1f;
            foreach (var foe in Alive) foe.enabled = false;
            var guard = Alive.OfType<GuardEnemy>().FirstOrDefault();
            Expect(guard != null && Alive.Length == 8, "Sala 2, onda 2: " + string.Join(", ", Alive.Select(f => f.GetType().Name)));
            if (guard == null) yield break;
            foreach (var step in new[] { Duel(guard, SlamFighter.model, SlamFighter.timing, SlamFighter.distance), Duel(guard, JumpFighter.model, JumpFighter.timing, JumpFighter.distance) })
                while (step.MoveNext()) yield return step.Current;

            // Morto no meio do segundo salto: o corpo tem de acabar no piso.
            float ground = guard.transform.position.y;
            guard.enabled = true;
            patience = Time.unscaledTime + 15f;
            while (!(guard.IsFlying && guard.PhaseProgress > 0.35f) && Time.unscaledTime < patience)
            {
                KeepAway(guard, JumpFighter.distance);
                yield return 0f;
            }
            float height = guard.transform.position.y - ground;
            Expect(guard.IsFlying && height > 1f, "O Guarda devia estar no ar para este teste: " + height);
            var body = guard.GetComponentInChildren<CharacterAnimator>();
            var landingFall = Fall(guard, JumpFighter.model);
            while (landingFall.MoveNext()) yield return landingFall.Current;
            if (body != null)
            {
                Debug.Log($"[ArteA2a] Guarda morto a {height:F2} m do chão: corpo parou a {body.transform.position.y - ground:F3} m");
                Expect(Mathf.Abs(body.transform.position.y - ground) < 0.06f, "O corpo do Guarda ficou no ar: " + (body.transform.position.y - ground));
            }

            IEnumerator<float> Duel(EnemyBrain foe, string model, AttackTiming timing, float distance)
            {
                var brain = foe.GetType();
                var bridge = foe.GetComponentInChildren<CharacterAnimator>();
                Expect(bridge != null && bridge.name.StartsWith(model, StringComparison.Ordinal), brain.Name + " sem o modelo " + model);
                if (bridge == null) yield break;
                Expect(foe.GetComponentsInChildren<Collider>().Length == 1, model + " trouxe colisor");
                Transform warning = foe.transform.Find("Aviso"), mark = foe.transform.Find("Alvo");
                var grey = foe.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled && !r.transform.IsChildOf(bridge.transform) && (warning == null || !r.transform.IsChildOf(warning)) && (mark == null || !r.transform.IsChildOf(mark))).Select(r => r.name).ToArray();
                Expect(grey.Length == 0, model + ": forma cinza à mostra: " + string.Join(", ", grey));
                Expect(Mathf.Approximately(bridge.Look.Filter, 1f), model + " devia nascer como sombra");

                Face(foe, distance);
                foe.enabled = true;
                var spent = new float[4];
                var last = AttackPhase.Idle;
                float lastTime = Time.time, slowest = 0f, deadline = Time.unscaledTime + 12f, mouth = 9f;
                int wrong = 0, guardWrong = 0;
                bool complete = false, jumping = distance >= 7f, marked = false;
                float peak = 0f, floor = foe.transform.position.y;
                string clip = jumping ? "salto" : null;
                int parameter = Animator.StringToHash(CharacterAnimator.StrikeParameter(clip));
                var plate = foe is ShieldEnemy ? bridge.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.name == "Escudo") : null;
                var side = new Dictionary<AttackPhase, (float min, float max)>();
                var muzzle = foe.transform.Find("Boca") ?? foe.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Boca");
                while (!complete && Time.unscaledTime < deadline)
                {
                    if (jumping) KeepAway(foe, distance);
                    yield return 0f;
                    float now = Time.time;
                    if (last != AttackPhase.Idle) { spent[(int)last] += now - lastTime; slowest = Mathf.Max(slowest, now - lastTime); }
                    lastTime = now;
                    if (foe.Phase != AttackPhase.Idle)
                    {
                        float want = StrikeClipTime.Evaluate(foe.Phase, foe.PhaseProgress);
                        if (bridge.Act != CharacterAct.Strike || foe.StrikeClip != clip || Mathf.Abs(bridge.Animator.GetFloat(parameter) - want) > 1e-3f) wrong++;
                        if (foe is ShieldEnemy s && s.GuardOpen != (foe.Phase == AttackPhase.Recovery)) guardWrong++;
                        if (foe is GuardEnemy g) marked |= g.MarkerVisible && g.transform.Find("Alvo") == null;
                        peak = Mathf.Max(peak, foe.transform.position.y - floor);
                    }
                    if (brain == typeof(ShooterEnemy) && muzzle != null && last == AttackPhase.Windup && foe.Phase != AttackPhase.Idle)
                        mouth = Mathf.Min(mouth, Vector3.Distance(GunTip(bridge.gameObject), muzzle.position));
                    if (plate != null)
                    {
                        // Para que lado o meio do escudo está, em graus a partir da frente do corpo (0 = na frente).
                        var points = World(plate);
                        Vector3 to = points.Aggregate(Vector3.zero, (a, b) => a + b) / points.Length - foe.transform.position;
                        to.y = 0f;
                        float angle = Vector3.SignedAngle(foe.transform.forward, to, Vector3.up);
                        var (min, max) = side.TryGetValue(foe.Phase, out var seen) ? seen : (angle, angle);
                        side[foe.Phase] = (Mathf.Min(min, angle), Mathf.Max(max, angle));
                    }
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

                if (plate != null)
                {
                    Debug.Log("[ArteA2a] escudo, graus da frente: " + string.Join("; ", side.Select(p => $"{p.Key} {p.Value.min:F0} a {p.Value.max:F0}")));
                    Expect(guardWrong == 0, "A guarda devia abrir só na recuperação: " + guardWrong + " quadros");
                }
                if (foe is GuardEnemy)
                {
                    Debug.Log($"[ArteA2a] Guarda {(jumping ? "salto" : "golpe")}: subiu {peak:F2} m, marca no chão {marked}");
                    Expect(jumping ? peak > 1.5f && marked : peak < 0.1f && !marked, "Salto do Guarda: subiu " + peak + ", marca " + marked);
                    Expect(Mathf.Abs(bridge.transform.position.y - floor) < 0.06f, "O Guarda devia terminar o golpe no piso");
                }
                foe.enabled = false;
            }

            IEnumerator<float> Fall(EnemyBrain foe, string model)
            {
                var bridge = foe.GetComponentInChildren<CharacterAnimator>();
                if (bridge == null) yield break;
                if (Alive.Length == 1) Object.FindAnyObjectByType<UpgradeScreen>().enabled = false; // a escolha pararia o tempo no meio da queda
                int before = director.EnemiesLeft;
                Kill(foe);
                Expect(director.EnemiesLeft == before - 1, model + ": a contagem devia cair na hora da morte");
                yield return 1.9f;
                Expect(foe == null, model + ": o inimigo devia ter saído da cena");
                Expect(bridge != null && bridge.Act == CharacterAct.Dead && bridge.GetComponentsInChildren<Collider>().Length == 0, model + ": o corpo devia estar no chão, sem colisor");
                if (bridge == null) yield break;
                float head = bridge.Animator.GetBoneTransform(HumanBodyBones.Head).position.y - bridge.transform.position.y;
                var low = bridge.GetComponentsInChildren<SkinnedMeshRenderer>().Select(s => (s.name, y: World(s).Min(v => v.y) - bridge.transform.position.y)).ToArray();
                Debug.Log($"[ArteA2a] {model} no chão: cabeça a {head:F2} m; mais baixo {string.Join(", ", low.Select(l => $"{l.name} {l.y:F2}"))}");
                Expect(head < 0.6f, model + " não caiu: cabeça a " + head);
                Expect(low.All(l => l.y > -0.12f), model + " entrou no chão: " + string.Join(", ", low.Select(l => $"{l.name} {l.y:F2}")));
            }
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

        /// <summary>O salto recarrega em 5 s; enquanto isso o Guarda anda até o jogador e daria o golpe de perto.</summary>
        static void KeepAway(EnemyBrain foe, float distance)
        {
            if (foe.Phase == AttackPhase.Idle && Vector3.Distance(foe.transform.position, Hero.transform.position) < distance - 1.5f) Face(foe, distance);
        }

        // ================================================================== Capturas

        public static void Capturas()
        {
            ShaderUtil.allowAsyncCompilation = false;
            ArteA1.RunScript("ArteA2a", 460f, CaptureScript, onlyCivilians: false);
        }

        static readonly (string tag, AttackPhase phase, float at)[] StrikePhotos = { ("aviso", AttackPhase.Windup, 0.85f), ("impacto", AttackPhase.Active, 0.3f), ("recuperacao", AttackPhase.Recovery, 0.4f) };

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

            // Todos lado a lado, em cada fase do golpe, sem filtro e com filtro.
            var kit = Resources.Load<ArtProofKit>(ArtProof.KitPath);
            var cam = Camera.main;
            Vector3 right = Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized, middle = Hero.transform.position + Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized * 7f; // atrás da cápsula, no chão livre
            foreach (var beacon in Object.FindObjectsByType<ObjectiveBeacon>()) beacon.gameObject.SetActive(false);
            foreach (var old in PersonLook.All.ToArray()) if (old.HasShadow) old.gameObject.SetActive(false);
            foreach (var r in Hero.GetComponentsInChildren<Renderer>()) r.enabled = false;
            const float Gap = 1.55f;
            int people = 1 + kit.cast.Length;
            var row = new[] { kit.civilian }.Concat(kit.cast.Select(c => c.model)).Select((model, i) =>
                Object.Instantiate(model, middle + right * ((i - (people - 1) * 0.5f) * Gap), Quaternion.Euler(0f, cam.transform.eulerAngles.y + 205f, 0f)).GetComponent<CharacterAnimator>()).ToArray();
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
                    foreach (var (tag, size) in new[] { ("perto-a", 2.1f), ("perto-b", 2.1f), ("jogo", CameraSize) })
                    {
                        if (tag == "jogo" && !on) continue;
                        float shift = tag == "perto-a" ? -Gap * people / 4f : tag == "perto-b" ? Gap * people / 4f : 0f;
                        cam.orthographicSize = size;
                        cam.transform.position = middle + right * shift + Vector3.up * 0.95f - cam.transform.forward * 30f;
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
            foreach (var (brain, model, _, _) in Fighters)
            {
                var foe = foes.First(f => f.GetType() == brain);
                var photos = Photos(foe, "luta-" + model, StrikePhotos, false);
                while (photos.MoveNext()) yield return photos.Current;
                var fallen = Fallen(foe, "luta-" + model);
                while (fallen.MoveNext()) yield return fallen.Current;
            }

            // A segunda leva, em lutas de verdade: de perto e na câmera do jogo.
            ArteA1.NextRoom(); yield return 1.2f;
            Hero.Combatant.ExternalInvulnerable = Hero.Combatant.GodMode = true;
            ArtProof.Set(true);
            cam = Camera.main;
            yield return 1.2f;
            Shot("30-bando-sombra-1"); yield return 1.2f;
            Shot("30-bando-sombra-2"); yield return 0.3f;
            ArtProof.Set(false); yield return 1.6f;
            Shot("30-bando-pessoa"); yield return 0.3f;
            ArtProof.Set(true);
            foreach (var foe in Alive) foe.enabled = false;
            yield return 1.6f;
            var shield = Alive.OfType<ShieldEnemy>().First();
            var runner = Alive.OfType<RunnerEnemy>().OrderByDescending(f => f.IsEngaged).First();
            // Com a guarda fechada: desligada no meio da recuperação, o golpe de frente passaria.
            shield.enabled = true;
            limit = Time.unscaledTime + 8f;
            while (shield.Phase != AttackPhase.Idle && Time.unscaledTime < limit) yield return 0f;
            shield.enabled = false;
            Alone(shield); Face(shield, ShieldFighter.distance); yield return 0.4f;
            if (Poke(shield)) errors.Add("Foto do bloqueio: o golpe passou pela guarda.");
            Time.timeScale = 0f; Close(shield); yield return 0.04f;
            Shot("luta-EscudeiraVisual-bloqueio"); yield return 0.15f;
            Time.timeScale = 1f; yield return 0.3f;
            foreach (var step in new[] { Photos(shield, "luta-EscudeiraVisual", StrikePhotos, true), Fallen(shield, "luta-EscudeiraVisual"),
                Photos(runner, "luta-CorredorVisual", StrikePhotos, true), Fallen(runner, "luta-CorredorVisual") })
                while (step.MoveNext()) yield return step.Current;
            foreach (var foe in Alive) Kill(foe);
            limit = Time.unscaledTime + 12f;
            while (!Alive.Any(f => f is GuardEnemy) && Time.unscaledTime < limit) yield return 0.1f;
            foreach (var foe in Alive) foe.enabled = false;
            yield return 5f;
            var guard = Alive.OfType<GuardEnemy>().First();
            Face(guard, SlamFighter.distance);
            foreach (var step in new[] { Photos(guard, "luta-GuardaVisual", StrikePhotos, true), Jump(false), Jump(true), Fallen(guard, "luta-GuardaVisual") })
                while (step.MoveNext()) yield return step.Current;

            IEnumerator<float> Jump(bool person)
            {
                ArtProof.Set(!person); yield return 1.6f;
                Face(guard, JumpFighter.distance);
                var photos = Photos(guard, "salto-Guarda-" + (person ? "pessoa" : "sombra"), new[]
                {
                    ("1-aviso", AttackPhase.Windup, 0.5f), ("2-agachado", AttackPhase.Windup, 0.95f), ("3-voo", AttackPhase.Active, 0.45f), ("4-descida", AttackPhase.Active, 0.85f),
                    ("5-pouso", AttackPhase.Recovery, 0.03f), ("6-abertura", AttackPhase.Recovery, 0.5f),
                }, true);
                while (photos.MoveNext()) yield return photos.Current;
            }

            IEnumerator<float> Photos(EnemyBrain foe, string name, (string tag, AttackPhase phase, float at)[] moments, bool gameToo)
            {
                if (!foe.enabled && foe is not GuardEnemy) Face(foe, foe is ShieldEnemy ? ShieldFighter.distance : foe is RunnerEnemy ? RunnerFighter.distance : Fighters.First(f => f.brain == foe.GetType()).distance);
                Alone(foe);
                foe.enabled = true;
                foreach (var (tag, phase, at) in moments)
                {
                    limit = Time.unscaledTime + 14f;
                    while (Time.unscaledTime < limit && !(foe.Phase == phase && foe.PhaseProgress >= at) && !(phase == AttackPhase.Active && foe.Phase == AttackPhase.Recovery))
                    {
                        if (name.StartsWith("salto", StringComparison.Ordinal)) KeepAway(foe, JumpFighter.distance);
                        yield return 0f;
                    }
                    Time.timeScale = 0f;
                    Close(foe); yield return 0.08f;
                    Shot(name + "-" + tag); yield return 0.15f;
                    if (gameToo)
                    {
                        Camera.main.orthographicSize = CameraSize; yield return 0.08f;
                        Shot("jogo-" + name + "-" + tag); yield return 0.15f;
                    }
                    Time.timeScale = 1f;
                }
                limit = Time.unscaledTime + 5f;
                while (foe.Phase == AttackPhase.Recovery && Time.unscaledTime < limit) yield return 0f;
                foe.enabled = false;
            }

            IEnumerator<float> Fallen(EnemyBrain foe, string name)
            {
                if (Alive.Length == 1) Object.FindAnyObjectByType<UpgradeScreen>().enabled = false;
                Vector3 fell = foe.transform.position;
                Kill(foe);
                yield return 1.9f;
                Camera.main.orthographicSize = 2.4f;
                Camera.main.transform.position = fell + Vector3.up * 0.95f - Camera.main.transform.forward * 30f; yield return 0.05f;
                Shot(name + "-caido"); yield return 0.15f;
            }
            views.Clean();

            // Só o fotografado aparece: os outros, desligados, ficariam na frente do golpe.
            void Alone(EnemyBrain foe)
            {
                foreach (var other in Object.FindObjectsByType<EnemyBrain>())
                    foreach (var r in other.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = other != foe;
            }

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
