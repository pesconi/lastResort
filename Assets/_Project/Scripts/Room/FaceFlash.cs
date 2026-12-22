using LastResort.Style;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// Lampejo de rosto numa sombra (4.7): por um instante a cabeça escura dá lugar a um rosto humano, de frente para a câmera, e
    /// volta ao normal. Termina sozinho, ao ser cancelado, ao desligar o objeto e ao ser destruído; em todos esses casos a cabeça
    /// original é religada. Não sabe nada de inimigos: só de uma cabeça (<see cref="Renderer"/>).
    /// </summary>
    public sealed class FaceFlash : MonoBehaviour
    {
        const string FaceName = "RostoLampejo";
        static readonly Color Warm = new Color(1f, 0.93f, 0.82f);

        Renderer head;
        SpriteRenderer face;
        bool headWasOn;
        PersonLook look;
        float left;

        public bool Active => head != null && left > 0f;

        /// <summary>Começa o lampejo na cabeça dada; falso se já há um em curso.</summary>
        public bool Begin(Renderer headRenderer, Sprite sprite, float duration)
        {
            if (Active || headRenderer == null || sprite == null || duration <= 0f) return false;
            head = headRenderer;
            left = duration;
            // Modelo novo (prova de arte): em vez da figura chapada, a sombra larga só a cabeça e aparece o rosto que ele já tem.
            look = GetComponentInChildren<PersonLook>();
            if (look != null)
            {
                look.ShowFace(true);
                return true;
            }
            headWasOn = head.enabled;
            var go = new GameObject(FaceName);
            go.transform.SetParent(head.transform.parent != null ? head.transform.parent : transform, false);
            go.transform.position = head.bounds.center + Vector3.up * 0.02f;
            // O rosto é um pouco maior que a cabeça escura que ele cobre.
            float size = Mathf.Max(head.bounds.size.x, head.bounds.size.y) * 1.25f;
            go.transform.localScale = Vector3.one * size;
            face = go.AddComponent<SpriteRenderer>();
            face.sprite = sprite;
            face.color = Warm;
            face.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            head.enabled = false; // a cabeça escura dá lugar ao rosto
            Billboard();
            return true;
        }

        /// <summary>Acaba o lampejo agora e devolve a cabeça escura.</summary>
        public void Cancel()
        {
            left = 0f;
            if (face != null)
            {
                if (Application.isPlaying) Destroy(face.gameObject); else DestroyImmediate(face.gameObject);
            }
            face = null;
            if (look != null) look.ShowFace(false);
            else if (head != null) head.enabled = headWasOn;
            look = null;
            head = null;
        }

        /// <summary>Avança o tempo (o Update chama; os testes chamam direto).</summary>
        public void Tick(float dt)
        {
            if (!Active) return;
            left -= dt;
            if (left <= 0f) Cancel();
        }

        void Update() => Tick(Time.deltaTime);

        void LateUpdate() => Billboard();

        void Billboard()
        {
            if (face == null) return;
            var cam = Camera.main;
            if (cam != null) face.transform.rotation = cam.transform.rotation;
        }

        void OnDisable() => Cancel();

        void OnDestroy() => Cancel();
    }
}
