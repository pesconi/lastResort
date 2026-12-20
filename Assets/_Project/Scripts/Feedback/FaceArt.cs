using UnityEngine;

namespace LastResort.Feedback
{
    /// <summary>Rosto provisório do lampejo (4.7), desenhado por código: sem nome, sem lágrimas, sem expressão que conte alguma coisa.</summary>
    public static class FaceArt
    {
        static Sprite cached;

        public static Sprite Neutral()
        {
            if (cached != null) return cached;
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, name = "RostoLampejo" };
            var skin = new Color(0.9f, 0.74f, 0.62f);
            var ink = new Color(0.14f, 0.09f, 0.08f);
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x - c) / (size * 0.4f), dy = (y - c) / (size * 0.48f);
                float inside = dx * dx + dy * dy;
                var pixel = inside < 1f ? skin : Color.clear;
                if (inside < 1f)
                {
                    bool eyeBand = y > size * 0.52f && y < size * 0.62f;
                    if (eyeBand && (Mathf.Abs(x - size * 0.34f) < 5 || Mathf.Abs(x - size * 0.66f) < 5)) pixel = ink; // olhos
                    if (y > size * 0.34f && y < size * 0.48f && Mathf.Abs(x - c) < 3f) pixel = Color.Lerp(skin, ink, 0.25f); // nariz
                    if (Mathf.Abs(y - size * 0.27f) < 2f && Mathf.Abs(x - c) < size * 0.13f) pixel = ink; // boca reta
                }
                texture.SetPixel(x, y, pixel);
            }
            texture.Apply();
            cached = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 96f);
            return cached;
        }
    }
}
