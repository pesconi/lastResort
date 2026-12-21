using LastResort.Hud;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace LastResort.Room
{
    /// <summary>O aviso escrito junto da arma que recusou, num painel com fundo próprio. O lugar vem de <see cref="RefusalSpot"/>.</summary>
    [DefaultExecutionOrder(20)] // depois da câmera, para o aviso não tremer
    public sealed class RefusalPanel : MonoBehaviour
    {
        const float Seconds = 2.4f, FadeIn = 0.08f, FadeOut = 0.3f;
        static readonly Color Fill = new Color(0.07f, 0.015f, 0.02f, 0.95f), Edge = new Color(1f, 0.25f, 0.18f, 1f);

        Transform self;
        FloorWeapon about;
        CanvasGroup group;
        RectTransform panel;
        Text reason, state;
        float age = float.PositiveInfinity;
        int spot = -1;

        /// <summary>A linha principal que está à mostra agora ("" = nada).</summary>
        public string Text => Showing ? reason.text : "";
        /// <summary>A área do aviso no canvas.</summary>
        public Rect Area { get; private set; }
        bool Showing => about != null && age < Seconds;

        public static RefusalPanel Build(Transform self)
        {
            var go = new GameObject("RecusaDaArma", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 4;
            var made = go.AddComponent<RefusalPanel>();
            made.self = self;
            made.group = go.GetComponent<CanvasGroup>();
            made.group.alpha = 0f;
            var back = HudUi.Panel("Fundo", go.transform, new Rect(0f, 0f, RefusalSpot.Width, RefusalSpot.Height), 12f);
            back.Style(12f, 2f, Fill, Edge);
            made.panel = back.rectTransform;
            made.reason = HudUi.Write("Motivo", made.panel, new Rect(0f, 9f, RefusalSpot.Width, 28f), 22, new Color(1f, 0.93f, 0.9f), TextAnchor.MiddleCenter);
            made.state = HudUi.Write("Estado", made.panel, new Rect(0f, 39f, RefusalSpot.Width, 26f), 20, new Color(1f, 0.36f, 0.28f), TextAnchor.MiddleCenter, 3f);
            return made;
        }

        public void Show(FloorWeapon weapon)
        {
            about = weapon;
            age = 0f;
            spot = -1;
            reason.text = weapon.Data.refusalText;
            state.text = weapon.Data.lockedText;
        }

        void LateUpdate()
        {
            age += Time.deltaTime;
            var eye = Camera.main;
            if (!Showing || eye == null)
            {
                group.alpha = 0f;
                return;
            }
            group.alpha = Mathf.Clamp01(Mathf.Min((age + 0.02f) / FadeIn, (Seconds - age) / FadeOut));
            GetComponent<CanvasScaler>().scaleFactor = HudLayout.Scale(Screen.width, Screen.height);
            Vector2 canvas = HudLayout.CanvasSize(Screen.width, Screen.height);
            Vector2 weapon = OnCanvas(eye, canvas, about.transform.position), body = OnCanvas(eye, canvas, self.position + Vector3.up * 0.9f);
            spot = RefusalSpot.Choose(canvas, weapon, body, p => OnFloor(eye, canvas, p, about.transform.position.y), spot);
            Area = RefusalSpot.Candidate(canvas, weapon, spot);
            HudUi.Place(panel, Area);
        }

        public static Vector2 OnCanvas(Camera eye, Vector2 canvas, Vector3 at)
        {
            Vector3 v = eye.WorldToViewportPoint(at);
            return new Vector2(v.x * canvas.x, (1f - v.y) * canvas.y);
        }

        static bool OnFloor(Camera eye, Vector2 canvas, Vector2 at, float floor)
        {
            var ray = eye.ViewportPointToRay(new Vector3(at.x / canvas.x, 1f - at.y / canvas.y));
            if (!new Plane(Vector3.up, new Vector3(0f, floor, 0f)).Raycast(ray, out float far)) return false;
            return NavMesh.SamplePosition(ray.GetPoint(far), out var hit, 0.4f, NavMesh.AllAreas);
        }
    }
}
