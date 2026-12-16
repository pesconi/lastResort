using LastResort.Core;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// Objetivo claro na cápsula (fatia 3.7a): a porta pulsa em luz, uma seta no chão aponta para ela (os
    /// chevrons acendem em sequência rumo à porta) e a Voz manda ir até lá. Tudo some quando o jogador chega perto
    /// da porta. Só vale na cápsula de uma tentativa. A fala só aparece nas primeiras tentativas.
    /// </summary>
    public sealed class ObjectiveBeacon : MonoBehaviour
    {
        [SerializeField] private RoomExit exit;
        [SerializeField] private Transform player;
        [SerializeField] private VoiceBanner voice;
        [Tooltip("Raiz da seta (dentro do layout da cápsula); os filhos são os chevrons, da cápsula até a porta.")]
        [SerializeField] private Transform arrow;
        [SerializeField] private Light doorLight;
        [Tooltip("A porta conta como alcançada a esta distância.")]
        [SerializeField, Min(0.5f)] private float arriveDistance = 3.5f;
        [SerializeField, Min(0f)] private float baseIntensity = 4f;
        [SerializeField, Min(0f)] private float pulseIntensity = 10f;
        [SerializeField, Min(0.1f)] private float pulsePerSecond = 1.4f;
        [Tooltip("A fala só sai enquanto a história tiver menos tentativas que isto.")]
        [SerializeField, Min(0)] private int hintMaxAttempts = 3;

        bool active, hinted;

        /// <summary>A seta e a luz pulsante estão ligadas.</summary>
        public bool IsShowing => active;
        /// <summary>A fala "vá até a porta" já foi mostrada nesta cena.</summary>
        public bool Hinted => hinted;
        /// <summary>O jogador já chegou à porta e o objetivo foi escondido.</summary>
        public bool Arrived { get; private set; }

        void Start()
        {
            active = RunState.HasRun && RunState.Index == 0;
            if (arrow != null) arrow.gameObject.SetActive(active);
            if (!active) enabled = false;
            else if (doorLight != null) doorLight.intensity = pulseIntensity;
            hinted = StoryState.Progress.Data.attempts >= hintMaxAttempts; // sem fala: já "dita"
        }


        void Update()
        {
            if (!active) return;
            Vector3 toDoor = exit.transform.position - player.position;
            toDoor.y = 0f;
            if (toDoor.magnitude <= arriveDistance)
            {
                Hide();
                return;
            }

            float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * pulsePerSecond * Mathf.PI * 2f);
            if (doorLight != null) doorLight.intensity = Mathf.Lerp(baseIntensity, pulseIntensity, wave);
            if (arrow != null)
            {
                // Uma luz corre pelos chevrons em direção à porta.
                int count = arrow.childCount;
                int lit = Mathf.FloorToInt(Time.time * 3f) % (count + 1);
                for (int i = 0; i < count; i++) arrow.GetChild(i).gameObject.SetActive(i <= lit);
            }

            // A fala espera a Voz da história terminar (início, morte) e só entra uma vez.
            if (!hinted && voice != null && voice.Current == null)
            {
                hinted = voice.ShowHint(VoiceEvent.Objective);
            }
        }

        void Hide()
        {
            Arrived = true;
            active = false;
            enabled = false;
            if (arrow != null) arrow.gameObject.SetActive(false);
            if (doorLight != null) doorLight.intensity = baseIntensity;
            if (voice != null) voice.DismissHint(VoiceEvent.Objective);
        }
    }
}
