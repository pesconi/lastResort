using LastResort.Enemies;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// Barra de vida do chefão no alto da tela, com o nome, a fase e uma marca em cada limiar de troca de fase.
    /// Só aparece com um chefão vivo na sala. IMGUI provisório, como o resto da interface.
    /// </summary>
    public sealed class BossHud : MonoBehaviour
    {
        [SerializeField] private RoomDirector director;

        GUIStyle nameStyle;
        string phaseLine = string.Empty;
        int shownPhase = -1;

        void OnGUI()
        {
            if (LastResort.Style.MemoryOverlay.AnyShowing) return; // a memória ocupa a tela inteira: sem HUD nem dicas por cima
            var boss = BossBrain.Current;
            if (boss == null || boss.Combatant == null || boss.Combatant.IsDead) return;
            if (nameStyle == null)
                nameStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            if (shownPhase != boss.Phase)
            {
                shownPhase = boss.Phase;
                phaseLine = (director != null && director.Sector != null ? director.Sector.bossName : "Chefão") + "  ·  fase " + (boss.Phase + 1) + " de " + boss.PhaseCount;
            }

            float width = Mathf.Min(640f, Screen.width * 0.6f);
            var bar = new Rect((Screen.width - width) * 0.5f, 52f, width, 16f);
            GUI.Label(new Rect(bar.x, bar.y - 28f, bar.width, 26f), phaseLine, nameStyle);

            Color previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(new Rect(bar.x - 2, bar.y - 2, bar.width + 4, bar.height + 4), Texture2D.whiteTexture);
            GUI.color = new Color(0.95f, 0.5f, 0.12f);
            GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(boss.HealthFraction), bar.height), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 1f, 1f, 0.85f);
            for (int i = 0; i < boss.PhaseCount - 1; i++)
                GUI.DrawTexture(new Rect(bar.x + bar.width * boss.Threshold(i) - 1f, bar.y - 3f, 2f, bar.height + 6f), Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
