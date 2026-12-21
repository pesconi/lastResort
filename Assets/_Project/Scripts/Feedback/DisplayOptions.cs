using LastResort.Core;
using LastResort.Room;
using UnityEngine;

namespace LastResort.Feedback
{
    /// <summary>
    /// Opções de tela do jogador (4.11): mostrar o número do dano tomado e do dano causado. Guardadas em
    /// <c>opcoes.json</c> ao lado do volume; padrão ligado. Lidas no primeiro uso.
    /// </summary>
    public static class DisplayOptions
    {
        static bool loaded, showTaken = true, showDealt = true;

        public static string OptionsPath => AudioService.OptionsPath;

        public static bool ShowTaken { get { Ensure(); return showTaken; } }
        public static bool ShowDealt { get { Ensure(); return showDealt; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { loaded = false; showTaken = showDealt = true; }

        /// <summary>Relê do disco (testes, ou depois de mudar <see cref="Persistence.FolderOverride"/>).</summary>
        public static void Reload()
        {
            var options = OptionsStore.Load(OptionsPath, out _);
            showTaken = options.showDamageTaken;
            showDealt = options.showDamageDealt;
            loaded = true;
        }

        public static bool SetShowTaken(bool on) { Ensure(); showTaken = on; return Save(); }
        public static bool SetShowDealt(bool on) { Ensure(); showDealt = on; return Save(); }

        static void Ensure() { if (!loaded) Reload(); }

        static bool Save() => OptionsStore.Save(OptionsPath, new OptionsStore.Options(AudioService.Master, showTaken, showDealt));
    }
}
