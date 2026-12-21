using System.Linq;
using LastResort.Core;
using LastResort.Data;
using LastResort.Feedback;
using LastResort.Hud;
using LastResort.Player;
using LastResort.Style;
using UnityEngine;
using UnityEngine.UI;

namespace LastResort.Room
{
    /// <summary>
    /// No jogador: pega as armas simples por que ele passa e, nas travadas, estende a mão e é recusado. Nada disto tira o controle, muda a
    /// velocidade ou interrompe golpe: os gestos são só desenho, e o combate os corta. A regra está em <see cref="FloorWeaponRules"/>.
    /// A arma na mão vai com ele para a sala seguinte, com os golpes que restam, e se perde com a tentativa.
    /// </summary>
    public sealed class WeaponPickup : MonoBehaviour
    {
        const string RefuseClip = "recusa";
        const float PickSeconds = 0.6f, RefuseSeconds = 0.7f, TouchAt = 0.3f, TextSeconds = 1.8f, TextFade = 0.3f;

        static WeaponData carried;
        static int carriedHits, carriedRun;
        static float lastRefusal;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            carried = null;
            lastRefusal = float.NegativeInfinity;
        }

        PlayerController player;
        CharacterAnimator model;
        Renderer[] pieces;
        FloorWeapon reaching, refusedBy;
        float reachLeft, textLeft;
        RectTransform canvas;
        Text text;

        /// <summary>O que está escrito agora junto da arma ("" = nada).</summary>
        public string RefusalText => textLeft > 0f && text != null ? text.text : "";

        public static WeaponPickup Install(PlayerController player)
        {
            var made = player.gameObject.AddComponent<WeaponPickup>();
            made.player = player;
            made.model = player.GetComponentInChildren<CharacterAnimator>();
            made.pieces = made.model != null ? made.model.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            FloorWeapon.RingMaterial = player.SwingVisual != null ? player.SwingVisual.GetComponent<Renderer>().sharedMaterial : null;
            if (carried != null && carriedRun == RunState.Runs) player.SetWeapon(carried, carriedHits);
            else carried = null;
            player.WeaponBroke += made.OnBroke;
            return made;
        }

        void OnDestroy()
        {
            if (player != null) player.WeaponBroke -= OnBroke;
            if (canvas != null) Destroy(canvas.gameObject);
        }

        void Update()
        {
            if (player.IsDead) carried = null;
            else
            {
                Remember();
                Reach();
                Look();
            }
            ShowHeld();
        }

        void Remember()
        {
            carried = player.HeldPiece != null && player.Wear.Breakable ? player.Weapon : null;
            carriedHits = player.Wear.Left;
            carriedRun = RunState.Runs;
        }

        /// <summary>A mão a caminho da arma: se o combate cortou o gesto antes de tocar, não houve recusa e ela pode tentar de novo.</summary>
        void Reach()
        {
            if (reaching == null) return;
            if (!player.IsFree || model == null || !model.ArmBusy)
            {
                reaching = null;
                return;
            }
            reachLeft -= Time.deltaTime;
            if (reachLeft > 0f) return;
            reaching.Refuse();
            lastRefusal = Time.time;
            refusedBy = reaching;
            textLeft = TextSeconds;
            AudioService.Play(SoundCue.WeaponRefused);
            reaching = null;
        }

        void Look()
        {
            bool free = player.IsFree && reaching == null && (model == null || !model.Gesturing);
            if (!free) return;
            FloorWeapon best = null;
            var act = FloorWeaponAct.None;
            float nearest = float.MaxValue;
            foreach (var item in FloorWeapon.All)
            {
                Vector3 to = item.transform.position - transform.position;
                to.y = 0f;
                float distance = to.magnitude;
                if (distance >= nearest) continue;
                var d = item.Data;
                var what = FloorWeaponRules.Decide(true, player.HeldPiece != null, d.Locked, item.Refused, distance, Vector3.Dot(transform.forward, to) > 0f,
                    d.takeRadius, d.refuseRadius, Time.time - lastRefusal, d.refuseInterval);
                if (what == FloorWeaponAct.None) continue;
                (best, act, nearest) = (item, what, distance);
            }
            if (act == FloorWeaponAct.Take) Take(best);
            else if (act == FloorWeaponAct.Refuse) StartReaching(best);
        }

