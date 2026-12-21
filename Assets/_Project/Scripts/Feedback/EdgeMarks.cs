using System.Collections.Generic;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Enemies;
using LastResort.Hud;
using UnityEngine;
using UnityEngine.UI;

namespace LastResort.Feedback
{
    /// <summary>
    /// Setas na borda da tela para o que ameaça de fora do quadro (Arte A2a): inimigo no aviso de um golpe e projétil a caminho.
    /// A câmera mais próxima não mostra a sala inteira; isto devolve o aviso que se perdia. Só lê o combate.
    /// </summary>
    public sealed class EdgeMarks : MonoBehaviour
    {
        const int SortingOrder = 51; // acima da HUD, abaixo das telas de escolha
        const float InsetMeters = 0.28f, SizeMeters = 0.42f;
        static readonly Color Warning = new Color(1f, 0.42f, 0.1f);

        struct Mark
        {
            public Vector2 at;
            public float until;
        }

        readonly List<Mark> marks = new List<Mark>();
        readonly Rect[] panels = new Rect[4];
        EdgeArrow[] arrows;
        Camera view;
        ProjectilePool projectiles;

        /// <summary>Quantas setas estão acesas agora.</summary>
        public int Shown { get; private set; }

        public static EdgeMarks Attach(Camera view)
        {
            var go = new GameObject("MarcasDeBorda", typeof(Canvas));
            var marks = go.AddComponent<EdgeMarks>();
            marks.view = view;
            return marks;
        }

        void Awake()
        {
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            arrows = new EdgeArrow[EdgeMarkModel.MaxMarks];
            for (int i = 0; i < arrows.Length; i++)
            {
                var node = HudUi.Node("seta" + i, transform);
                node.anchorMin = node.anchorMax = Vector2.zero;
                node.pivot = new Vector2(0.5f, 0.5f);
                arrows[i] = node.gameObject.AddComponent<EdgeArrow>();
                arrows[i].raycastTarget = false;
                arrows[i].enabled = false;
            }
        }

        void Start() => projectiles = FindAnyObjectByType<ProjectilePool>();

        void LateUpdate()
        {
            if (view == null) return;
            var half = new Vector2(view.orthographicSize * view.aspect, view.orthographicSize);
            float now = Time.time;
            for (int i = marks.Count - 1; i >= 0; i--)
                if (now >= marks[i].until) marks.RemoveAt(i);

            var enemies = EnemyBrain.Active;
            for (int i = 0; i < enemies.Count; i++) // sem foreach: pela interface ele cria lixo a cada quadro
            {
                var enemy = enemies[i];
                if (!enemy.IsWindingUp) continue;
                Vector2 at = ToPlane(enemy.transform.position + Vector3.up);
                if (EdgeMarkModel.IsOutside(at, half)) Light(at, half, now);
            }
            if (projectiles != null)
                foreach (var shot in projectiles.LiveItems)
                    if (shot.Owner == Team.Enemy && EdgeMarkModel.Enters(ToPlane(shot.transform.position), ToPlaneDirection(shot.Velocity), half, out var entry))
                        Light(entry, half, now);
            Draw(half, now);
        }

        void Light(Vector2 at, Vector2 half, float now)
        {
            var mark = new Mark { at = EdgeMarkModel.Clamp(at, half, InsetMeters), until = now + EdgeMarkModel.HoldSeconds };
            for (int i = 0; i < marks.Count; i++)
                if ((marks[i].at - mark.at).sqrMagnitude < EdgeMarkModel.MergeDistance * EdgeMarkModel.MergeDistance)
                {
                    marks[i] = mark;
                    return;
                }
            if (marks.Count < arrows.Length) marks.Add(mark);
        }

        void Draw(Vector2 half, float now)
        {
            float pixels = Screen.height / (2f * half.y), pulse = 0.8f + 0.2f * Mathf.Sin(Time.unscaledTime * 22f);
            Shown = marks.Count;
            if (Shown > 0) FindPanels();
            for (int i = 0; i < arrows.Length; i++)
            {
                bool on = i < marks.Count;
                if (arrows[i].enabled != on) arrows[i].enabled = on;
                if (!on) continue;
                var rect = arrows[i].rectTransform;
                float angle = EdgeMarkModel.Outward(marks[i].at, half), size = SizeMeters * pixels;
                Vector2 at = (marks[i].at + half) * pixels;
                foreach (var panel in panels) at = EdgeMarkModel.ClearOf(at, size * 1.3f, angle, panel);
                rect.anchoredPosition = at;
                rect.sizeDelta = Vector2.one * size;
                rect.localRotation = Quaternion.Euler(0f, 0f, angle);
                float fade = Mathf.Clamp01((marks[i].until - now) / 0.15f);
                arrows[i].color = new Color(Warning.r, Warning.g, Warning.b, pulse * fade);
            }
        }

        /// <summary>Onde estão os painéis da HUD, em pontos da tela com y para cima: a seta não pode cobrir nome, vida nem arma.</summary>
        void FindPanels()
        {
            Vector2 canvas = HudLayout.CanvasSize(Screen.width, Screen.height);
            panels[0] = ToScreen(HudLayout.Health(canvas));
            panels[1] = ToScreen(HudLayout.Weapon(canvas));
            panels[2] = ToScreen(HudLayout.Sector(canvas));
            panels[3] = BossBrain.Current != null ? ToScreen(HudLayout.Boss(canvas)) : new Rect(-9999f, -9999f, 0f, 0f);
        }

        static Rect ToScreen(Rect area)
        {
            float scale = HudLayout.Scale(Screen.width, Screen.height);
            return new Rect(area.x * scale, Screen.height - area.yMax * scale, area.width * scale, area.height * scale);
        }

        Vector2 ToPlane(Vector3 world) => ToPlaneDirection(world - view.transform.position);
        Vector2 ToPlaneDirection(Vector3 v) => new Vector2(Vector3.Dot(v, view.transform.right), Vector3.Dot(v, view.transform.up));
    }
}
