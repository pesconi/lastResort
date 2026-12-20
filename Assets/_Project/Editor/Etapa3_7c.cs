using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using LastResort.Combat;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Feedback;
using LastResort.Player;
using LastResort.Room;
using UnityEditor;
using UnityEngine;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Entrega 3.7c (melhorias sentidas): ícone, antes e depois na tela de escolha e efeito visível no golpe e na esquiva.
    /// Fumaça (sem <c>-quit</c>): limpa a primeira sala de combate, confere a tela e o efeito depois da escolha.
    /// Capturas (sem <c>-quit</c>, com gráficos): <c>C:\Projects\lastResort-builds\capturas-3-7c</c>.
    /// Nenhum valor de combate muda aqui; a conferência do texto está em <c>UpgradeTextTests</c>.
    /// </summary>
    public static class Etapa3_7c
    {
        const string Dir = "Assets/_Project/Dados/Melhorias/";
        const string CaptureDir = @"C:\Projects\lastResort-builds\capturas-3-7c";

        static UpgradeData Load(string file) => AssetDatabase.LoadAssetAtPath<UpgradeData>(Dir + file + ".asset");

        static void Press(PlayerInputReader input, string field)
        {
            var f = typeof(PlayerInputReader).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            f.SetValue(input, Time.time);
        }

        static void KillAll(RoomDirector director)
        {
            foreach (var e in Object.FindObjectsByType<EnemyBrain>().Where(e => e.gameObject.activeInHierarchy && !e.Combatant.IsDead))
                e.Combatant.ReceiveHit(new HitInfo(Team.Player, 100000, Vector3.forward, 0f));
        }

        /// <summary>Anda pela cápsula e limpa a primeira sala de combate. Devolve a tela quando ela abre, senão nulo.</summary>
        static UpgradeScreen DriveToUpgradeScreen(ref RoomDirector capsule, ref bool capsuleDone, ref float roomStart, ref RoomDirector seen)
        {
            var director = Object.FindAnyObjectByType<RoomDirector>();
            var player = Object.FindAnyObjectByType<PlayerController>();
            if (director == null || player == null) return null;
            float now = Time.unscaledTime;
            if (director != seen) { seen = director; roomStart = now; }
            if (!player.IsDead && player.Combatant.Health.Current < player.Combatant.Health.Max)
                player.Combatant.Health.SetCurrent(player.Combatant.Health.Max);
            if (now - roomStart < 0.8f) return null;

            if (RunState.Index == 0)
            {
                if (capsuleDone) return null;
                capsuleDone = true;
                capsule = director;
                Etapa3_4.Teleport(player, director.Exit.PassPoint);
                return null;
            }
            if (director == capsule) return null;
            if (director.Status == RoomDirector.Outcome.Fighting) KillAll(director);
            var screen = Object.FindAnyObjectByType<UpgradeScreen>();
            return screen != null && screen.IsShowing ? screen : null;
        }

        // ================================================================== Fumaça

        public static void SmokeTest()
        {
            float start = -1f, roomStart = 0f;
            RoomDirector seen = null, capsule = null;
            bool capsuleDone = false, done = false, chosen = false;
            int step = 0, stepFrame = 0;
            UpgradeScreen screen = null;
            PlayerController player = null;

            SmokeRunner.Run(Etapa3.ScenePath, "Etapa3_7c", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > 120f) { errors.Add("Tempo esgotado"); Finish(errors); return; }

                if (!chosen)
                {
                    // Com duas melhorias já acumuladas, para conferir que o antes carrega o que a tentativa tem.
                    if (frame == 1)
                    {
                        RunState.AddUpgrade(Load("LaminaAfiada"));
                        RunState.AddUpgrade(Load("Reflexo"));
                    }
                    screen = DriveToUpgradeScreen(ref capsule, ref capsuleDone, ref roomStart, ref seen);
                    if (screen == null) return;
                    player = Object.FindAnyObjectByType<PlayerController>();

                    if (screen.OfferLines.Count != screen.Offers.Count) errors.Add("Linhas de antes e depois não batem com as opções");
                    for (int i = 0; i < screen.Offers.Count; i++)
                    {
                        var lines = screen.OfferLines[i];
                        if (lines.Count == 0) errors.Add("Opção sem antes e depois: " + screen.Offers[i].displayName);
                        foreach (var l in lines) if (l.before == l.after) errors.Add(screen.Offers[i].displayName + ": antes e depois iguais (" + l + ")");
                        if (UpgradeIcons.LitPixels(UpgradeIcons.For(screen.Offers[i])) < 60) errors.Add("Ícone vazio: " + screen.Offers[i].displayName);
                        Debug.Log("[Etapa3_7c] " + screen.Offers[i].displayName + " | " + string.Join(" ; ", lines.Select(l => l.ToString())));
                    }
                    // O antes da tela é o jogador de agora (base + as 2 já pegas).
                    foreach (var l in screen.OfferLines[0])
                    {
                        string now1 = UpgradeInfo.Format(l.stat, UpgradeInfo.Value(player.Tuning, l.stat));
                        if (l.before != now1) errors.Add("Antes (" + l.before + ") difere do número do jogador agora (" + now1 + ") em " + l.label);
                    }
                    if (player.Effects == null || !player.Effects.SwingEffectOn || !player.Effects.DodgeEffectOn)
                        errors.Add("Efeito não ligou com as melhorias já acumuladas");

                    var tuningBefore = JsonUtility.ToJson(player.Tuning);
                    screen.Choose(0);
                    chosen = true;
                    if (screen.IsShowing) errors.Add("A tela não fechou depois da escolha");
                    if (JsonUtility.ToJson(player.Tuning) == tuningBefore) errors.Add("A escolha não mudou nenhum número do jogador");
                    if (player.Effects == null) { errors.Add("Sem efeito depois da escolha"); Finish(errors); return; }
                    Press(Object.FindAnyObjectByType<PlayerInputReader>(), "attackPressedAt"); // golpe de verdade
                    return;
                }

                stepFrame++;
                var fx = player.Effects;
                if (step == 0)
                {
                    // Golpe: o arco aparece enquanto a janela de impacto está ativa. O aperto é refeito a cada quadro enquanto o golpe
                    // não começa: o primeiro quadro depois da escolha pode demorar mais que a memória do botão (a tela nova monta texto).
                    if (stepFrame < 20 && !player.SwingVisual.activeSelf) Press(Object.FindAnyObjectByType<PlayerInputReader>(), "attackPressedAt");
                    if (player.SwingVisual.activeSelf)
                    {
                        if (!fx.ArcVisible) errors.Add("Golpe ativo sem o arco colorido");
                        step = 1; stepFrame = 0;
                    }
                    else if (stepFrame > 600) { errors.Add("O golpe não chegou à janela de impacto"); Finish(errors); }
                }
                else if (step == 1)
                {
                    if (stepFrame == 1) return;
                    if (!player.SwingVisual.activeSelf && stepFrame > 600) { errors.Add("Golpe não terminou"); Finish(errors); return; }
                    if (!player.SwingVisual.activeSelf)
                    {
                        if (fx.ArcVisible) errors.Add("O arco ficou aceso depois do golpe");
                        Press(Object.FindAnyObjectByType<PlayerInputReader>(), "dodgePressedAt");
                        step = 2; stepFrame = 0;
                    }
                }
                else if (step == 2)
                {
                    if (player.IsDodging)
                    {
                        if (!fx.TrailEmitting) errors.Add("Esquiva sem rastro");
                        step = 3; stepFrame = 0;
                    }
                    else if (stepFrame > 600) { errors.Add("A esquiva não começou"); Finish(errors); }
                }
                else if (step == 3 && !player.IsDodging)
                {
                    if (fx.TrailEmitting) errors.Add("Rastro continuou depois da esquiva");
                    // A morte zera as melhorias: sem nenhuma, o efeito some.
                    player.ApplyUpgrades(new UpgradeData[0]);
                    if (fx.SwingEffectOn || fx.DodgeEffectOn) errors.Add("Efeito não zerou com a lista vazia");
                    Finish(errors);
                }
            }, null);

            void Finish(List<string> errors)
            {
                done = true;
                Debug.Log("[Etapa3_7c] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa3_7c] " + e);
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }

        // ================================================================== Capturas

        /// <summary>Rodar sem -quit e sem -nographics. Grava a tela de escolha, o golpe e a esquiva sem e com melhorias.</summary>
        public static void Capturas()
        {
            Directory.CreateDirectory(CaptureDir);
            float start = -1f, roomStart = 0f, stepAt = 0f;
            RoomDirector seen = null, capsule = null;
            bool capsuleDone = false, done = false;
            int step = 0;
            PlayerController player = null;
            UpgradeScreen screen = null;
            Camera cam = null;
            Vector3 dodgeFrom = Vector3.zero;
            RenderTexture rt = null;

            SmokeRunner.Run(Etapa3.ScenePath, "Capturas3_7c", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > 150f) { errors.Add("Tempo esgotado"); Finish(errors); return; }

                if (step == 0)
                {
                    if (frame == 1) { RunState.AddUpgrade(Load("LaminaAfiada")); RunState.AddUpgrade(Load("Reflexo")); }
                    screen = DriveToUpgradeScreen(ref capsule, ref capsuleDone, ref roomStart, ref seen);
                    if (screen == null) return;
                    player = Object.FindAnyObjectByType<PlayerController>();
                    step = 1; stepAt = now;
                }
                else if (step == 1 && now - stepAt > 0.6f)
                {
                    var gameView = System.Type.GetType("UnityEditor.GameView,UnityEditor");
                    var window = EditorWindow.GetWindow(gameView);
                    window.Show();
                    window.position = new Rect(0, 0, 1920, 1110);
                    window.Repaint();
                    ScreenCapture.CaptureScreenshot(Path.Combine(CaptureDir, "01_tela_de_escolha.png"));
                    step = 2; stepAt = now;
                }
                else if (step == 2 && now - stepAt > 0.6f)
                {
                    // Volta à base para a comparação: golpe e esquiva sem nenhuma melhoria, depois com várias.
                    cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
                    rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    screen.Choose(0);
                    player.ApplyUpgrades(new UpgradeData[0]);
                    foreach (var e in Object.FindObjectsByType<EnemyBrain>()) e.gameObject.SetActive(false);
                    Time.timeScale = 1f;
                    player.SwingVisual.SetActive(true);
                    step = 3; stepAt = now;
                }
                else if (step == 3 && now - stepAt > 0.3f)
                {
                    Shoot(cam, rt, "02_golpe_sem_melhoria.png");
                    player.SwingVisual.SetActive(false);
                    var all = new[] { "LaminaAfiada", "ArcoLargo", "Alcance", "GolpeLargo", "Reflexo", "Impulso", "DeslizeLongo", "PassoLeve" }.Select(Load).ToList();
                    player.ApplyUpgrades(all);
                    player.SwingVisual.SetActive(true);
                    step = 4; stepAt = now;
                }
                else if (step == 4 && now - stepAt > 0.3f)
                {
                    Shoot(cam, rt, "03_golpe_com_melhorias.png");
                    player.SwingVisual.SetActive(false);
                    Press(Object.FindAnyObjectByType<PlayerInputReader>(), "dodgePressedAt");
                    dodgeFrom = player.transform.position;
                    step = 5; stepAt = now;
                }
                else if (step == 5 && player.IsDodging && (player.transform.position - dodgeFrom).sqrMagnitude > 2.5f)
                {
                    Shoot(cam, rt, "04_esquiva_com_melhorias.png");
                    cam.targetTexture = null;
                    Finish(errors);
                }
                else if (step == 5 && now - stepAt > 3f) { errors.Add("Esquiva não começou"); Finish(errors); }
            }, null);

            void Shoot(Camera c, RenderTexture target, string file)
            {
                c.targetTexture = target;
                c.Render();
                var previous = RenderTexture.active;
                RenderTexture.active = target;
                var tex = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                tex.Apply();
                RenderTexture.active = previous;
                c.targetTexture = null;
                File.WriteAllBytes(Path.Combine(CaptureDir, file), tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }

            void Finish(List<string> errors)
            {
                done = true;
                Debug.Log("[Capturas3_7c] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Capturas3_7c] " + e);
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }
    }
}
