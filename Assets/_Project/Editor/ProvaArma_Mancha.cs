using System;
using System.Collections.Generic;
using System.Linq;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Player;
using LastResort.Room;
using LastResort.Style;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace LastResort.EditorTools
{
    /// <summary>A mancha na roupa do protagonista: fumaça (cresce, F3, F1, zera) e capturas nos quatro degraus, com e sem filtro.</summary>
    public static partial class ProvaArma
    {
        static readonly int StainId = Shader.PropertyToID("_Mancha"), StainFilterId = Shader.PropertyToID("_ManchaFiltro");

        static IEnumerator<float> StainSmoke(List<string> errors)
        {
            void Expect(bool ok, string what) { if (!ok) errors.Add("Mancha: " + what); }
            var ring = new Ring();
            ring.Reset();
            var tuning = Kit.stain;
            var look = ring.bridge.GetComponent<PersonLook>();
            var skin = look.GetComponentsInChildren<SkinnedMeshRenderer>().First(s => s.name == "Corpo");
            Vector2 Drawn()
            {
                var block = new MaterialPropertyBlock();
                skin.GetPropertyBlock(block);
                return new Vector2(block.GetFloat(StainId), block.GetFloat(StainFilterId));
            }

            ArtProof.FilterOn = true;
            ArtProof.Stain.Set(0f);
            foreach (float w in Frames(90)) yield return w;
            Expect(Drawn() == new Vector2(0f, 1f), "roupa limpa no começo: " + Drawn());

            // Quem morre suja; quem só apanha, não.
            ring.dummies[1].Combatant.ReceiveHit(new HitInfo(Team.Player, 1, Vector3.forward, 0f, "fumaça"));
            Expect(ArtProof.Stain.Value == 0f, "golpe que não mata não suja");
            Kill(ring.dummies[1].Combatant);
            Expect(Mathf.Abs(ArtProof.Stain.Value - 1f / tuning.killsToMax) < 1e-4f, "um inimigo morto: " + ArtProof.Stain.Value);

            // F3 de verdade anda pelos degraus; F1 troca névoa por sangue sem mexer na quantidade.
            ArtProof.Stain.Set(0f);
            // Em batch o Editor não tem foco: sem isso o Input System descarta o teclado virtual.
            var input = InputSystem.settings;
            var (background, editorInput) = (input.backgroundBehavior, input.editorInputBehaviorInPlayMode);
            input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keys = InputSystem.AddDevice<Keyboard>("fumaca-mancha");
            foreach (float step in tuning.testSteps.Skip(1).Append(0f).Concat(tuning.testSteps.Skip(1)))
            {
                InputSystem.QueueStateEvent(keys, new KeyboardState(Key.F3));
                foreach (float w in Frames(3)) yield return w;
                InputSystem.QueueStateEvent(keys, new KeyboardState());
                foreach (float w in Frames(3)) yield return w;
                Expect(Mathf.Abs(ArtProof.Stain.Value - step) < 1e-4f, $"F3 devia ir a {step}: {ArtProof.Stain.Value}");
            }
            // A mancha muda aos poucos: a transição corre em tempo real, não no tempo acelerado da fumaça.
            for (float until = Time.realtimeSinceStartup + 5f; Time.realtimeSinceStartup < until && Drawn() != new Vector2(1f, 1f);)
                foreach (float w in Frames(1)) yield return w;
            Expect(Drawn() == new Vector2(1f, 1f), "no máximo, com filtro: " + Drawn());
            InputSystem.QueueStateEvent(keys, new KeyboardState(Key.F1));
            foreach (float w in Frames(3)) yield return w;
            InputSystem.QueueStateEvent(keys, new KeyboardState());
            for (float until = Time.realtimeSinceStartup + 5f; Time.realtimeSinceStartup < until && Drawn() != new Vector2(1f, 0f);)
                foreach (float w in Frames(1)) yield return w;
            Expect(!ArtProof.FilterOn && Drawn() == new Vector2(1f, 0f), "no máximo, sem filtro: " + Drawn());
            InputSystem.RemoveDevice(keys);
            input.backgroundBehavior = background;
            input.editorInputBehaviorInPlayMode = editorInput;
            ArtProof.FilterOn = true;

            // Vale de uma sala para a outra, no mesmo lugar; a tentativa seguinte começa limpa e suja em outro.
            int place = ArtProof.Stain.Place;
            ArteA1.NextRoom();
            foreach (float w in Frames(30)) yield return w;
            Expect(ArtProof.Stain.Value == 1f, "a sala seguinte limpou a roupa");
            Expect(ArtProof.Stain.Place == place && look.StainPlace == place, $"a mancha mudou de lugar na sala seguinte: {place}, {ArtProof.Stain.Place}, {look.StainPlace}");
            RunState.NewRun(RunState.Plan);
            foreach (float w in Frames(3)) yield return w;
            Expect(ArtProof.Stain.Value == 0f, "a tentativa seguinte devia começar limpa: " + ArtProof.Stain.Value);
            Expect(ArtProof.Stain.Place != place, "a tentativa seguinte devia sujar em outro lugar");
            Debug.Log("[ProvaArma] mancha: conferida");
        }

        static IEnumerator<float> StainCaptures(Ring ring, Action<bool> near, Action<string> shot, Func<string, bool> wanted)
        {
            if (!wanted("mancha")) yield break;
            var player = ring.player;
            var view = CombatMath.Flatten(Camera.main.transform.forward);
            var right = Vector3.Cross(Vector3.up, view);

            // O canto andável mais fundo da sala, do lado de lá da câmera: é onde a luz menos chega.
            Vector3 corner = ring.home;
            float far = 0f;
            for (float x = -9f; x <= 9f; x += 0.5f)
                for (float z = -9f; z <= 9f; z += 0.5f)
                {
                    if (!NavMesh.SamplePosition(new Vector3(x, 0f, z), out var spot, 0.2f, NavMesh.AllAreas)) continue;
                    float away = Vector3.Dot(spot.position, view) + Mathf.Abs(Vector3.Dot(spot.position, right)) * 0.8f;
                    if (away > far) { far = away; corner = new Vector3(spot.position.x, ring.home.y, spot.position.z); }
                }
            Debug.Log($"[ProvaArma] mancha: centro {ring.home}, canto {corner}");

            player.SetWeapon(Kit.weapon);
            foreach (bool filter in new[] { true, false })
                foreach (float level in Kit.stain.testSteps)
                {
                    ArtProof.FilterOn = filter;
                    ArtProof.Stain.Set(level);
                    string name = $"mancha/{(filter ? "nevoa" : "sangue")}-{Mathf.RoundToInt(level * 100f):000}";
                    ring.Reset();
                    ring.Aim(-view);
                    ring.Place(1.9f, 1.6f); // um inimigo ao lado, para comparar
                    foreach (float w in Frames(75)) yield return w;
                    shot(name + "-jogo"); yield return 0f; yield return 0f;
                    foreach (var (label, way) in new[] { ("frente", -view), ("costas", view) })
                    {
                        ring.Aim(way);
                        foreach (float w in Frames(20)) { near(true); yield return w; }
                        shot(name + "-" + label); yield return 0f; yield return 0f;
                    }
                    near(false);
                    ring.Reset();
                    PlacePlayer(player, corner);
                    ring.Aim(-view);
                    foreach (float w in Frames(30)) yield return w;
                    shot(name + "-canto"); yield return 0f; yield return 0f;
                }

            // Os quatro lugares, um por tentativa: mesma quantidade, frente e costas, com e sem filtro.
            for (int place = 0; place < StainLevel.Places; place++)
                foreach (bool filter in new[] { true, false })
                    foreach (float level in new[] { 0.33f, 0.66f, 1f })
                    {
                        ArtProof.FilterOn = filter;
                        ArtProof.Stain.SetPlace(place);
                        ArtProof.Stain.Set(level);
                        ring.Reset();
                        ring.Aim(-view);
                        foreach (float w in Frames(75)) { near(true); yield return w; }
                        foreach (var (label, way) in new[] { ("frente", -view), ("costas", view) })
                        {
                            ring.Aim(way);
                            foreach (float w in Frames(20)) { near(true); yield return w; }
                            shot($"mancha/lugar{place + 1}-{(filter ? "nevoa" : "sangue")}-{Mathf.RoundToInt(level * 100f):000}-{label}"); yield return 0f; yield return 0f;
                        }
                    }
            near(false);

            // A borda da névoa se mexe devagar: um quadro a cada meio segundo.
            ArtProof.FilterOn = true;
            ArtProof.Stain.Set(0.66f);
            ring.Reset();
            ring.Aim(-view);
            foreach (float w in Frames(75)) { near(true); yield return w; }
            for (int f = 0; f < 90; f++) { near(true); if (f % 15 == 0) shot($"mancha/borda-{f / 15}"); yield return 0f; }
            near(false);
        }
    }
}
