using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using LastResort.Combat;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Feedback;
using LastResort.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Rastro do golpe do jogo normal (sem <c>-quit</c>): com o relógio fixo em 60 quadros, a lâmina bate num alvo parado com cada melhoria, pacto,
    /// fusão e melhoria do corpo, e cada quadro (fase, posição, dano, recarga, disco do golpe) entra numa conta. O resultado é comparado com
    /// <c>Editor/Rastro/lamina.txt</c>, gravado ANTES de a arma passar a vir de dados: uma linha diferente = o jogo normal mudou.
    /// <c>-lr-gravar</c> grava de novo (só quando uma mudança de número da lâmina for de propósito).
    /// </summary>
    public static partial class ProvaArma
    {
        const string GoldenPath = "Assets/_Project/Editor/Rastro/lamina.txt";
        const int ScenarioFrames = 130;

        public static void Rastro()
        {
            bool record = Environment.GetCommandLineArgs().Contains("-lr-gravar");
            List<(string name, List<UpgradeData> cards, List<UpgradeModifier> body)> scenarios = null;
            var lines = new List<string>();
            var trace = new StringBuilder();
            PlayerController player = null;
            PlayerInputReader input = null;
            Combatant target = null;
            Vector3 home = default;
            int index = 0, step = -1, hits = 0;

            SmokeRunner.Run("Assets/Scenes/Combate.unity", "Rastro", int.MaxValue, (frame, errors) =>
            {
                Time.captureDeltaTime = 1f / 60f; // só vale dentro do Play
                if (player == null)
                {
                    if (frame < 5) return;
                    AudioListener.volume = 0f;
                    scenarios = Scenarios(); // dentro do Play: os assets lidos antes são descarregados na entrada
                    player = Object.FindAnyObjectByType<PlayerController>();
                    input = Object.FindAnyObjectByType<PlayerInputReader>();
                    foreach (var f in Object.FindObjectsByType<CombatFeedback>()) f.enabled = false; // o congelamento do impacto usa o relógio real
                    foreach (var e in Object.FindObjectsByType<EnemyBrain>())
                    {
                        e.enabled = false;
                        e.GetComponent<NavMeshAgent>().enabled = false;
                        if (target == null) target = e.Combatant;
                        else e.transform.position += Vector3.right * 200f;
                    }
                    target.Damaged += _ => hits++;
                    player.Combatant.GodMode = true;
                    home = player.transform.position;
                    return;
                }
                if (step < 0)
                {
                    player.ApplyBody(scenarios[index].body);
                    player.ApplyUpgrades(scenarios[index].cards);
                    PlacePlayer(player, home);
                    target.Health.Reset(100000);
                    target.transform.position = home + Vector3.forward * 1.5f;
                    Physics.SyncTransforms();
                    input.Script(Vector2.zero, new Vector2(-0.7071f, 0.7071f)); // frente do mundo, na câmera isométrica
                    trace.Clear();
                    hits = 0;
                    step = 0;
                    return;
                }
                // Um golpe; outro apertado cedo (0,1 s antes de poder); esquiva que corta a recuperação; golpe depois da esquiva.
                if (step == 5 || step == 28 || step == 80) input.ScriptAttack();
                if (step == 50) input.ScriptDodge();
                if (step == 75) PlacePlayer(player, home);
                Vector3 p = player.transform.position;
                trace.Append(player.Phase).Append(' ').Append(F(player.PhaseProgress)).Append(' ').Append(F(p.x)).Append(' ').Append(F(p.z)).Append(' ')
                    .Append(target.Health.Current).Append(' ').Append(F(player.DodgeReadiness)).Append(' ').Append(player.SwingVisual.activeSelf ? 1 : 0).Append('\n');
                if (++step < ScenarioFrames) return;
                var t = player.Tuning;
                trace.Append(JsonUtility.ToJson(t.attack)).Append(player.WeaponName);
                using (var sha = SHA256.Create())
                    lines.Add(scenarios[index].name + " | acertos " + hits + " | dano " + (100000 - target.Health.Current) + " | "
                        + BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(trace.ToString())), 0, 8).Replace("-", ""));
                if (hits == 0) errors.Add("Nenhum acerto em " + scenarios[index].name);
                step = -1;
                if (++index < scenarios.Count) return;

                if (record) File.WriteAllLines(GoldenPath, lines);
                else
                {
                    var golden = File.ReadAllLines(GoldenPath);
                    if (golden.Length != lines.Count) errors.Add("Cenários: " + lines.Count + ", gravados " + golden.Length);
                    for (int i = 0; i < Mathf.Min(golden.Length, lines.Count); i++)
                        if (golden[i] != lines[i]) errors.Add("Mudou: [" + golden[i] + "] agora [" + lines[i] + "]");
                }
                Debug.Log("[Rastro] " + lines.Count + " cenários " + (record ? "gravados" : "comparados") + "; erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Rastro] " + e);
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }, null);
        }

        static string F(float v) => Mathf.RoundToInt(v * 1000f).ToString();

        static void PlacePlayer(PlayerController player, Vector3 at)
        {
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.position = at;
            body.enabled = true;
        }

        static List<(string name, List<UpgradeData> cards, List<UpgradeModifier> body)> Scenarios()
        {
            var none = new List<UpgradeModifier>();
            var cards = LoadAll<UpgradeData>("Assets/_Project/Dados/Melhorias").Concat(LoadAll<UpgradeData>("Assets/_Project/Dados/Fusoes")).ToList();
            var list = new List<(string, List<UpgradeData>, List<UpgradeModifier>)> { ("sem nada", new List<UpgradeData>(), none) };
            foreach (var c in cards) list.Add((c.name, new List<UpgradeData> { c }, none));
            var body = new List<UpgradeModifier>
            {
                new UpgradeModifier(UpgradeStat.Damage, UpgradeOperation.Add, 4f), new UpgradeModifier(UpgradeStat.Reach, UpgradeOperation.Add, 0.2f),
                new UpgradeModifier(UpgradeStat.AttackRecovery, UpgradeOperation.Multiply, 0.94f),
            };
            list.Add(("corpo", new List<UpgradeData>(), body));
            list.Add(("tudo", cards, body));
            return list;
        }

        static IEnumerable<T> LoadAll<T>(string folder) where T : Object =>
            AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { folder }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p, StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<T>);
    }
}
