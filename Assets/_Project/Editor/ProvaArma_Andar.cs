using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Feedback;
using LastResort.Room;
using LastResort.Style;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>
    /// O andar do protagonista medido e fotografado (com placa, sem <c>-quit</c>). As medidas saem dos ossos já convertidos pela Unity e são as
    /// mesmas de <c>scripts/andar.py</c> do Blender, para saber se a conversão abre braços ou pernas. As fotos vão para
    /// <c>C:\Projects\lastResort-builds\capturas-andar\NOME</c>, com <c>-lr-andar NOME</c> (por exemplo, antes ou depois);
    /// <c>-lr-fotos nome,nome</c> refaz só essas tiras.
    /// </summary>
    public static partial class ProvaArma
    {
        const string WalkDir = @"C:\Projects\lastResort-builds\capturas-andar";

        public static void Andar()
        {
            ShaderUtil.allowAsyncCompilation = false;
            MeasureWalk(HeroFolder + "/ProtagonistaVisual.prefab", HeroModel, c => c.StartsWith("parado") || c.StartsWith("correr"));
            foreach (string name in new[] { "Perseguidora", "Atirador", "Ariete", "Soldadora", "Corredor", "Escudeira", "Guarda" })
                MeasureWalk($"Assets/_Project/Arte/Elenco/{name}/{name}Visual.prefab", $"Assets/_Project/Arte/Elenco/{name}/{name}Clipes.fbx", c => c == "parado" || c.StartsWith("correr"));
            MeasureWalk(ArteA1.CivilFolder + "/CivilVisual.prefab", ArteA1.CivilModel, c => c == "parado" || c.StartsWith("correr"));
            ArteA1.RunScript("ProvaArma", 560f, WalkScript);
        }

        static void MeasureWalk(string prefabPath, string clipsPath, Func<string, bool> wanted)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) { Debug.Log("[Andar] sem " + prefabPath); return; }
            var go = Object.Instantiate(prefab);
            var animator = go.GetComponentInChildren<Animator>();
            Vector3 B(HumanBodyBones b) => animator.GetBoneTransform(b).position;
            foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(clipsPath).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__", StringComparison.Ordinal) && wanted(c.name)).OrderBy(c => c.name))
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(clip.length * 30f));
                var rows = new List<float[]>();
                AnimationMode.StartAnimationMode();
                for (int f = 0; f < n; f++)
                {
                    AnimationMode.BeginSampling();
                    AnimationMode.SampleAnimationClip(animator.gameObject, clip, f / 30f);
                    AnimationMode.EndSampling();
                    Vector3 across = (B(HumanBodyBones.RightUpperArm) - B(HumanBodyBones.LeftUpperArm)).normalized;
                    Vector3 hips = Vector3.ProjectOnPlane(B(HumanBodyBones.RightUpperLeg) - B(HumanBodyBones.LeftUpperLeg), Vector3.up).normalized;
                    Vector3 up = (B(HumanBodyBones.Neck) - B(HumanBodyBones.Hips)).normalized, middle = (B(HumanBodyBones.Neck) + B(HumanBodyBones.Hips)) / 2f;
                    float arm = -999f, elbow = -999f, handMin = 999f, handMax = -999f;
                    foreach (bool rightSide in new[] { true, false })
                    {
                        float s = rightSide ? 1f : -1f;
                        Vector3 v = B(rightSide ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm) - B(rightSide ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
                        float side = Vector3.Dot(v, across) * s, hand = Vector3.Dot(B(rightSide ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand) - middle, across) * s;
                        arm = Mathf.Max(arm, Mathf.Atan2(side, -Vector3.Dot(v, up)) * Mathf.Rad2Deg);
                        elbow = Mathf.Max(elbow, side);
                        handMin = Mathf.Min(handMin, hand);
                        handMax = Mathf.Max(handMax, hand);
                    }
                    Vector3 feet = B(HumanBodyBones.RightFoot) - B(HumanBodyBones.LeftFoot), knees = B(HumanBodyBones.RightLowerLeg) - B(HumanBodyBones.LeftLowerLeg);
                    rows.Add(new[] { Vector3.Dot(feet, hips), Vector3.Dot(knees, hips), Vector3.ProjectOnPlane(feet, Vector3.up).magnitude, B(HumanBodyBones.Hips).y - go.transform.position.y, arm, elbow, handMin, handMax });
                }
                // Quanto o chão corre sob o pé enquanto ele pisa (bola do pé a menos de 1,5 cm do ponto mais baixo): é a velocidade em que o clipe não patina.
                var steps = new List<(Vector3 left, Vector3 right)>();
                int fine = Mathf.Max(4, Mathf.RoundToInt(clip.length * 120f));
                for (int f = 0; f <= fine; f++)
                {
                    AnimationMode.BeginSampling();
                    AnimationMode.SampleAnimationClip(animator.gameObject, clip, clip.length * f / fine);
                    AnimationMode.EndSampling();
                    steps.Add((B(HumanBodyBones.LeftToes), B(HumanBodyBones.RightToes)));
                }
                AnimationMode.StopAnimationMode();
                float dt = clip.length / fine;
                Vector3 ground = Vector3.zero;
                int touching = 0;
                var planted = new List<Vector3>(); // a mediana ignora a ponta do pé ao pisar e ao sair, que pesa muito nos passos curtos
                foreach (var foot in new[] { steps.Select(p => p.left).ToArray(), steps.Select(p => p.right).ToArray() })
                {
                    float low = foot.Min(p => p.y) + 0.015f;
                    for (int f = 0; f < fine; f++)
                        if (foot[f].y < low && foot[f + 1].y < low) { Vector3 v = Vector3.ProjectOnPlane(foot[f + 1] - foot[f], Vector3.up) / dt; ground += v; planted.Add(v); touching++; }
                }
                ground /= Mathf.Max(1, touching);
                float median = planted.Count == 0 ? 0f : planted.Select(v => Vector3.Dot(v, ground.normalized)).OrderBy(v => v).ElementAt(planted.Count / 2);
                float Mean(int i) => rows.Average(r => r[i]);
                float Max(int i) => rows.Max(r => r[i]);
                Debug.Log(FormattableString.Invariant($"[Andar] {go.name.Replace("Visual(Clone)", "")} {clip.name} {n}q pes lat {100 * Mean(0):0} (max {100 * Max(0):0}) joelhos {100 * Mean(1):0} afast max {100 * Max(2):0} quadril {100 * rows.Min(r => r[3]):0}-{100 * Max(3):0} braco {Mean(4):0} (max {Max(4):0}) cot fora {100 * Mean(5):0} maos lat {100 * rows.Min(r => r[6]):0}..{100 * Max(7):0} dura {clip.length:0.000}s chao {ground.magnitude:0.00} m/s mediana {median:0.00}"));
            }
            Object.DestroyImmediate(go);
        }

        static IEnumerator<float> WalkScript(List<string> errors)
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-lr-andar");
            string folder = Path.Combine(WalkDir, at >= 0 ? args[at + 1] : "agora");
            Directory.CreateDirectory(folder);
            at = Array.IndexOf(args, "-lr-fotos");
            var only = at >= 0 ? args[at + 1].Split(',') : null;
            ShaderUtil.allowAsyncCompilation = false;
            var views = new Etapa4_3a.GameViewSizes();
            views.Select(new Vector2Int(1280, 720));
            yield return 1f;
            float patience = Time.unscaledTime + 60f;
            while (ShaderUtil.anythingCompiling && Time.unscaledTime < patience) yield return 0.2f;
            ArteA1.NextRoom();
            yield return 1.5f;
            Time.captureDeltaTime = 1f / 30f;
            var ring = new Ring();
            var cam = Camera.main;
            var follow = Object.FindAnyObjectByType<RoomCamera>();
            Vector3 view = CombatMath.Flatten(cam.transform.forward), right = Vector3.Cross(Vector3.up, view);
            float gameSize = cam.orthographicSize;
            foreach (float w in Frames(40)) yield return w;

            void Near(bool on)
            {
                follow.enabled = !on;
                cam.orthographicSize = on ? CloseSize : gameSize;
                if (on) cam.transform.position = ring.player.transform.position + Vector3.up * 0.9f - cam.transform.forward * 30f;
            }

            // De perto, com a câmera presa no jogador; "act" muda o comando no meio.
            IEnumerable<float> Strip(string name, int frames, Vector3 aim, Vector2 move, Action<int> act = null, bool near = true)
            {
                if (only != null && !only.Contains(name)) yield break;
                ring.Reset();
                ring.Aim(aim, move);
                foreach (float w in Frames(25)) { Near(near); yield return w; }
                if (move != default) ring.Reset();
                for (int f = 0; f < frames; f++)
                {
                    act?.Invoke(f);
                    Near(near);
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"{name}-{f:00}.png"));
                    yield return 0f;
                }
                ring.Aim(aim);
                foreach (float w in Frames(15)) yield return w;
                Near(false);
            }

            // Uma volta com curvas e paradas: o mesmo comando no antes e no depois.
            void Tour(int f)
            {
                Vector2 way = f < 8 ? Vector2.zero : f < 22 ? Vector2.right : f < 36 ? new Vector2(-1f, -1f).normalized : f < 50 ? new Vector2(-1f, 1f).normalized : f < 62 ? Vector2.right : Vector2.zero;
                ring.Aim(way == Vector2.zero ? ring.ahead : right * way.x + view * way.y, way);
            }

            foreach (var step in new[]
            {
                Strip("parado", 12, -view, default),
                Strip("frente", 16, -view, Vector2.down),
                Strip("lado", 16, right, Vector2.right),
                Strip("costas", 16, view, Vector2.up),
                Strip("de-lado", 14, -view, Vector2.right),
                Strip("de-costas", 14, -view, Vector2.up),
                Strip("diagonal", 14, -view, new Vector2(1f, -1f).normalized),
                Strip("diagonal-tras", 14, -view, new Vector2(-1f, 1f).normalized),
                Strip("partir-parar", 24, right, default, f => ring.Aim(right, f < 14 ? Vector2.right : default)),
                Strip("virar", 20, right, Vector2.right, f => ring.Aim(f < 6 ? right : -right, f < 6 ? Vector2.right : Vector2.left)),
                Strip("soco", 20, right, default, f => { if (f == 2) ring.input.ScriptAttack(); }),
                Strip("soco-correndo", 24, right, Vector2.right, f => { ring.Aim(right, f < 6 || f > 16 ? Vector2.right : default); if (f == 6) ring.input.ScriptAttack(); }),
                Strip("esquiva", 20, right, Vector2.right, f => { if (f == 3) ring.input.ScriptDodge(); }),
                Strip("jogo", 72, right, default, Tour, false),
            })
                foreach (float w in step) yield return w;
            Time.captureDeltaTime = 0f;
            views.Clean();
        }
    }
}
