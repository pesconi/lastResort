using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Enemies;
using LastResort.Player;
using LastResort.Room;
using LastResort.Style;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace LastResort.Diagnostics
{
    /// <summary>
    /// Conferência do pacote de arte dentro do <c>.exe</c> (só com <c>-lr-teste arte -lr-arte-fotos PASTA -lr-arte-conferir</c>): joga de verdade
    /// com a entrada de piloto (três socos, F1, F3 e a mancha com e sem filtro, pega o cano correndo, bate até quebrar, é recusado pelo rifle, a mancha
    /// cresce por inimigo morto e passa de sala, morre e recomeça limpo), fotografa cada momento e diz no log o que passou e o que não. Falha vira <c>Debug.LogError</c> e saída 1. Não existe sem o argumento.
    /// </summary>
    public static class ArtProofScenario
    {
        public const string Arg = "-lr-arte-conferir";
        const float RealDeadline = 420f;
        /// <summary>Velocidade do jogo na conferência (1 quando se grava o vídeo).</summary>
        public static float Speed = 2f;
        /// <summary>Vídeo: só os quadros dos trechos que o roteiro marca como bons de ver (o resto da luta fica de fora).</summary>
        public static bool Keep;
        public static bool Finished;

        static Vector2 ToScreen(Vector3 world)
        {
            var cam = Camera.main;
            Vector3 f = cam != null ? CombatMath.Flatten(cam.transform.forward) : Vector3.forward;
            if (f == Vector3.zero) f = Vector3.forward;
            Vector3 r = Vector3.Cross(Vector3.up, f);
            return new Vector2(Vector3.Dot(world, r), Vector3.Dot(world, f));
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        sealed class Result
        {
            public bool Ok = true;
            public void Check(bool cond, string what)
            {
                Debug.Log("[Conferir] " + (cond ? "ok      " : "FALHOU  ") + what);
                if (cond) return;
                Ok = false;
                Debug.LogError("[Conferir] falhou: " + what);
            }
        }

        /// <summary>A mancha que se vê na roupa do protagonista (não a conta).</summary>
        static PersonLook HeroLook(PlayerController p) => p.GetComponentsInChildren<PersonLook>().FirstOrDefault(l => !l.HasShadow);

        static bool Near(float a, float b) => Mathf.Abs(a - b) < 0.006f;

        /// <summary>F3 até a mancha cheia, F1 (a névoa vira sangue) e F1 de volta, com uma foto de cada.</summary>
        static IEnumerator StainAndFilter(ArtProofRun run, Keyboard keys, Result r, PlayerController p, string shot, string where)
        {
            for (int i = 0; i < 4 && !Near(ArtProof.Stain.Value, 1f); i++)
            {
                float from = ArtProof.Stain.Value;
                yield return ArtProofRun.Press(keys, Key.F3);
                yield return new WaitForSecondsRealtime(1.6f);
                r.Check(ArtProof.Stain.Value > from && Near(HeroLook(p).Stain, ArtProof.Stain.Value), FormattableString.Invariant($"{where}: F3 levou a mancha de {from:P0} a {ArtProof.Stain.Value:P0}, e a roupa acompanhou ({HeroLook(p).Stain:P0})"));
                if (!Near(ArtProof.Stain.Value, 1f)) yield return run.Shot(shot + "-" + Mathf.RoundToInt(ArtProof.Stain.Value * 100f));
            }
            yield return run.Shot(shot + "-100-nevoa");
            yield return ArtProofRun.Press(keys, Key.F1);
            yield return new WaitForSecondsRealtime(2.4f);
            r.Check(!ArtProof.FilterOn && Near(HeroLook(p).StainFilter, 0f) && Near(HeroLook(p).Stain, 1f), where + ": F1 com a mancha cheia, a névoa virou sangue e a mancha não mudou de tamanho");
            yield return run.Shot(shot + "-100-sangue");
            yield return ArtProofRun.Press(keys, Key.F1);
            yield return new WaitForSecondsRealtime(2.4f);
            r.Check(ArtProof.FilterOn && Near(HeroLook(p).StainFilter, 1f), where + ": F1 de novo, o sangue virou névoa");
        }

        public static IEnumerator Run(ArtProofRun run, Keyboard keys)
        {
            var r = new Result();
            Time.timeScale = 1f;
            var p = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
            var reader = p.GetComponent<PlayerInputReader>();
            p.Combatant.GodMode = true;

            // 1. Três socos na cápsula.
            r.Check(p.WeaponName == "Punhos", "arma inicial: " + p.WeaponName);
            reader.Script(Vector2.zero, Vector2.zero);
            yield return run.Shot("c01-capsula-sombra");
            var strikes = new SortedSet<int>();
            Keep = true;
            float until = Time.time + 4.5f;
            bool photographed = false;
            while (Time.time < until)
            {
                reader.ScriptAttack();
                if (p.Phase != AttackPhase.Idle)
                {
                    strikes.Add(p.Strike);
                    if (!photographed && p.Strike == 1 && p.Phase == AttackPhase.Active) { photographed = true; yield return run.Shot("c02-segundo-soco"); }
                }
                yield return null;
            }
            r.Check(strikes.SetEquals(new[] { 0, 1, 2 }), "sequência de socos vista: " + string.Join(",", strikes));

            // 2. F1 de verdade (tira o filtro) e a foto da pessoa.
            bool before = ArtProof.FilterOn;
            Keep = true;
            yield return ArtProofRun.Press(keys, Key.F1);
            yield return new WaitForSecondsRealtime(2.4f);
            r.Check(ArtProof.FilterOn != before, "F1 trocou o filtro (" + before + " -> " + ArtProof.FilterOn + ")");
            yield return run.Shot("c03-filtro-fora");
            yield return ArtProofRun.Press(keys, Key.F1);
            yield return new WaitForSecondsRealtime(2.4f);
            r.Check(ArtProof.FilterOn == before, "F1 de novo devolveu o filtro");
            Keep = false;

            // 2b. A mancha na cápsula, com a tecla F3, e de volta à roupa limpa.
            r.Check(Near(ArtProof.Stain.Value, 0f), "começa com a roupa limpa");
            Keep = true;
            yield return StainAndFilter(run, keys, r, p, "c09-mancha", "cápsula");
            Keep = false;
            yield return ArtProofRun.Press(keys, Key.F3);
            yield return new WaitForSecondsRealtime(1.6f);
            r.Check(Near(ArtProof.Stain.Value, 0f) && Near(HeroLook(p).Stain, 0f), "F3 depois da mancha cheia volta à roupa limpa");

            // 3. Salas de luta: cano, quebra, recusa.
            bool tookCano = false, broke = false, refused = false, shotHeld = false, shotBroke = false;
            int maxWear = 0, rooms = 0;
            PlayerController hooked = null;
            Action<LastResort.Data.WeaponData> onBroke = _ => broke = true;
            float deadline = Time.realtimeSinceStartup + RealDeadline;
            var navPath = new NavMeshPath();
            Vector3 steer = Vector3.zero;
            float nextPath = 0f, refusedAt = -1f;
            bool seenSimple = false;
            // A mancha: a conta que ela deveria dar (mortes de inimigos) e o valor com que a sala terminou.
            int kills = 0, killsToMax = Resources.Load<LastResort.Data.ArtProofKit>(ArtProof.KitPath).stain.killsToMax;
            float endOfRoom = 0f, bestPickSpeed = 0f, speedNow = 0f;
            bool stainKept = false, held = false;
            Vector3 lastSpot = p.transform.position;
            Action<Combatant, HitResult> onHit = (who, hit) => { if (hit.killed && who.Team == Team.Enemy) kills++; };
            Combatant.AnyHit += onHit;
            while (Time.realtimeSinceStartup < deadline && !(broke && refused && stainKept && bestPickSpeed > 0f))
            {
                yield return null;
                p = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
                if (p == null || p.IsDead) continue;
                reader = p.GetComponent<PlayerInputReader>();
                if (hooked != p)
                {
                    hooked = p;
                    p.WeaponBroke += onBroke;
                    rooms++;
                    lastSpot = p.transform.position;
                    held = p.Wear.Breakable;
                    if (endOfRoom > 0f)
                    {
                        yield return null;
                        yield return null;
                        r.Check(ArtProof.Stain.Value >= endOfRoom && Near(HeroLook(p).Stain, ArtProof.Stain.Value), FormattableString.Invariant($"a mancha passou para a sala {rooms}: {endOfRoom:P1} antes, {HeroLook(p).Stain:P1} na roupa agora"));
                        stainKept = true;
                    }
                    Debug.Log("[Conferir] sala " + rooms + ", arma na mão: " + p.WeaponName + (p.Wear.Breakable ? " (" + p.Wear.Left + " golpes)" : ""));
                }
                p.Combatant.GodMode = true;
                p.Combatant.Health.SetCurrent(p.Combatant.Health.Max);
                var memory = UnityEngine.Object.FindAnyObjectByType<MemoryOverlay>();
                if (memory != null && memory.IsShowing) { memory.Skip(); continue; }
                var upgrade = UnityEngine.Object.FindAnyObjectByType<UpgradeScreen>();
                if (upgrade != null && upgrade.IsShowing)
                {
                    if (upgrade.AnimationDone) upgrade.Choose(0);
                    continue;
                }
                var director = UnityEngine.Object.FindAnyObjectByType<RoomDirector>();
                if (director == null) continue;
                if (director.Status == RoomDirector.Outcome.Cleared && director.Exit != null && director.Exit.IsOpen)
                {
                    endOfRoom = ArtProof.Stain.Value;
                    var door = director.Exit.PassPoint;
                    var cc = p.GetComponent<CharacterController>();
                    cc.enabled = false;
                    p.transform.position = new Vector3(door.x, p.transform.position.y, door.z);
                    cc.enabled = true;
                    continue;
                }
                if (director.Status != RoomDirector.Outcome.Fighting) continue;
                Time.timeScale = Speed;
                bool simple = FloorWeapon.All.Any(w => !w.Data.Locked);
                if (simple) seenSimple = true;
                if (refused && refusedAt < 0f) refusedAt = Time.realtimeSinceStartup;
                // Vídeo: da hora em que o cano aparece no chão até 5 s depois da recusa.
                Keep = seenSimple && (refusedAt < 0f || Time.realtimeSinceStartup - refusedAt < 5f);

                if (Time.deltaTime > 0f) speedNow = Flat(p.transform.position - lastSpot).magnitude / Time.deltaTime;
                lastSpot = p.transform.position;
                if (p.Wear.Breakable && !held)
                {
                    Debug.Log(FormattableString.Invariant($"[Conferir] cano na mão a {speedNow:F1} m/s (corrida {p.Tuning.moveSpeed:F1})"));
                    if (speedNow >= p.Tuning.moveSpeed * 0.8f) bestPickSpeed = Mathf.Max(bestPickSpeed, speedNow);
                }
                held = p.Wear.Breakable;
                if (p.Wear.Breakable)
                {
                    if (!tookCano) { tookCano = true; r.Check(true, "pegou a arma que quebra: " + p.WeaponName + ", golpes " + p.Wear.Left); }
                    maxWear = Mathf.Max(maxWear, p.Wear.Total);
                }
                if (p.Wear.Breakable && !shotHeld && p.HeldPiece != null)
                {
                    shotHeld = true;
                    Time.timeScale = 1f;
                    yield return run.Shot("c04-cano-na-mao");
                }
                var plugin = p.GetComponent<WeaponPickup>();
                if (plugin != null && plugin.RefusalText.Length > 0 && !refused)
                {
                    refused = true;
                    Time.timeScale = 1f;
                    r.Check(true, "recusa na tela: \"" + plugin.RefusalText + "\"");
                    yield return run.Shot("c06-recusa");
                }

                // Alvo: arma no chão primeiro (cano sempre; rifle só de mãos livres), senão o inimigo mais perto (Civil e Atirador antes).
                Vector3? goal = null;
                bool handsFree = p.HeldPiece == null;
                foreach (var fw in FloorWeapon.All)
                {
                    if (fw.Data.Locked ? (handsFree && !fw.Refused) : handsFree)
                        if (!goal.HasValue || Flat(fw.transform.position - p.transform.position).sqrMagnitude < Flat(goal.Value - p.transform.position).sqrMagnitude)
                            goal = fw.transform.position;
                }
                bool toWeapon = goal.HasValue;
                EnemyBrain target = null;
                if (!toWeapon)
                {
                    float best = float.MaxValue;
                    foreach (var e in UnityEngine.Object.FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    {
                        if (e == null || e.Combatant.IsDead) continue;
                        float d = Flat(e.transform.position - p.transform.position).sqrMagnitude;
                        if (e is CivilianEnemy || e is ShooterEnemy) d *= 0.25f; // quem deixa arma no chão vem antes
                        if (e is ShieldEnemy guard && !guard.GuardOpen) d *= 4f; // de frente o escudo segura o golpe: fica para o fim
                        if (d < best) { best = d; target = e; }
                    }
                    if (target != null) goal = target.transform.position;
                }
                if (!goal.HasValue) { reader.Script(Vector2.zero, Vector2.zero); continue; }

                Vector3 to = Flat(goal.Value - p.transform.position);
                float dist = to.magnitude;
                var attack = p.Tuning.attack;
                float reach = attack.reach + attack.radius;
                Vector2 aim = dist > 0.01f ? ToScreen(to / dist) : Vector2.zero;
                Vector2 walk = Vector2.zero;
                float stop = toWeapon ? 0.15f : reach * 0.85f;
                if (dist > stop)
                {
                    walk = aim;
                    if (Time.time >= nextPath)
                    {
                        nextPath = Time.time + 0.2f;
                        steer = Vector3.zero;
                        if (NavMesh.CalculatePath(p.transform.position, goal.Value, NavMesh.AllAreas, navPath) && navPath.corners.Length > 1)
                        {
                            var c = Flat(navPath.corners[1] - p.transform.position);
                            if (c.sqrMagnitude > 0.04f) steer = c.normalized;
                        }
                    }
                    if (steer != Vector3.zero) walk = ToScreen(steer);
                }
                reader.Script(walk, aim);
                if (!toWeapon && dist <= reach + 0.3f) reader.ScriptAttack();
                if (broke && !shotBroke) { shotBroke = true; Time.timeScale = 1f; yield return new WaitForSecondsRealtime(0.15f); yield return run.Shot("c05-cano-quebrou"); }
            }
            Time.timeScale = 1f;
            if (Keep) yield return new WaitForSecondsRealtime(4f); // o fim do trecho do vídeo: a recusa apagando
            Keep = false;
            r.Check(tookCano, "pegou o cano");
            r.Check(maxWear == 4, "o cano começou com " + maxWear + " golpes (esperado 4)");
            r.Check(broke, "o cano quebrou");
            r.Check(refused, "o rifle recusou");
            r.Check(bestPickSpeed > 0f, FormattableString.Invariant($"pegou o cano correndo, sem frear ({bestPickSpeed:F1} m/s)"));
            r.Check(stainKept, "a mancha passou de uma sala para a outra");
            Combatant.AnyHit -= onHit;
            r.Check(kills > 0 && Near(ArtProof.Stain.Value, Mathf.Min(1f, kills / (float)killsToMax)), FormattableString.Invariant($"a mancha cresceu 1/{killsToMax} por inimigo morto: {kills} mortes, {ArtProof.Stain.Value:P1}"));

            // 3b. A mancha na sala de luta, parada no tempo para o antes e o depois serem o mesmo quadro.
            p = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
            p.GetComponent<PlayerInputReader>().Script(Vector2.zero, Vector2.zero);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return run.Shot("c10-sala-mancha-das-mortes");
            Time.timeScale = 0f;
            yield return StainAndFilter(run, keys, r, p, "c11-sala-mancha", "sala de luta");
            Time.timeScale = 1f;

            // 4. Morrer e recomeçar.
            p = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
            p.Combatant.GodMode = false;
            var firstPlayer = p;
            p.Combatant.ReceiveHit(new HitInfo(Team.Enemy, 100000, Vector3.forward, 0f, "conferencia"));
            yield return new WaitForSecondsRealtime(0.6f);
            r.Check(p.IsDead, "morreu");
            yield return run.Shot("c07-morte");
            float wait = Time.realtimeSinceStartup + 20f;
            PlayerController again = null;
            while (Time.realtimeSinceStartup < wait)
            {
                yield return null;
                again = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
                if (again != null && again != firstPlayer && !again.IsDead) break;
                again = null;
            }
            r.Check(again != null, "recomeçou numa tentativa nova");
            if (again != null)
            {
                yield return new WaitForSecondsRealtime(1.5f);
                r.Check(again.WeaponName == "Punhos", "recomeça de punhos: " + again.WeaponName);
                r.Check(Near(ArtProof.Stain.Value, 0f) && Near(HeroLook(again).Stain, 0f), "recomeça com a roupa limpa");
                yield return run.Shot("c08-recomeco");
            }
            Debug.Log("[Conferir] " + (r.Ok ? "TUDO PASSOU" : "COM FALHAS"));
            Finished = true;
            yield return null;
            Debug.Log("[ArtProofRun] fim");
            Application.Quit(r.Ok ? 0 : 1);
        }
    }
}