        void Take(FloorWeapon item)
        {
            // A arma já vale no toque; o gesto é só desenho, então atacar no meio dele não perde nada.
            player.SetWeapon(item.Data.weapon);
            if (model != null) model.PlayGesture(item.Data.weapon.pickClip, PickSeconds);
            AudioService.Play(SoundCue.WeaponPicked);
            item.Take();
        }

        void StartReaching(FloorWeapon item)
        {
            reaching = item;
            reachLeft = RefuseSeconds * TouchAt;
            if (model != null) model.PlayArm(RefuseClip, RefuseSeconds);
        }

        void ShowHeld()
        {
            string held = player.HeldPiece;
            foreach (var piece in pieces)
                if (piece != null && IsWeapon(piece.name)) piece.enabled = piece.name == held;
        }

        readonly System.Collections.Generic.HashSet<string> known = new System.Collections.Generic.HashSet<string>();

        /// <summary>Só mexe em peças que alguma arma já usou: o resto do modelo não é daqui.</summary>
        bool IsWeapon(string piece)
        {
            if (player.HeldPiece != null) known.Add(player.HeldPiece);
            return known.Contains(piece);
        }

        void OnBroke(WeaponData weapon)
        {
            var piece = pieces.FirstOrDefault(p => p != null && p.name == weapon.heldPiece);
            // No ponto da pancada: neste quadro o modelo ainda não chegou ao gesto do impacto.
            Vector3 at = transform.position + Vector3.up * 1.1f + transform.forward * 1.1f;
            WeaponShards.Spawn(piece != null ? piece.sharedMaterial : null, at, transform.forward);
            AudioService.Play(SoundCue.WeaponBroke);
        }

        // ---------------------------------------------------------------- texto junto da arma

        void LateUpdate()
        {
            if (textLeft <= 0f) return;
            textLeft -= Time.deltaTime;
            if (canvas == null) BuildText();
            bool show = textLeft > 0f && refusedBy != null && Camera.main != null;
            canvas.gameObject.SetActive(show);
            if (!show) return;
            text.text = refusedBy.Data.refusalText;
            float fade = Mathf.Clamp01(Mathf.Min(textLeft, TextSeconds - textLeft + 0.1f) / TextFade);
            text.color = new Color(1f, 0.36f, 0.28f, fade);

            // Abaixo da arma e para o lado oposto ao jogador, para nunca cair em cima dele.
            Vector2 size = HudLayout.CanvasSize(Screen.width, Screen.height);
            Vector3 weapon = Camera.main.WorldToViewportPoint(refusedBy.transform.position), self = Camera.main.WorldToViewportPoint(transform.position);
            bool toTheRight = weapon.x >= self.x;
            text.alignment = toTheRight ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            float x = toTheRight ? Mathf.Max(weapon.x * size.x - 40f, self.x * size.x + BodyRoom) : Mathf.Min(weapon.x * size.x + 40f, self.x * size.x - BodyRoom) - Width;
            HudUi.Place(text.rectTransform, new Rect(Mathf.Clamp(x, 12f, size.x - Width - 12f), (1f - weapon.y) * size.y + 30f, Width, Height));
        }

        const float Width = 460f, Height = 32f, BodyRoom = 60f;

        void BuildText()
        {
            var go = new GameObject("RecusaDaArma", typeof(Canvas), typeof(CanvasScaler));
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 4;
            go.GetComponent<CanvasScaler>().scaleFactor = HudLayout.Scale(Screen.width, Screen.height);
            canvas = (RectTransform)go.transform;
            text = HudUi.Write("Texto", canvas, new Rect(0, 0, Width, Height), 22, Color.white);
            text.alignment = TextAnchor.MiddleCenter;
            var shade = text.gameObject.AddComponent<Shadow>();
            shade.effectColor = new Color(0f, 0f, 0f, 0.9f);
            shade.effectDistance = new Vector2(1.5f, -1.5f);
        }
    }
}
