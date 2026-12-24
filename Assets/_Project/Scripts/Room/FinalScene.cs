using LastResort.Core;
using LastResort.Feedback;
using LastResort.Player;
using LastResort.Style;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace LastResort.Room
{
    /// <summary>
    /// O final trágico (fatia 4.3), só ativo no corredor (<see cref="RoomDirector.IsFinal"/>). Conduz a
    /// <see cref="FinalSequence"/>: o jogador chega diante da esposa e toca a memória 21; passa por ela (sem poder feri-la)
    /// e aperta o botão (E ou X do controle); o filtro cai (material e pós-processamento), a Voz diz "missão cumprida" e se
    /// cala; vem a memória 22; créditos; volta ao menu. O save marca "primeiro ciclo concluído" no botão. IMGUI provisório.
    /// </summary>
    public sealed class FinalScene : MonoBehaviour
    {
        public const string VoiceText = "Missão cumprida.";
        const float RevealSeconds = 3f, VoiceSeconds = 3.5f, SilenceSeconds = 2f, CreditsSeconds = 16f, ButtonRange = 1.8f;
        static readonly string[] Credits =
        {
            "LASTRESORT", "(nome provisório)", "", "Um jogo da", "JUNGLE DEGREE", "", "Fim do primeiro ciclo", "", "Créditos provisórios",
        };

        [SerializeField] private RoomDirector director;
        [SerializeField] private RoomLoader loader;
        [SerializeField] private PlayerController player;
        [SerializeField] private MemoryOverlay memory;
        [SerializeField] private VoiceBanner voice;
        [Tooltip("Volume do filtro (o visual de sempre): o peso cai a zero quando o filtro cai.")]
        [SerializeField] private Volume filterVolume;
        [SerializeField] private string menuScene = "Menu";

        FinalRoom room;
        float stageStart, filterBase = 1f;
        Volume revealVolume;
        GUIStyle big, small, prompt;
        bool voiceSpoken, silenced;

        public FinalSequence Sequence { get; } = new FinalSequence();
        public bool Active => room != null;
        public FinalRoom Room => room;
        /// <summary>Os créditos cobrem a tela (o HUD some).</summary>
        public static bool CreditsShowing { get; private set; }

        void Start()
        {
            if (director == null || !director.IsFinal || loader == null || loader.Current == null) { enabled = false; return; }
            room = loader.Current.GetComponent<FinalRoom>();
            if (room == null) { enabled = false; return; }
            if (filterVolume != null) filterBase = filterVolume.weight;
            // Pós-processamento da revelação: cores de verdade, sem o filtro frio.
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var color = profile.Add<UnityEngine.Rendering.Universal.ColorAdjustments>(true);
            color.saturation.Override(22f);
            color.colorFilter.Override(new Color(1.1f, 0.9f, 0.78f));
            color.postExposure.Override(0.2f);
            var go = new GameObject("Pos Revelacao");
            revealVolume = go.AddComponent<Volume>();
            revealVolume.isGlobal = true;
            revealVolume.priority = 15f;
            revealVolume.weight = 0f;
            revealVolume.sharedProfile = profile;
            if (memory != null) memory.Closed += OnMemoryClosed;
            stageStart = Time.unscaledTime;
        }

        void OnDestroy()
        {
            CreditsShowing = false;
            Release();
        }

        void Release()
        {
            if (memory != null) memory.Closed -= OnMemoryClosed;
        }

        void OnMemoryClosed(LastResort.Data.MemoryData data)
        {
            if (data == null) return;
            if (data.number == StoryProgress.WifeMemory && Sequence.WifeMemoryClosed()) stageStart = Time.unscaledTime;
            else if (data.number == StoryProgress.FinalMemory && Sequence.FinalMemoryClosed())
            {
                stageStart = Time.unscaledTime;
                if (FinalShelves.Instance != null) AudioService.Play(SoundCue.FinalFlash);
            }
        }

        /// <summary>Apertar o botão (tecla E, X do controle ou chamada da fumaça). Só vale no caminho até ele.</summary>
        public bool PressButton()
        {
            if (!Sequence.ButtonPressed()) return false;
            stageStart = Time.unscaledTime;
            voiceSpoken = silenced = false;
            StoryState.Progress.CompleteFirstCycle();
            ArtProof.Set(false); // o filtro cai de verdade: a névoa na roupa do protagonista vira sangue e a sombra vira gente
            return true;
        }

        public bool NearButton => room != null && player != null && Vector3.Distance(Flat(player.transform.position), Flat(room.Button.position)) <= ButtonRange;

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        void Update()
        {
            if (room == null) return;
            float since = Time.unscaledTime - stageStart;
            CreditsShowing = Sequence.Stage == FinalStage.Credits;
            switch (Sequence.Stage)
            {
                case FinalStage.Corridor:
                    if (Vector3.Distance(Flat(player.transform.position), Flat(room.Wife.position)) <= room.WifeNearDistance && Sequence.WifeReached())
                    {
                        stageStart = Time.unscaledTime;
                        StoryState.Progress.Unlock(StoryProgress.WifeMemory);
                        memory.ShowPending();
                    }
                    break;

                case FinalStage.Approach:
                    var keyboard = Keyboard.current;
                    var pad = Gamepad.current;
                    bool press = (keyboard != null && keyboard.eKey.wasPressedThisFrame) || (pad != null && pad.buttonWest.wasPressedThisFrame);
                    if (press && NearButton) PressButton();
                    break;

                case FinalStage.Reveal:
                    room.SetReveal(since / RevealSeconds);
                    float fall = Mathf.Clamp01(since / RevealSeconds);
                    if (filterVolume != null) filterVolume.weight = filterBase * (1f - fall);
                    revealVolume.weight = fall;
                    // No final novo a cena tem outro relógio (FinalTimeline); no de antes, os tempos de sempre.
                    var shelves = FinalShelves.Instance;
                    if (shelves != null) shelves.Play(since);
                    float voiceAt = shelves != null ? FinalTimeline.VoiceAt : RevealSeconds * 0.6f;
                    float silenceAt = voiceAt + VoiceSeconds;
                    float endAt = shelves != null ? FinalTimeline.EndAt : silenceAt + SilenceSeconds;
                    if (!voiceSpoken && since >= voiceAt)
                    {
                        voiceSpoken = true;
                        if (voice != null) voice.SayText(VoiceText, VoiceSeconds);
                    }
                    if (!silenced && since >= silenceAt)
                    {
                        silenced = true;
                        if (voice != null) voice.Silence();
                    }
                    if (since >= endAt && Sequence.RevealFinished())
                    {
                        stageStart = Time.unscaledTime;
                        if (shelves != null) AudioService.StopAll(); // a última memória vem no silêncio
                        StoryState.Progress.Unlock(StoryProgress.FinalMemory);
                        memory.ShowPending();
                    }
                    break;

                case FinalStage.Credits:
                    if (since >= CreditsSeconds || (since > 2f && SkipPressed())) EndCredits();
                    break;
            }
        }

        /// <summary>Encerra os créditos e volta ao menu (a fumaça chama direto).</summary>
        public void EndCredits()
        {
            if (!Sequence.CreditsFinished()) return;
            director.QuitToMenu(menuScene);
        }

        void LateUpdate()
        {
            // Revelação e créditos param o jogo; as memórias cuidam do tempo delas.
            if (room == null || (memory != null && memory.IsShowing)) return;
            if (Sequence.Stage == FinalStage.Reveal || Sequence.Stage == FinalStage.Credits) Time.timeScale = 0f;
            else if (Time.timeScale == 0f && Sequence.Stage != FinalStage.Done) Time.timeScale = 1f;
        }

        static bool SkipPressed()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)) return true;
            var pad = Gamepad.current;
            return pad != null && pad.buttonSouth.wasPressedThisFrame;
        }

        void OnGUI()
        {
            if (room == null || MemoryOverlay.AnyShowing) return;
            if (big == null)
            {
                big = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                small = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
                prompt = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            }
            if (Sequence.Stage == FinalStage.Approach && NearButton)
                GUI.Label(new Rect(0, Screen.height * 0.72f, Screen.width, 40), "Apertar o botão  [E / X]", prompt);
            if (Sequence.Stage != FinalStage.Credits) return;

            Color previous = GUI.color;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previous;
            float since = Time.unscaledTime - stageStart;
            float flash = FinalShelves.Instance != null ? FinalTimeline.Flash(since) : 0f;
            if (flash > 0f)
            {
                GUI.color = new Color(1f, 0.93f, 0.82f, flash);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = previous;
            }
            float y = Screen.height * 1.05f - since * (Screen.height * 1.5f / CreditsSeconds);
            for (int i = 0; i < Credits.Length; i++)
                GUI.Label(new Rect(0, y + i * 54f, Screen.width, 50), Credits[i], i == 0 || i == 4 ? big : small);
        }
    }
}
