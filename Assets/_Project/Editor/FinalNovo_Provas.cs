using System.Collections.Generic;
using System.IO;
using System.Linq;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Feedback;
using LastResort.Diagnostics;
using LastResort.Player;
using LastResort.Room;
using LastResort.Style;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Capturas (com placa) e fumaça do final novo, do botão à última memória, sem <c>-quit</c>. O jogo está parado o
    /// tempo todo nesse trecho: a fumaça confere que a queda, o tremor, a câmera e as explosões andam mesmo assim.
    /// </summary>
    public static partial class FinalNovo
    {
        const string PhotoDir = "C:/Projects/lastResort-builds/capturas-final-novo";

        public static void Capturas()
        {
            ShaderUtil.allowAsyncCompilation = false;
            ArteA1.RunScript("FinalNovo", 200f, errors => Script(errors, true), onlyCivilians: false, mode: TestStartMode.Final);
        }

        public static void SmokeTest() =>
            ArteA1.RunScript("FinalNovo", 200f, errors => Script(errors, false), onlyCivilians: false, mode: TestStartMode.Final);

        static IEnumerator<float> Script(List<string> errors, bool photos)
        {
            void Check(bool ok, string what) { if (!ok) errors.Add(what); }
            void Shot(string name) { if (photos) ScreenCapture.CaptureScreenshot(PhotoDir + "/" + name + ".png"); }
            Etapa4_3a.GameViewSizes views = null;
            if (photos)
            {
                Directory.CreateDirectory(PhotoDir);
                foreach (var old in Directory.GetFiles(PhotoDir)) File.Delete(old);
                views = new Etapa4_3a.GameViewSizes();
                views.Select(new Vector2Int(1920, 1080));
            }
            FinalScene final;
            while ((final = Object.FindAnyObjectByType<FinalScene>()) == null || !final.Active) yield return 0.2f;
            yield return 1f;
            var shelves = FinalShelves.Instance;
            Check(shelves != null, "O final novo não está ligado");
            if (shelves == null) yield break;
            Check(shelves.Pods.Count == 78, "Cápsulas: " + shelves.Pods.Count);
            Check(shelves.Pods.Count(p => p.near) == 7 && shelves.Pods.Where(p => p.near).All(p => p.inside != null && p.lamp != null), "Nítidas fora de 7 ou vazias");
            Check(shelves.GetComponentsInChildren<Collider>(true).Length == 0 && shelves.GetComponentsInChildren<Combatant>(true).Length == 0, "Final novo com colisor ou com alguém que se fere");
            Check(!shelves.GetComponentsInChildren<Animator>().Any(), "Alguém à vista antes do botão");

            var hero = Object.FindAnyObjectByType<PlayerController>();
            var memory = Object.FindAnyObjectByType<MemoryOverlay>();
            FinalRun.Put(hero, final.Room.Wife.position - Vector3.forward * 3.5f);
            float limit = Time.realtimeSinceStartup + 20f;
            while (final.Sequence.Stage != FinalStage.Approach && Time.realtimeSinceStartup < limit)
            {
                if (memory.IsShowing) memory.Skip();
                yield return 0.1f;
            }
            FinalRun.Put(hero, final.Room.Button.position - Vector3.forward);
            yield return 1f;
            Shot("00-antes");
            yield return 0.5f;
            Check(final.PressButton(), "O botão não respondeu");

            var view = Camera.main;
            var wife = shelves.GetComponentInParent<FinalScenery>().Wife.GetComponentInChildren<Animator>();
            float size = view.orthographicSize, thrown = 0f, longest = 0f, before = 0f;
            var places = new HashSet<Vector3>();
            int burning = 0;
            bool stopped = true, kneeling = false;
            int seen = 0, cuts = AudioService.Cuts;
            var inside = new List<string>();
            var heard = new List<SoundCue>();
            System.Action<SoundCue> listen = cue => { if (cue >= SoundCue.FinalTremor && cue <= SoundCue.FinalFlash) heard.Add(cue); };
            AudioService.CuePlayed += listen;
            var times = new Queue<float>(new[] { 0.6f, 1.6f, 3f, 4.4f, 6f, 8.4f, 8.95f, 9.6f, 10.45f, 11.1f, 11.85f, 12.4f, 13.05f, 13.4f, 13.85f });
            var closes = new Queue<float>(new[] { 3.5f, 3.8f, 4.1f, 4.4f, 4.8f, 5.3f, 7f, 11f });
            limit = Time.realtimeSinceStartup + 40f;
            while (final.Sequence.Stage != FinalStage.FinalMemory && Time.realtimeSinceStartup < limit)
            {
                float since = shelves.Since;
                if (since > 0.2f)
                {
                    stopped &= Time.timeScale == 0f;
                    places.Add(view.transform.position);
                    longest = Mathf.Max(longest, since - before);
                    burning = Mathf.Max(burning, shelves.GetComponentsInChildren<ParticleSystem>().Count(p => p.particleCount > 0));
                    kneeling |= wife.GetCurrentAnimatorStateInfo(0).IsName("joelhos");
                    thrown = Mathf.Max(thrown, wife.GetCurrentAnimatorStateInfo(0).IsName("queda") ? wife.GetCurrentAnimatorStateInfo(0).normalizedTime : 0f);
                }
                before = Mathf.Max(0f, since);
                for (; seen < shelves.Fired; seen++)
                    foreach (var place in shelves.Places(seen))
                    {
                        // Sempre no quadro de 16:9 do jogo: sem captura, o batch abre a janela em 4:3 e corta os lados.
                        Vector3 at = view.WorldToViewportPoint(place);
                        at.x = 0.5f + (at.x - 0.5f) * view.aspect / (16f / 9f);
                        inside.Add($"{seen}: {at.x:0.00} {at.y:0.00}");
                        Check(at.x > 0.02f && at.x < 0.98f && at.y > 0.02f && at.y < 0.98f, "Explosão fora do quadro: " + inside[inside.Count - 1]);
                    }
                if (photos && times.Count > 0 && since >= times.Peek()) Shot("t" + times.Dequeue().ToString("00.00").Replace(',', '.'));
                if (photos && closes.Count > 0 && since >= closes.Peek()) Close(wife, "braco-" + closes.Dequeue().ToString("00.0").Replace(',', '.'));
                yield return 0f;
            }
            Check(final.Sequence.Stage == FinalStage.FinalMemory, "A última memória não veio: " + final.Sequence.Stage);
            Check(before > FinalTimeline.EndAt - 0.5f, "A cena acabou cedo: " + before);
            Check(stopped, "O jogo voltou a andar no meio da cena");
            Check(shelves.PeopleShown && shelves.WifeFell && shelves.HoleShown, "Faltou gente, queda ou rombo");
            Check(shelves.Fired == FinalTimeline.Blasts.Length, "Explosões: " + shelves.Fired);
            Check(kneeling && thrown > 0.3f, "A esposa não caiu com o jogo parado (" + thrown + ")");
            Check(places.Count > 60 && view.orthographicSize < size - 1f, "Câmera ou tremor parados: " + places.Count + " lugares, " + size + " para " + view.orthographicSize);
            Check(inside.Count == (FinalTimeline.Blasts.Length - 1) * 2, "Explosões dos dois lados: " + inside.Count);
            Check(AudioService.Cuts == cuts + 1, "O som não foi cortado na última memória: " + (AudioService.Cuts - cuts));
            Debug.Log("[FinalNovo] explosões no quadro (x y de 0 a 1): " + string.Join(" | ", inside));
            Check(burning >= 4, "Fogo e fumaça parados: " + burning);
            Debug.Log($"[FinalNovo] cena de {before:0.0} s, {places.Count} posições de câmera, {burning} partículas acesas juntas, maior intervalo {longest:0.00} s");

            yield return 1.5f;
            Shot("20-memoria");
            yield return 0.5f;
            limit = Time.realtimeSinceStartup + 20f;
            while (!FinalScene.CreditsShowing && Time.realtimeSinceStartup < limit)
            {
                if (memory.IsShowing) memory.Skip();
                yield return 0f;
            }
            Check(FinalScene.CreditsShowing, "Os créditos não vieram");
            AudioService.CuePlayed -= listen;
            string sounds = string.Join(" ", heard);
            Debug.Log("[FinalNovo] sons: " + sounds);
            Check(sounds == "FinalTremor FinalFall FinalSilence FinalRumble FinalBlastFar FinalBlastFar FinalBlastNear FinalBlastNear FinalBlastNear FinalFlash", "Sons fora de ordem: " + sounds);
            Shot("21-clarao");
            yield return 1f;
            Shot("22-creditos");
            yield return 1f;
            views?.Clean();
        }

        /// <summary>Seis vistas de perto, em volta dela e no ângulo do jogo, no mesmo quadro.</summary>
        static void Close(Animator wife, string name)
        {
            const int side = 480;
            var eye = new GameObject("Olho").AddComponent<Camera>();
            eye.enabled = false;
            eye.CopyFrom(Camera.main);
            eye.orthographic = true;
            eye.orthographicSize = 1.05f;
            eye.nearClipPlane = 0.05f;
            var target = new RenderTexture(side, side, 24, RenderTextureFormat.ARGB32);
            eye.targetTexture = target;
            var lamp = new GameObject("Luz da foto").AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 6f;
            lamp.intensity = 6f;
            var sheet = new Texture2D(side * 3, side * 2, TextureFormat.RGB24, false);
            Vector3 middle = wife.transform.position + Vector3.up * 0.75f;
            var game = Camera.main.transform.rotation;
            for (int i = 0; i < 6; i++)
            {
                var turn = i == 5 ? game : Quaternion.Euler(18f, wife.transform.eulerAngles.y + 180f + i * 72f, 0f);
                eye.transform.SetPositionAndRotation(middle - turn * Vector3.forward * 2.4f, turn);
                lamp.transform.position = eye.transform.position;
                eye.Render();
                RenderTexture.active = target;
                sheet.ReadPixels(new Rect(0, 0, side, side), i % 3 * side, (1 - i / 3) * side);
            }
            RenderTexture.active = null;
            File.WriteAllBytes(PhotoDir + "/" + name + ".png", sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
            Object.DestroyImmediate(eye.gameObject);
            Object.DestroyImmediate(lamp.gameObject);
            Object.DestroyImmediate(target);
        }
    }
}
