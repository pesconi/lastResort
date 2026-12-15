using LastResort.Player;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// Interface mínima do protótipo em cinza: vida, recarga da esquiva, contagem e controles.
    /// Feita em IMGUI de propósito (descartável até a etapa de acabamento); os textos só são refeitos quando mudam.
    /// </summary>
    public sealed class CombatHud : MonoBehaviour
    {
        const string Controls =
            "Teclado e mouse: WASD mover · mouse mira · botão esquerdo ataca · Espaço ou botão direito esquiva\n" +
            "Controle: analógico esquerdo move · direito mira · X/Quadrado ou RB ataca · A/X ou LB esquiva";

        [SerializeField] private PlayerController player;
        [SerializeField] private RoomDirector director;

        GUIStyle label, centered, hintStyle;
        string roomLine = string.Empty;
        int shownIndex = -1, shownRuns = -1;
        string stats = string.Empty;
        int shownDeaths = -1, shownClears = -1;

        void OnGUI()
        {
            if (player == null) return;
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { fontSize = 14 };
                centered = new GUIStyle(GUI.skin.label) { fontSize = 32, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                hintStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
            }

            if (shownDeaths != RunStats.Deaths || shownClears != RunStats.Clears)
            {
                shownDeaths = RunStats.Deaths;
                shownClears = RunStats.Clears;
                stats = "Salas limpas: " + shownClears + "    Mortes: " + shownDeaths;
            }

            var health = player.Combatant.Health;
            Bar(new Rect(20, 20, 260, 18), health.Fraction, new Color(0.8f, 0.15f, 0.1f));
            Bar(new Rect(20, 42, 260, 6), player.DodgeReadiness, new Color(0.85f, 0.85f, 0.85f));
            GUI.Label(new Rect(20, 54, 400, 22), stats, label);
            GUI.Label(new Rect(20, Screen.height - 50, Screen.width - 40, 44), Controls, label);

            if (director == null) return;
            if (director.HasExit && RunState.HasRun)
            {
                GUI.Label(new Rect(20, 76, 400, 22), RoomLine(), label);
                if (director.Status == RoomDirector.Outcome.Cleared)
                {
                    string hint = !RunState.IsLastRoom ? "Porta aberta: siga para a próxima sala"
                        : RunState.IsBossRoom ? "Chefe vencido: a porta leva ao fim do setor"
                        : "Fim do setor por enquanto: a porta reimprime o setor";
                    GUI.Label(new Rect(0, Screen.height * 0.12f, Screen.width, 40), hint, hintStyle);
                    return;
                }
            }
            string message = director.Status switch
            {
                RoomDirector.Outcome.PlayerDied => "Morreu. Reimprimindo...",
                RoomDirector.Outcome.Cleared => "Sala limpa",
                _ => null,
            };
            if (message != null) GUI.Label(new Rect(0, 0, Screen.width, Screen.height * 0.6f), message, centered);
        }

        string RoomLine()
        {
            if (shownIndex != RunState.Index || shownRuns != RunState.Runs)
            {
                shownIndex = RunState.Index;
                shownRuns = RunState.Runs;
                roomLine = RunState.Index == 0
                    ? "Cápsula de impressão    (setor de " + RunState.Sequence.Length + " salas)"
                    : RunState.IsBossRoom ? "Sala " + RunState.Index + " de " + (RunState.Sequence.Length - 1) + ": chefão"
                    : "Sala " + RunState.Index + " de " + (RunState.Sequence.Length - 1);
            }
            return roomLine;
        }

        static void Bar(Rect area, float fraction, Color fill)
        {
            Color previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = fill;
            GUI.DrawTexture(new Rect(area.x, area.y, area.width * Mathf.Clamp01(fraction), area.height), Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
