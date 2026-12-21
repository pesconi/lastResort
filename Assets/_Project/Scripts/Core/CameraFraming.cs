using UnityEngine;

namespace LastResort.Core
{
    /// <summary>
    /// Enquadramento da sala pela câmera isométrica (Arte A2a). Todas as contas são no plano da tela, em metros, com a origem no centro
    /// da sala: x para a direita e y para cima. A câmera desliza só o que falta para o canto onde o jogador está caber no quadro; onde a
    /// sala já cabe inteira (telas muito largas), ela não se mexe.
    /// </summary>
    public static class CameraFraming
    {
        /// <summary>O que tem de caber no quadro, quando o jogador está no limite daquele lado.</summary>
        [System.Serializable]
        public struct Room
        {
            [Tooltip("Do centro até o canto do chão, para os lados (m na tela).")]
            public float floorX;
            [Tooltip("Do centro até o canto do chão, para cima e para baixo (m na tela).")]
            public float floorY;
            [Tooltip("Sobra além do canto, para os lados: a parede.")]
            public float marginSide;
            [Tooltip("Sobra acima do canto de cima: um corpo em pé.")]
            public float marginTop;
            [Tooltip("Sobra abaixo do canto de baixo: a legenda da Voz.")]
            public float marginBottom;

            /// <summary>Sala quadrada de lado <paramref name="size"/>, vista a 45 graus com a inclinação dada.</summary>
            public static Room Square(float size, float pitchDegrees, float side, float top, float bottom)
            {
                float half = size * 0.70710678f;
                return new Room { floorX = half, floorY = half * Mathf.Sin(pitchDegrees * Mathf.Deg2Rad), marginSide = side, marginTop = top, marginBottom = bottom };
            }
        }

        /// <summary>Quanto a câmera sai do centro da sala com o jogador em <paramref name="player"/> (plano da tela).</summary>
        public static Vector2 Offset(Vector2 player, float orthographicSize, float aspect, in Room room) => new Vector2(
            Slide(player.x, room.floorX, room.floorX + room.marginSide - orthographicSize * aspect),
            Slide(player.y, room.floorY, room.floorY + (player.y >= 0f ? room.marginTop : room.marginBottom) - orthographicSize));

        static float Slide(float at, float edge, float missing) =>
            missing <= 0f || edge <= 0f ? 0f : Mathf.Clamp(at / edge, -1f, 1f) * missing;

        /// <summary>Quantos metros de tela o ponto está fora do quadro (0 = dentro).</summary>
        public static float Outside(Vector2 point, Vector2 offset, float orthographicSize, float aspect) => Mathf.Max(0f,
            Mathf.Abs(point.x - offset.x) - orthographicSize * aspect, Mathf.Abs(point.y - offset.y) - orthographicSize);
    }
}
