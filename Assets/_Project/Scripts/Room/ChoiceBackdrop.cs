using LastResort.Hud;
using UnityEngine;
using UnityEngine.UI;

namespace LastResort.Room
{
    /// <summary>
    /// Fundo das telas de escolha (4.3e): a sala desfocada e escurecida, com linhas finas de varredura. Técnica barata e sem
    /// pacote extra: ao abrir, a câmera principal desenha um quadro numa textura com mipmaps, e a imagem é mostrada num mip
    /// alto (a amostragem trilinear faz o desfoque); uma camada escura e uma textura de linhas vão por cima. Fica num Canvas
    /// abaixo da HUD (ordem 49), então a HUD continua legível por cima. Sem câmera (ou se o desenho falhar), só escurece.
    /// </summary>
    public sealed class ChoiceBackdrop
    {
        public const int SortingOrder = 49;
        const float BlurMip = 3.4f, ScanPixels = 4f;
        static readonly Color Dim = new Color(0.01f, 0.025f, 0.05f, 0.6f);

        GameObject root;
        RawImage blur, scan;
        Image dim;
        RenderTexture capture;
        Texture2D scanTexture;

        public bool Visible => root != null && root.activeSelf;
        /// <summary>A imagem desfocada da sala está na tela (falso quando só escureceu).</summary>
        public bool HasBlur { get; private set; }

        public void Show(Transform parent)
        {
            Build(parent);
            Capture();
            root.SetActive(true);
            blur.gameObject.SetActive(HasBlur);
            dim.color = HasBlur ? Dim : new Color(Dim.r, Dim.g, Dim.b, 0.88f);
            UpdateScan();
        }

        public void Hide()
        {
            if (root != null) root.SetActive(false);
            Release();
        }

        public void Destroy()
        {
            Hide();
            if (root != null) Object.Destroy(root);
            if (scanTexture != null) Object.Destroy(scanTexture);
            root = null;
            scanTexture = null;
        }

        /// <summary>Acompanha o tamanho da tela (as linhas têm sempre o mesmo passo em pixels).</summary>
        public void UpdateScan()
        {
            if (scan == null) return;
            scan.uvRect = new Rect(0f, 0f, 1f, Mathf.Max(1f, Screen.height / ScanPixels));
        }

        void Build(Transform parent)
        {
            if (root != null) return;
            root = new GameObject("FundoEscolha", typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(parent, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(HudLayout.RefWidth, HudLayout.RefHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            blur = Full<RawImage>("Desfoque", Color.white);
            dim = Full<Image>("Escuro", Dim);
            scanTexture = new Texture2D(1, (int)ScanPixels, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave,
            };
            for (int y = 0; y < (int)ScanPixels; y++) scanTexture.SetPixel(0, y, y == 0 ? new Color(0.55f, 0.85f, 1f, 0.07f) : new Color(0f, 0f, 0f, 0f));
            scanTexture.Apply();
            scan = Full<RawImage>("Varredura", Color.white);
            scan.texture = scanTexture;
        }

        T Full<T>(string name, Color color) where T : Graphic
        {
            var rect = HudUi.Node(name, root.transform);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var graphic = rect.gameObject.AddComponent<T>();
            graphic.color = color;
            graphic.raycastTarget = false;
            return graphic;
        }

        void Capture()
        {
            Release();
            HasBlur = false;
            var cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
            if (cam == null || Screen.width < 16 || Screen.height < 16) return;
            var previous = cam.targetTexture;
            try
            {
                capture = new RenderTexture(Mathf.Max(256, Screen.width / 2), Mathf.Max(144, Screen.height / 2), 24, RenderTextureFormat.ARGB32)
                {
                    useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, mipMapBias = BlurMip, hideFlags = HideFlags.HideAndDontSave,
                };
                cam.targetTexture = capture;
                cam.Render();
                blur.texture = capture;
                HasBlur = true;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Escolha] Sem desfoque do fundo: " + e.Message);
                Release();
            }
            finally
            {
                cam.targetTexture = previous;
            }
        }

        void Release()
        {
            if (blur != null) blur.texture = null;
            if (capture != null)
            {
                capture.Release();
                Object.Destroy(capture);
                capture = null;
            }
            HasBlur = false;
        }
    }
}
