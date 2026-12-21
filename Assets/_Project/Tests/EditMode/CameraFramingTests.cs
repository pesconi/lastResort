using LastResort.Core;
using NUnit.Framework;
using UnityEngine;

namespace LastResort.Tests
{
    /// <summary>Câmera próxima (Arte A2a): quem está num canto da sala continua inteiro no quadro, em qualquer formato de tela.</summary>
    public class CameraFramingTests
    {
        const float Size = 6.5f;
        static readonly CameraFraming.Room Room = CameraFraming.Room.Square(18f, 30f, 1f, 2.4f, 1.2f);

        [TestCase(16f / 9f)]
        [TestCase(16f / 10f)]
        [TestCase(4f / 3f)]
        [TestCase(21f / 9f)]
        public void PlayerInAnyCornerIsInsideTheFrame(float aspect)
        {
            foreach (var corner in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down })
            {
                var at = new Vector2(corner.x * Room.floorX, corner.y * Room.floorY);
                var offset = CameraFraming.Offset(at, Size, aspect, Room);
                Assert.AreEqual(0f, CameraFraming.Outside(at, offset, Size, aspect), 1e-4f);
                Assert.AreEqual(0f, CameraFraming.Outside(at + Vector2.up * 1.7f, offset, Size, aspect), 1e-4f, "a cabeça");
            }
        }

        [Test]
        public void CenteredPlayerKeepsTheCameraCentered() =>
            Assert.AreEqual(Vector2.zero, CameraFraming.Offset(Vector2.zero, Size, 16f / 9f, Room));

        [Test]
        public void WideScreenThatShowsTheWholeRoomDoesNotSlideSideways() =>
            Assert.AreEqual(0f, CameraFraming.Offset(new Vector2(Room.floorX, 0f), Size, 32f / 9f, Room).x);

        [Test]
        public void SlideIsGentleAndNeverJumps()
        {
            var last = CameraFraming.Offset(new Vector2(-Room.floorX, -Room.floorY), Size, 16f / 9f, Room);
            for (float t = -0.99f; t <= 1f; t += 0.01f)
            {
                var step = new Vector2(Room.floorX, Room.floorY) * 0.01f;
                var now = CameraFraming.Offset(new Vector2(Room.floorX, Room.floorY) * t, Size, 16f / 9f, Room);
                Assert.LessOrEqual(Mathf.Abs(now.x - last.x), step.x * 0.5f);
                Assert.LessOrEqual(Mathf.Abs(now.y - last.y), step.y * 0.5f);
                last = now;
            }
        }

        [Test]
        public void OutsideTheRoomTheSlideStops() => Assert.AreEqual(
            CameraFraming.Offset(new Vector2(Room.floorX, 0f), Size, 16f / 9f, Room),
            CameraFraming.Offset(new Vector2(Room.floorX * 3f, 0f), Size, 16f / 9f, Room));
    }
}
