using System;
using System.Collections.Generic;
using System.Linq;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Room;
using LastResort.Style;
using UnityEngine;

namespace LastResort.EditorTools
{
    /// <summary>Capturas do cano e do rifle: no chão, na mão, cada golpe no impacto, a quebra, a recusa parado e correndo, e a HUD.</summary>
    public static partial class ProvaArma
    {
        static IEnumerator<float> FloorCaptures(Ring ring, Action<bool> near, Action<string> shot, Func<string, bool> wanted)
        {
            var player = ring.player;
            var kit = Kit;
            var pipeDrop = kit.DropOf(EnemyRole.Civilian);
            var rifleDrop = kit.DropOf(EnemyRole.Ranged);
            Vector3 view = CombatMath.Flatten(Camera.main.transform.forward), right = Vector3.Cross(Vector3.up, view), aim = (right - view).normalized;

            // A mesma cena parada, no tamanho do jogo e de perto.
            IEnumerable<float> Both(string name)
            {
                Time.timeScale = 0f;
                yield return 0f;
                shot(name + "-jogo");
                yield return 0.15f;
                near(true);
                yield return 0f;
                shot(name + "-perto");
                yield return 0.15f;
                near(false);
                yield return 0f;
                Time.timeScale = 1f;
            }

            IEnumerable<float> Ready(Vector3 way, WeaponData weapon, Vector2 move = default)
            {
                ClearFloor();
                player.SetWeapon(weapon);
                ring.Reset();
                ring.Aim(way, move);
                foreach (float w in Frames(25)) yield return w;
            }

            if (wanted("cano-chao"))
            {
                foreach (float w in Ready(aim, kit.weapon)) yield return w;
                ring.Place(2f, 0f, 1);
                yield return 0f;
                Kill(ring.dummies[1].Combatant);
                foreach (float w in Frames(50)) yield return w;
                foreach (float w in Both("cano-chao")) yield return w;
            }

            if (wanted("cano-pegar"))
            {
                foreach (float w in Ready(right, kit.weapon)) yield return w;
                PlacePlayer(player, ring.home - right * 1.6f);
                FloorWeapon.Place(pipeDrop, ring.home, 60f);
                ring.Aim(right, Vector2.right);
                for (int f = 0; f < 40; f++) { near(true); shot($"tiras/cano-pegar-{f:00}"); yield return 0f; }
                ring.Aim(right);
                near(false);
            }

            if (wanted("cano-mao"))
            {
                foreach (float w in Ready(aim, pipeDrop.weapon)) yield return w;
                foreach (float w in Both("cano-parado")) yield return w;
                foreach (float w in Ready(right, pipeDrop.weapon, Vector2.right)) yield return w;
                ring.Reset();
                foreach (float w in Frames(9)) yield return w;
                foreach (float w in Both("cano-correr")) yield return w;
            }

            if (wanted("cano-golpes"))
                foreach (var (label, way) in new[] { ("frente", aim), ("lado", right) })
                {
                    foreach (float w in Ready(way, pipeDrop.weapon)) yield return w;
                    ring.Place(1.5f);
                    ring.Foe.transform.rotation = Quaternion.LookRotation(-way);
                    int done = 0;
                    for (int f = 0; f < 90 && done < 2; f++)
                    {
                        ring.input.ScriptAttack();
                        yield return 0f;
                        if (player.Phase != AttackPhase.Active || player.Strike != done || player.PhaseProgress < 0.3f) continue;
                        foreach (float w in Both($"cano{done + 1}-{label}")) yield return w;
                        done++;
                        ring.Place(1.5f);
                    }
                    foreach (float w in Frames(40)) yield return w;
                }

            if (wanted("cano-quebra"))
            {
                foreach (float w in Ready(aim, pipeDrop.weapon)) yield return w;
                player.SetWeapon(pipeDrop.weapon, 1);
                ring.Place(1.3f);
                foreach (float w in Frames(4)) yield return w;
                shot("hud-ultimo-golpe");
                yield return 0f;
                ring.input.ScriptAttack();
                for (int f = 0; f < 30 && !player.Wear.Broken; f++) yield return 0f;
                foreach (float w in Frames(3)) yield return w;
                foreach (float w in Both("cano-quebra")) yield return w;
                for (int f = 0; f < 14; f++) { near(true); shot($"tiras/cano-quebra-{f:00}"); yield return 0f; }
                near(false);
                foreach (float w in Frames(20)) yield return w;
            }

            if (wanted("recusa"))
                foreach (bool running in new[] { false, true })
                {
                    string name = running ? "recusa-correndo" : "recusa-parado";
                    foreach (float w in Ready(right, kit.weapon)) yield return w;
                    foreach (float w in Frames(270)) yield return w; // o intervalo entre recusas
                    if (running) PlacePlayer(player, ring.home - right * 2f);
                    var rifle = FloorWeapon.Place(rifleDrop, ring.home + right * (running ? 0.4f : 0.9f), 70f);
                    ring.Aim(right, running ? Vector2.right : Vector2.zero);
                    bool taken = false;
                    for (int f = 0; f < 34; f++)
                    {
                        near(true);
                        shot($"tiras/{name}-{f:00}");
                        yield return 0f;
                        if (taken || !rifle.ShowingRefusal) continue;
                        taken = true;
                        near(false);
                        foreach (float w in Both(name)) yield return w;
                    }
                    ring.Aim(right);
                    near(false);
                    yield return 0f;
                    if (running) continue;
                    // Já apagada, ao lado de outra que ainda não recusou.
                    while (rifle.ShowingRefusal) yield return 0f;
                    var fresh = FloorWeapon.Place(rifleDrop, ring.home + right * 2.6f, 70f);
                    foreach (float w in Frames(20)) yield return w;
                    foreach (float w in Both("recusa-apagada")) yield return w;
                    UnityEngine.Object.Destroy(fresh.gameObject);
                }
            if (wanted("aviso"))
            {
                player.SetWeapon(kit.weapon);
                var errors = new List<string>();
                IEnumerable<float> Photo(string name)
                {
                    shot("aviso-" + name);
                    yield return 0.15f;
                }
                foreach (float w in PanelAtEdges(ring, rifleDrop, errors, Photo)) yield return w;
                foreach (string e in errors) Debug.LogError("[ProvaArma] " + e);
            }
            ClearFloor();
            player.SetWeapon(kit.weapon);
        }
    }
}
