using LastResort.Player;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// Interface mínima do protótipo em cinza: vida, recarga da esquiva e contagem. Sem dica de controles na tela (ficam no menu e na pausa, em Controles).
    /// Feita em IMGUI de propósito (descartável até a etapa de acabamento); os textos só são refeitos quando mudam.
    /// </summary>
    public sealed class CombatHud : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private RoomDirector director;

        GUIStyle label, centered, hintStyle;
        string roomLine = string.Empty;
        int shownSector = -1, shownIndex = -1, shownRuns = -1;
        string stats = string.Empty;
        int shownDeaths = -1, shownClears = -1;

        void OnGUI()
        {
            if (LastResort.Style.MemoryOverlay.AnyShowing || FinalScene.CreditsShowing) return; // a memória ocupa a tela inteira: sem HUD nem dicas por cima
            // No corredor do final não há combate: sem barra de vida nem contadores por cima da cena.
            if (player == null || (director != null && director.IsFinal)) return;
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

            if (director == null) return;
            if (director.HasExit && RunState.HasRun)
            {
                GUI.Label(new Rect(20, 76, 400, 22), RoomLine(), label);
                if (director.Status == RoomDirector.Outcome.Cleared)
                {
                    string hint = !RunState.IsLastRoom ? "Porta aberta: siga para a próxima sala"
                        : director.NextSector != null ? "Chefão vencido: a porta leva ao setor " + director.NextSector.number
                        : "Chefão vencido: a porta leva ao fim do ciclo";
                    GUI.Label(new Rect(0, Screen.height * 0.12f, Screen.width, 40), hint, hintStyle);
                    return;
                }
            }
            string message = director.Status switch
            {
                RoomDirector.Outcome.PlayerDied => "Morreu. Reimprimindo..." + DeathYield(),
                RoomDirector.Outcome.Cleared => "Sala limpa",
                _ => null,
            };
            if (message != null) GUI.Label(new Rect(0, 0, Screen.width, Screen.height * 0.6f), message, centered);
        }

        /// <summary>Quanto a tentativa que acabou de terminar rendeu para o corpo.</summary>
        static string DeathYield()
        {
            var last = AttemptLog.Last;
            if (last == null || BodyState.Catalog == null) return "";
            return "\nA tentativa rendeu +" + last.currencyEarned + " " + BodyState.CurrencyName + " (saldo " + BodyState.Currency + ")";
        }

        string RoomLine()
        {
            if (shownSector != RunState.Sector || shownIndex != RunState.Index || shownRuns != RunState.Runs)
            {
                shownSector = RunState.Sector;
                shownIndex = RunState.Index;
                shownRuns = RunState.Runs;
                string room = RunState.Index == 0
                    ? (RunState.IsCapsule ? "cápsula de impressão" : "entrada") + "    (" + RunState.Sequence.Length + " salas)"
                    : "sala " + RunState.Index + " de " + (RunState.Sequence.Length - 1) + (RunState.IsBossRoom ? " (chefão)" : "");
                roomLine = "Setor " + RunState.Sector + ": " + room;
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
