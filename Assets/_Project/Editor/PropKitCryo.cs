using UnityEngine;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Peças de criogenia e núcleo (4.8): cápsulas com gente dormindo (deitadas em fileira ou em pé), o núcleo e os dutos.
    /// Os tipos de peça do setor 2 que servem aqui (coluna, tanque) saem com os materiais frios deste kit.
    /// As figuras são escuras e sem rosto, como o filtro mostra as pessoas.
    /// </summary>
    internal sealed partial class PropKit
    {
        public Material podBed, figure, coreBody, coreGlow;

        public static PropKit Cryo(string dir)
        {
            Etapa3.EnsureFolder(dir);
            var steel = Mat(dir, "Casco", Lit, new Color(0.34f, 0.34f, 0.44f), 0.6f, 0.45f);
            var dark = Mat(dir, "CascoEscuro", Lit, new Color(0.15f, 0.14f, 0.2f), 0.4f, 0.4f);
            var glow = Mat(dir, "BrilhoNucleo", Unlit, new Color(1.8f, 0.75f, 1.9f), 0f, 0f);
            return new PropKit
            {
                frame = steel, panel = dark, locker = steel, lockerDoor = dark, pipe = steel, planter = dark, wood = steel,
                growLight = glow, coreGlow = glow,
                coreBody = Mat(dir, "CorpoDoNucleo", Lit, new Color(0.16f, 0.1f, 0.28f), 0.5f, 0.6f),
                podBed = Mat(dir, "LeitoFrio", Unlit, new Color(0.42f, 0.66f, 0.82f), 0f, 0f),
                figure = Mat(dir, "Adormecido", Unlit, new Color(0.035f, 0.04f, 0.075f), 0f, 0f),
                blanket = Mat(dir, "MantaTermica", Unlit, new Color(0.7f, 0.68f, 0.78f), 0f, 0f),
                mug = Mat(dir, "Caneca", Unlit, new Color(0.82f, 0.8f, 0.72f), 0f, 0f),
                bag = Mat(dir, "Mochila", Unlit, new Color(0.45f, 0.62f, 0.52f), 0f, 0f),
                shoe = Mat(dir, "Sapato", Unlit, new Color(0.78f, 0.76f, 0.72f), 0f, 0f),
                toy = Mat(dir, "Brinquedo", Unlit, new Color(0.82f, 0.74f, 0.58f), 0f, 0f),
                cloth = Mat(dir, "Roupa", Unlit, new Color(0.64f, 0.68f, 0.76f), 0f, 0f),
            };
        }

        /// <summary>Fileira de cápsulas deitadas lado a lado sobre o bloco, cada uma com uma pessoa dormindo.</summary>
        void Pods(Transform r, Vector3 c, Vector3 s)
        {
            bool rowAlongX = s.x >= s.z;
            float row = rowAlongX ? s.x : s.z, length = rowAlongX ? s.z : s.x;
            int count = Mathf.Max(1, Mathf.RoundToInt(row / 1.1f));
            float width = row / count;
            // Eixos da cápsula: "across" ao longo da fileira, "along" do pé à cabeça (a cabeça fica ao norte ou a leste).
            Vector3 across = rowAlongX ? Vector3.right : Vector3.forward, along = rowAlongX ? Vector3.forward : Vector3.right;
            Vector3 Box(float w, float h, float l) => rowAlongX ? new Vector3(w, h, l) : new Vector3(l, h, w);
            for (int i = 0; i < count; i++)
            {
                var at = c + across * ((i + 0.5f) * width - row * 0.5f);
                float l = Mathf.Min(length - 0.2f, 2.1f);
                D(PrimitiveType.Cube, "Berço", r, at + Vector3.up * (s.y + 0.04f), Box(width - 0.12f, 0.08f, l + 0.16f), frame);
                D(PrimitiveType.Cube, "Leito", r, at + Vector3.up * (s.y + 0.09f), Box(width - 0.32f, 0.03f, l - 0.06f), podBed);
                var y = Vector3.up * (s.y + 0.13f);
                D(PrimitiveType.Sphere, "Cabeça", r, at + along * (l * 0.32f) + y, new Vector3(0.28f, 0.2f, 0.28f), figure);
                D(PrimitiveType.Sphere, "Tronco", r, at + along * (l * 0.04f) + y, Box(0.46f, 0.18f, l * 0.4f), figure);
                D(PrimitiveType.Sphere, "Pernas", r, at - along * (l * 0.27f) + y, Box(0.28f, 0.13f, l * 0.42f), figure);
                D(PrimitiveType.Cube, "Aro", r, at + along * (l * 0.5f + 0.02f) + Vector3.up * (s.y + 0.16f), Box(width - 0.3f, 0.14f, 0.1f), frame);
                D(PrimitiveType.Cube, "Sinal", r, at - along * (length * 0.5f + 0.01f) + Vector3.up * (s.y * 0.6f), Box(width * 0.4f, 0.08f, 0.03f), podBed);
            }
        }

        /// <summary>Cápsula em pé: moldura, e nas duas faces que a câmera vê (sul e oeste) o leito frio com a pessoa dentro.</summary>
        void Upright(Transform r, Vector3 c, Vector3 s)
        {
            D(PrimitiveType.Cube, "Topo", r, c + Vector3.up * (s.y + 0.06f), new Vector3(s.x + 0.14f, 0.12f, s.z + 0.14f), frame);
            D(PrimitiveType.Cube, "Pé", r, c + Vector3.up * 0.08f, new Vector3(s.x + 0.14f, 0.16f, s.z + 0.14f), frame);
            foreach (var face in new[] { Vector3.back, Vector3.left })
            {
                bool south = face == Vector3.back;
                float half = (south ? s.z : s.x) * 0.5f, wide = (south ? s.x : s.z) * 0.74f;
                Vector3 Flat(float w, float h, float t) => south ? new Vector3(w, h, t) : new Vector3(t, h, w);
                var front = c + face * (half + 0.012f);
                D(PrimitiveType.Cube, "Leito", r, front + Vector3.up * (s.y * 0.52f), Flat(wide, s.y * 0.8f, 0.02f), podBed);
                var body = front + face * 0.03f;
                D(PrimitiveType.Sphere, "Cabeça", r, body + Vector3.up * (s.y * 0.76f), Flat(0.27f, 0.29f, 0.07f), figure);
                D(PrimitiveType.Sphere, "Tronco", r, body + Vector3.up * (s.y * 0.53f), Flat(0.46f, s.y * 0.34f, 0.07f), figure);
                D(PrimitiveType.Sphere, "Pernas", r, body + Vector3.up * (s.y * 0.29f), Flat(0.28f, s.y * 0.34f, 0.07f), figure);
            }
        }

        /// <summary>O núcleo (ou um pilar dele): coluna roxa escura com anéis acesos e um topo que brilha.</summary>
        void Core(Transform r, Vector3 c, Vector3 s)
        {
            D(PrimitiveType.Cylinder, "Coluna", r, c + Vector3.up * (s.y * 0.5f), new Vector3(s.x * 0.86f, s.y * 0.5f, s.z * 0.86f), coreBody);
            D(PrimitiveType.Cylinder, "Base", r, c + Vector3.up * 0.12f, new Vector3(s.x + 0.12f, 0.12f, s.z + 0.12f), frame);
            foreach (float h in new[] { 0.34f, 0.6f, 0.86f })
                D(PrimitiveType.Cylinder, "Anel", r, c + Vector3.up * (s.y * h), new Vector3(s.x * 0.94f, 0.05f, s.z * 0.94f), coreGlow);
            D(PrimitiveType.Cylinder, "Coroa", r, c + Vector3.up * (s.y + 0.04f), new Vector3(s.x, 0.08f, s.z), frame);
            D(PrimitiveType.Sphere, "Coração", r, c + Vector3.up * (s.y + 0.16f), new Vector3(s.x * 0.45f, 0.36f, s.z * 0.45f), coreGlow);
        }

        /// <summary>Duto baixo de energia: caixa com um filete aceso e cintas a intervalos.</summary>
        void Conduit(Transform r, Vector3 c, Vector3 s)
        {
            bool alongX = s.x >= s.z;
            float len = alongX ? s.x : s.z;
            D(PrimitiveType.Cube, "Filete", r, c + Vector3.up * (s.y + 0.02f), alongX ? new Vector3(len - 0.2f, 0.04f, 0.12f) : new Vector3(0.12f, 0.04f, len - 0.2f), coreGlow);
            int bands = Mathf.Max(2, Mathf.RoundToInt(len / 1.3f));
            for (int i = 0; i < bands; i++)
            {
                float t = (i + 0.5f) / bands * len - len * 0.5f;
                D(PrimitiveType.Cube, "Cinta", r, c + (alongX ? new Vector3(t, s.y * 0.5f, 0f) : new Vector3(0f, s.y * 0.5f, t)),
                    alongX ? new Vector3(0.16f, s.y + 0.04f, s.z + 0.1f) : new Vector3(s.x + 0.1f, s.y + 0.04f, 0.16f), panel);
            }
        }
    }
}
