using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Feedback;
using LastResort.Room;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Capturas dos punhos (com placa, sem <c>-quit</c>) em <c>C:\Projects\lastResort-builds\capturas-prova-arma</c>: cada soco no impacto, no
    /// tamanho do jogo e de perto, e tiras quadro a quadro (pasta <c>tiras</c>) de cada movimento, para olhar o manto e os pés.
    /// <c>-lr-fotos nome,nome</c> refaz só essas tiras.
    /// </summary>
    public static partial class ProvaArma
    {
        const string CaptureDir = @"C:\Projects\lastResort-builds\capturas-prova-arma";
        const float CloseSize = 1.45f;

        public static void Capturas()
        {
            ShaderUtil.allowAsyncCompilation = false; // antes de entrar em Play, para a primeira sala já sair certa
            ArteA1.RunScript("ProvaArma", 560f, CaptureScript);
        }

        static IEnumerator<float> CaptureScript(List<string> errors)
        {
            string strips = Path.Combine(CaptureDir, "tiras");
            Directory.CreateDirectory(strips);
            Directory.CreateDirectory(Path.Combine(CaptureDir, "mancha"));
            ShaderUtil.allowAsyncCompilation = false;
            var views = new Etapa4_3a.GameViewSizes();
            views.Select(new Vector2Int(1920, 1080));
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-lr-fotos");
            var only = at >= 0 && at + 1 < args.Length ? args[at + 1].Split(',') : null;
            bool Wanted(string name) => only == null || only.Contains(name);

            yield return 1f;
            float patience = Time.unscaledTime + 60f;
            while (ShaderUtil.anythingCompiling && Time.unscaledTime < patience) yield return 0.2f;
            ArteA1.NextRoom();
            yield return 1.5f;
            Time.captureDeltaTime = 1f / 30f;
            int stained = Array.IndexOf(args, "-lr-mancha"); // com a roupa manchada em todas as fotos, por exemplo 0.66
            if (stained >= 0) ArtProof.Stain.Set(float.Parse(args[stained + 1], System.Globalization.CultureInfo.InvariantCulture));
            var ring = new Ring();
            var player = ring.player;
            var cam = Camera.main;
            var follow = Object.FindAnyObjectByType<RoomCamera>();
            Vector3 view = CombatMath.Flatten(cam.transform.forward), right = Vector3.Cross(Vector3.up, view);
            float gameSize = cam.orthographicSize;
            foreach (float w in Frames(40)) yield return w;

            void Near(bool on)
            {
                follow.enabled = !on;
                cam.orthographicSize = on ? CloseSize : gameSize;
                if (on) cam.transform.position = player.transform.position + Vector3.up * 0.9f - cam.transform.forward * 30f;
            }

            void Shot(string path) => ScreenCapture.CaptureScreenshot(Path.Combine(CaptureDir, path + ".png"));

            // Tira: de perto, um quadro por captura, com a câmera presa no jogador.
            IEnumerable<float> Strip(string name, int frames, Vector3 aim, Action<int> act, Vector2 move = default)
            {
                if (!Wanted(name)) yield break;
                ring.Reset();
                ring.Aim(aim, move);
                foreach (float w in Frames(25)) { Near(true); yield return w; }
                if (move != default) ring.Reset(); // correu até a parede: volta ao meio da sala, já no passo
                for (int f = 0; f < frames; f++)
                {
                    act?.Invoke(f);
                    Near(true);
                    Shot($"tiras/{name}-{f:00}");
                    yield return 0f;
                }
                ring.Aim(aim);
                foreach (float w in Frames(20)) yield return w;
                Near(false);
            }

            Action<int> hammer = f => { if (f % 4 == 0 && f < 18) ring.input.ScriptAttack(); };
            foreach (var step in new[]
            {
                Strip("parado-frente", 6, -view, null),
                Strip("socos-frente", 36, -view, hammer),
                Strip("socos-lado", 36, right, hammer),
                Strip("socos-costas", 36, view, hammer),
                Strip("um-soco", 26, (right - view).normalized, f => { if (f == 0) ring.input.ScriptAttack(); }),
                Strip("esquiva", 20, right, f => { if (f == 0) ring.input.ScriptDodge(); }),
                Strip("dano", 16, -view, f => { if (f == 0) { player.Combatant.GodMode = false; player.Combatant.Health.Reset(500); player.Combatant.ReceiveHit(new HitInfo(Team.Enemy, 5, view, 6f, "captura")); player.Combatant.GodMode = true; } }),
                Strip("partir-parar", 30, -view, f => ring.Aim(-view, f < 14 ? Vector2.down : Vector2.zero)),
                Strip("correr-lado", 10, -view, null, Vector2.right),
                Strip("correr-tras", 10, -view, null, Vector2.up),
                Strip("soco-correndo", 24, right, f => { ring.Aim(right, f < 8 || f > 18 ? Vector2.right : Vector2.zero); if (f == 8) ring.input.ScriptAttack(); }, Vector2.right),
            })
                foreach (float w in step) yield return w;

            // Cada soco no impacto, com um inimigo de verdade no alcance: tamanho do jogo e de perto.
            if (Wanted("impactos"))
                foreach (var (label, aim) in new[] { ("frente", (right - view).normalized), ("lado", right) })
                {
                    ring.Reset();
                    ring.Aim(aim);
                    foreach (float w in Frames(25)) yield return w;
                    ring.Place(1.2f);
                    ring.Foe.transform.rotation = Quaternion.LookRotation(-aim);
                    int done = 0;
                    for (int f = 0; f < 60 && done < 3; f++)
                    {
                        ring.input.ScriptAttack();
                        yield return 0f;
                        if (player.Phase != AttackPhase.Active || player.Strike != done || player.PhaseProgress < 0.3f) continue;
                        Time.timeScale = 0f;
                        yield return 0f;
                        Shot($"soco{done + 1}-{label}-jogo");
                        yield return 0.15f;
                        Near(true);
                        yield return 0f;
                        Shot($"soco{done + 1}-{label}-perto");
                        yield return 0.15f;
                        Near(false);
                        yield return 0f;
                        Time.timeScale = 1f;
                        done++;
                    }
                    foreach (float w in Frames(40)) yield return w;
                }

            // Correndo e esquivando no tamanho do jogo.
            if (Wanted("jogo"))
            {
                ring.Reset();
                ring.Aim(right, Vector2.right);
                foreach (float w in Frames(14)) yield return w;
                Shot("correr-jogo"); yield return 0.15f;
                ring.Reset();
                foreach (float w in Frames(20)) yield return w;
                ring.input.ScriptDodge();
                foreach (float w in Frames(5)) yield return w;
                Shot("esquiva-jogo"); yield return 0.15f;
                ring.Aim(-view);
                foreach (float w in Frames(20)) yield return w;
            }

            // A marca vermelha de um inimigo colado na parede baixa, virado para fora: acaba na beira do piso.
            if (Wanted("marca"))
            {
                ring.Reset();
                Vector3 outward = Mathf.Abs(view.x) > 0.1f ? new Vector3(-Mathf.Sign(view.x), 0f, 0f) : -view;
                var foe = ring.Foe.transform;
                foe.position = new Vector3(outward.x * 7.6f, foe.position.y, outward.z * 7.6f);
                foe.rotation = Quaternion.LookRotation(outward);
                PlacePlayer(player, new Vector3(outward.x * 5f, player.transform.position.y, outward.z * 5f));
                var mark = foe.GetComponentsInChildren<Transform>(true).First(t => t.name == "Aviso").gameObject;
                mark.SetActive(true);
                Near(false);
                yield return 0.5f;
                Shot("marca-beira"); yield return 0.2f;
                mark.SetActive(false);
            }

            foreach (float w in ArteA1.Steps(StainCaptures(ring, Near, Shot, Wanted))) yield return w;
            foreach (float w in ArteA1.Steps(FloorCaptures(ring, Near, Shot, Wanted))) yield return w;

            if (Wanted("queda"))
            {
                ring.Reset();
                ring.Aim((right - view).normalized);
                foreach (float w in Frames(25)) { Near(true); yield return w; }
                player.Combatant.GodMode = false;
                player.Combatant.ReceiveHit(new HitInfo(Team.Enemy, 100000, view, 0f, "captura"));
                Object.FindFirstObjectByType<RoomDirector>().enabled = false; // capturar é lento: sem isto a sala recarrega no meio da queda
                for (int f = 0; f < 40; f++)
                {
                    Near(true);
                    Shot($"tiras/queda-{f:00}");
                    yield return 0f;
                }
                Near(false);
                yield return 0f;
                Shot("queda-jogo"); yield return 0.2f;
            }
            Time.captureDeltaTime = 0f;
            views.Clean();
        }
    }
}
