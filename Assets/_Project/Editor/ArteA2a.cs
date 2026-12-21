using LastResort.Core;
using LastResort.Feedback;
using LastResort.Player;
using UnityEngine;

namespace LastResort.EditorTools
{
    /// <summary>Arte A2a: a câmera mais próxima do jogo (escolha do dono em 2026-12-21), montada na cena por <see cref="Etapa3.CreateScene"/>.</summary>
    public static partial class ArteA2a
    {
        /// <summary>Metade da altura do quadro (m). Era 8 até a A1.</summary>
        public const float CameraSize = 6.5f, OldCameraSize = 8f;

        /// <summary>A sala de 18 m vista a 30 graus; sobras: a parede, um corpo em pé e a legenda da Voz.</summary>
        public static CameraFraming.Room RoomFrame => CameraFraming.Room.Square(18f, 30f, 1f, 2.4f, 1.2f);

        internal static void WireCamera(PlayerController player)
        {
            var shake = Object.FindAnyObjectByType<CameraShake>();
            shake.GetComponent<Camera>().orthographicSize = CameraSize;
            var camera = shake.gameObject.AddComponent<RoomCamera>();
            Etapa3.Set(camera, ("player", player.transform));
            var so = new UnityEditor.SerializedObject(camera);
            so.FindProperty("size").floatValue = CameraSize;
            var frame = RoomFrame;
            so.FindProperty("room.floorX").floatValue = frame.floorX;
            so.FindProperty("room.floorY").floatValue = frame.floorY;
            so.FindProperty("room.marginSide").floatValue = frame.marginSide;
            so.FindProperty("room.marginTop").floatValue = frame.marginTop;
            so.FindProperty("room.marginBottom").floatValue = frame.marginBottom;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
