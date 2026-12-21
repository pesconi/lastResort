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
    /// com a entrada de piloto (três socos, pega o cano, bate até quebrar, estende a mão ao rifle e é recusado, F1, troca de sala, morre e
    /// recomeça), fotografa cada momento e diz no log o que passou e o que não. Falha vira <c>Debug.LogError</c> e saída 1. Não existe sem o argumento.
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
                        while (Time.realtimeSinceStartup < deadline && !(broke && refused))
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
