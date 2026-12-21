using System.Collections.Generic;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Player;
using LastResort.Style;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace LastResort.Room
{
    /// <summary>
    /// Prova de arte (Arte A1), só com <c>-lr-teste arte</c>: veste o Civil e o jogador com os modelos novos, põe Civis de vitrine na
    /// cápsula (a sala limpa) e liga duas teclas, F1 (filtro) e F2 (câmera). Só o desenho muda; no jogo normal nada disto existe.
    /// </summary>
    public sealed class ArtProof : MonoBehaviour
    {
        public const string KitPath = "ProvaArte";

        /// <summary>O filtro escolhido vale de uma sala para a outra.</summary>
        public static bool FilterOn { get; private set; } = true;
        public static bool CloseCamera { get; private set; }

        public static bool Enabled => TestStart.Active && TestStart.Mode == TestStartMode.Art;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            FilterOn = true;
            CloseCamera = false;
        }

        ArtProofKit kit;
        PlayerController player;
        Camera view;
        MemoryOverlay memory;
        float gameCameraSize;
        readonly List<(CharacterAnimator body, CharacterAct act)> showcase = new List<(CharacterAnimator, CharacterAct)>();
        GUIStyle label;

        /// <summary>Chamado pelo <see cref="RoomLoader"/> antes de os inimigos nascerem: o molde já sai vestido.</summary>
        public static ArtProof Install(PlayerController player, EnemyBrain civilianTemplate, bool cleanRoom)
        {
            var kit = Resources.Load<ArtProofKit>(KitPath);
            if (kit == null)
            {
                Debug.LogError("[ArtProof] Falta Resources/" + KitPath);
                return null;
            }
            var proof = new GameObject("Prova de arte").AddComponent<ArtProof>();
            proof.kit = kit;
            proof.player = player;
            if (civilianTemplate != null) Dress(civilianTemplate.transform, kit.civilian, "Visual");
            if (kit.player != null) Dress(player.transform, kit.player, "Corpo", "Frente");
            if (cleanRoom) proof.PlaceShowcase();
            return proof;
        }

        /// <summary>Esconde as formas cinza e põe o modelo no lugar. Colisor, agente, aviso do chão e luz ficam como estão.</summary>
        static void Dress(Transform body, GameObject model, params string[] hidden)
        {
            foreach (string part in hidden)
            {
                var old = body.Find(part);
                if (old == null) continue;
                foreach (var r in old.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            }
            Instantiate(model, body, false).name = model.name;
        }

        void Start()
        {
            view = Camera.main;
            if (view != null) gameCameraSize = view.orthographicSize;
            if (view != null && CloseCamera) view.orthographicSize = kit.closeCameraSize;
            memory = FindAnyObjectByType<MemoryOverlay>();
        }

        static readonly (float right, float ahead, float turn, CharacterAct act)[] Stands =
        {
            (-6.4f, -4.2f, 165f, CharacterAct.Hesitate), (-1.6f, 4.4f, 180f, CharacterAct.Idle),
            (-2.4f, -5.4f, 200f, CharacterAct.Strike), (4.6f, 3.2f, 235f, CharacterAct.Move),
        };

        void PlaceShowcase()
        {
            // Relativo à câmera, para ficarem em arco diante do jogador, de frente para quem olha.
            Vector3 ahead = new Vector3(0.7071f, 0f, 0.7071f), right = new Vector3(0.7071f, 0f, -0.7071f);
            foreach (var s in Stands)
            {
                Vector3 at = player.transform.position + right * s.right + ahead * s.ahead;
                if (!NavMesh.SamplePosition(at, out var hit, 3f, NavMesh.AllAreas)) continue;
                var go = Instantiate(kit.civilian, hit.position, Quaternion.Euler(0f, 45f + s.turn, 0f), transform);
                go.name = "Vitrine";
                showcase.Add((go.GetComponent<CharacterAnimator>(), s.act));
            }
        }

        void Update()
        {
            if (memory != null && memory.IsShowing) memory.Skip(); // a prova é de arte: sem memórias no caminho
            var keys = Keyboard.current;
            if (keys != null && keys.f1Key.wasPressedThisFrame) FilterOn = !FilterOn;
            if (keys != null && keys.f2Key.wasPressedThisFrame) CloseCamera = !CloseCamera;

            foreach (var (body, act) in showcase)
                body.Pose(act, act == CharacterAct.Strike ? Mathf.Repeat(Time.time / 2.6f, 1f) : 0f);

            foreach (var look in PersonLook.All)
                if (look.HasShadow) look.SetFilter(FilterOn ? 1f : 0f, look.IsNew);

            if (view == null) return;
            float size = CloseCamera ? kit.closeCameraSize : gameCameraSize;
            float step = Mathf.Abs(gameCameraSize - kit.closeCameraSize) / kit.cameraSeconds * Time.unscaledDeltaTime;
            view.orthographicSize = Mathf.MoveTowards(view.orthographicSize, size, step);
        }

        /// <summary>O mesmo que as teclas (fumaça e capturas).</summary>
        public static void Set(bool filterOn, bool closeCamera)
        {
            FilterOn = filterOn;
            CloseCamera = closeCamera;
        }

        void OnGUI()
        {
            if (label == null) label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerCenter, richText = false };
            label.fontSize = Mathf.RoundToInt(Screen.height * 0.018f);
            string text = "PROVA DE ARTE   F1: " + (FilterOn ? "tirar o filtro" : "ligar o filtro")
                + "   F2: câmera " + (CloseCamera ? "do jogo" : "mais perto");
            var area = new Rect(0f, 0f, Screen.width, Screen.height * 0.985f);
            label.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
            GUI.Label(new Rect(area.x + 1.5f, area.y + 1.5f, area.width, area.height), text, label);
            label.normal.textColor = new Color(0.85f, 0.9f, 0.95f, 0.9f);
            GUI.Label(area, text, label);
        }
    }
}
