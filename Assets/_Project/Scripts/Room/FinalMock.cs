using System.Collections.Generic;
using LastResort.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace LastResort.Room
{
    /// <summary>
    /// Maquete cinza do final novo (D-ARTE-12, primeira entrega), só no atalho <c>-lr-teste maquete</c>: 78 caixas inclinadas em três
    /// andares dos dois lados do corredor e um marcador no lugar da esposa de joelhos. F2 troca a inclinação. Nada aqui tem colisor nem luz,
    /// e o corredor de verdade continua embaixo: só o desenho do que fica no lugar do vão é escondido.
    /// </summary>
    public sealed class FinalMock : MonoBehaviour
    {
        public const int PerRow = 13, Tiers = 3, Total = PerRow * Tiers * 2;
        /// <summary>As inclinações que valem comparar (graus). A primeira é a das imagens de conceito.</summary>
        public static readonly float[] Tilts = { 22f, 35f, 50f };
        /// <summary>A que o atalho mostra ao abrir.</summary>
        public const int Recommended = 1;

        const float Length = 2.2f, Width = 0.96f, Thick = 0.6f;
        const float FirstZ = 7.9f, StepZ = 1.32f, Rise = 1.9f, Step = 1.4f;
        /// <summary>Folga mínima entre o colchão de um andar e o do andar vizinho, medida na perpendicular.</summary>
        const float MinGap = 0.75f;
        const float FloorEdge = 3.4f;
        static readonly int[] BackNear = { 4, 5, 7, 9 }, FrontNear = { 2, 4, 5 };

        public static bool Enabled => EnabledFor(TestStart.Active, TestStart.Mode);
        public static bool EnabledFor(bool testing, TestStartMode mode) => testing && mode == TestStartMode.FinalMock;
        public static FinalMock Instance { get; private set; }

        public sealed class Pod
        {
            public Transform body;
            public bool front, near;
            public int tier, index;
        }

        public readonly List<Pod> Pods = new List<Pod>();
        public int TiltIndex { get; private set; }
        public float Tilt => Tilts[TiltIndex];
        public Transform Marker { get; private set; }

        readonly List<Object> owned = new List<Object>();
        readonly List<Transform> decks = new List<Transform>(), rails = new List<Transform>();
        Transform room;
        GUIStyle style;

        public static void Install(RoomLayout room)
        {
            if (!Enabled || room == null) return;
            var scenery = room.GetComponentInChildren<FinalScenery>();
            if (scenery == null) return; // -lr-visual-antigo: a maquete só existe por cima do corredor novo
            var mock = new GameObject("Maquete do final").AddComponent<FinalMock>();
            mock.transform.SetParent(scenery.transform, false);
            mock.room = scenery.transform;
            mock.Build(scenery);
            mock.SetTilt(Recommended);
            Instance = mock;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (var item in owned) Destroy(item);
        }

        void Update()
        {
            var keys = Keyboard.current;
            if (keys != null && keys.f2Key.wasPressedThisFrame) SetTilt((TiltIndex + 1) % Tilts.Length);
        }

        /// <summary>
        /// Lugar da base da cápsula (o pé, embaixo) no plano x/altura. Atrás o pé fica preso à mureta e os andares sobem; na frente
        /// quem fica presa à beira do piso é a cabeça, sempre abaixo dele, e os andares descem.
        /// </summary>
        public static Vector2 Foot(bool front, int tier, float tilt)
        {
            float a = tilt * Mathf.Deg2Rad;
            float step = Mathf.Min(Step, (Rise * Mathf.Cos(a) - MinGap) / Mathf.Sin(a));
            if (!front) return new Vector2(3.85f + step * tier, 0.9f + Rise * tier);
            var head = new Vector2(-3.51f - step * tier, -0.53f - Rise * tier);
            return head - Length * new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        /// <summary>A ponta de cima (a cabeça) da cápsula no mesmo plano.</summary>
        public static Vector2 Head(bool front, int tier, float tilt) =>
            Foot(front, tier, tilt) + Length * new Vector2(Mathf.Cos(tilt * Mathf.Deg2Rad), Mathf.Sin(tilt * Mathf.Deg2Rad));

        public void SetTilt(int index)
        {
            TiltIndex = index;
            var turn = Quaternion.Euler(0f, 0f, Tilt);
            foreach (var pod in Pods)
            {
                var foot = Foot(pod.front, pod.tier, Tilt);
                pod.body.SetLocalPositionAndRotation(new Vector3(foot.x, foot.y, FirstZ - StepZ * pod.index), turn);
            }
            float run = Length * Mathf.Cos(Tilt * Mathf.Deg2Rad), up = Length * Mathf.Sin(Tilt * Mathf.Deg2Rad);
            float middle = FirstZ - StepZ * (PerRow - 1) / 2f, long_ = StepZ * PerRow;
            for (int i = 0; i < decks.Count; i++)
            {
                var foot = Foot(i >= Tiers, i % Tiers, Tilt);
                decks[i].localPosition = new Vector3(foot.x + run / 2f - 0.2f, foot.y - 0.12f, middle);
                decks[i].localScale = new Vector3(run + 0.5f, 0.12f, long_);
                rails[i].localPosition = new Vector3(foot.x + run - 0.2f, foot.y + up / 2f - 0.12f, middle);
                rails[i].localScale = new Vector3(0.12f, up, long_);
            }
        }

        void Build(FinalScenery scenery)
        {
            var floor = Find("Piso").GetComponent<MeshRenderer>();
            HideWhatTheVoidReplaces(floor);
            foreach (var renderer in scenery.Wife.GetComponentsInChildren<Renderer>(true)) renderer.forceRenderingOff = true;

            var plain = Gray(floor.sharedMaterial, 0.55f);
            var near = Gray(floor.sharedMaterial, 0.95f);
            var dark = Gray(floor.sharedMaterial, 0.12f);
            var cube = Boxes("Caixa", new Bounds(Vector3.zero, Vector3.one));
            // Uma caixa comprida e um travesseiro na ponta de cima, para se ver de que lado fica a cabeça.
            var pod = Boxes("Capsula inclinada", new Bounds(new Vector3(Length / 2f, Thick / 2f, 0f), new Vector3(Length, Thick, Width)),
                new Bounds(new Vector3(Length - 0.3f, Thick + 0.06f, 0f), new Vector3(0.36f, 0.12f, Width * 0.6f)));

            for (int side = 0; side < 2; side++)
                for (int tier = 0; tier < Tiers; tier++)
                {
                    decks.Add(Piece("Passarela", cube, dark, transform));
                    rails.Add(Piece("Encosto", cube, dark, transform));
                    for (int i = 0; i < PerRow; i++)
                    {
                        bool front = side == 1, close = tier == 0 && System.Array.IndexOf(front ? FrontNear : BackNear, i) >= 0;
                        Pods.Add(new Pod { front = front, tier = tier, index = i, near = close, body = Piece(close ? "Capsula em destaque" : "Capsula", pod, close ? near : plain, transform) });
                    }
                }

            CutFloor(floor, dark, cube);
            BuildMarker(scenery.Wife, near, cube);
        }

        Transform Find(string name)
        {
            foreach (var child in room.GetComponentsInChildren<Transform>(true)) if (child.name == name) return child;
            return null;
        }

        /// <summary>O piso fora do corredor e as muretas da beira somem do desenho; os colisores ficam.</summary>
        void HideWhatTheVoidReplaces(Renderer floor)
        {
            floor.forceRenderingOff = true;
            foreach (var renderer in room.GetComponentsInChildren<Renderer>(true))
            {
                var root = renderer.transform;
                while (root.parent != null && root.parent != room) root = root.parent;
                if (root.name.StartsWith("MuretaBaixa") && Mathf.Abs(root.localPosition.x) > FloorEdge) renderer.forceRenderingOff = true;
            }
        }

        void CutFloor(MeshRenderer old, Material dark, Mesh cube)
        {
            const float half = 9.3f, repeat = 6f;
            var mesh = new Mesh { name = "Piso do corredor" };
            float u0 = (half - FloorEdge) / (half * 2f) * repeat, u1 = repeat - u0;
            mesh.vertices = new[] { new Vector3(-FloorEdge, 0f, -half), new Vector3(-FloorEdge, 0f, half), new Vector3(FloorEdge, 0f, half), new Vector3(FloorEdge, 0f, -half) };
            mesh.uv = new[] { new Vector2(u0, 0f), new Vector2(u0, repeat), new Vector2(u1, repeat), new Vector2(u1, 0f) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            owned.Add(mesh);
            Piece("Piso cortado", mesh, old.sharedMaterial, transform);
            var edge = Piece("Beira do piso", cube, dark, transform);
            edge.localPosition = new Vector3(0f, -0.2f, 0f);
            edge.localScale = new Vector3(FloorEdge * 2f, 0.38f, half * 2f);
        }

        /// <summary>Esposa de joelhos em blocos: pernas dobradas, tronco inclinado, cabeça e o braço apontado para o menino.</summary>
        void BuildMarker(Transform wife, Material material, Mesh cube)
        {
            Marker = new GameObject("Marcador da esposa").transform;
            Marker.SetParent(transform, false);
            Marker.position = new Vector3(wife.position.x, transform.position.y, wife.position.z);
            var boy = Find("Capsula (Menino)");
            var to = boy.position - Marker.position;
            Marker.rotation = Quaternion.LookRotation(new Vector3(to.x, 0f, to.z));
            void Block(Vector3 at, Vector3 size, float lean)
            {
                var piece = Piece("Bloco", cube, material, Marker);
                piece.SetLocalPositionAndRotation(at, Quaternion.Euler(lean, 0f, 0f));
                piece.localScale = size;
            }
            Block(new Vector3(0f, 0.12f, -0.2f), new Vector3(0.36f, 0.22f, 0.75f), 0f);
            Block(new Vector3(0f, 0.5f, -0.05f), new Vector3(0.38f, 0.62f, 0.24f), 22f);
            Block(new Vector3(0f, 0.95f, 0.14f), new Vector3(0.2f, 0.26f, 0.22f), 0f);
            Block(new Vector3(0.14f, 0.78f, 0.42f), new Vector3(0.09f, 0.09f, 0.62f), -12f);
        }

        Transform Piece(string name, Mesh mesh, Material material, Transform parent)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go.transform;
        }

        Material Gray(Material model, float value)
        {
            var material = new Material(model) { name = "Maquete cinza", mainTexture = null, color = new Color(value, value, value) };
            material.enableInstancing = true;
            owned.Add(material);
            return material;
        }

        Mesh Boxes(string name, params Bounds[] boxes)
        {
            var points = new List<Vector3>();
            var faces = new List<int>();
            foreach (var box in boxes)
                for (int axis = 0; axis < 3; axis++)
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        Vector3 n = Vector3.zero, u = Vector3.zero;
                        n[axis] = sign;
                        u[(axis + 1) % 3] = 1f;
                        var v = Vector3.Cross(n, u);
                        int first = points.Count;
                        foreach (var corner in new[] { -u - v, -u + v, u + v, u - v }) points.Add(box.center + Vector3.Scale(n + corner, box.extents));
                        faces.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
                    }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            owned.Add(mesh);
            return mesh;
        }

        /// <summary>
        /// Quantas cápsulas o jogador vê: a tampa de cada uma é amostrada em 21 pontos e a cápsula conta quando pelo menos
        /// <paramref name="share"/> deles está dentro do quadro e sem outra cápsula ou o piso na frente.
        /// </summary>
        public int CountVisible(Camera camera, float share, System.Predicate<Pod> which = null)
        {
            int count = 0;
            foreach (var pod in Pods)
            {
                if (which != null && !which(pod)) continue;
                int seen = 0;
                for (int i = 0; i < 7; i++)
                    for (int j = -1; j <= 1; j++)
                    {
                        var point = pod.body.TransformPoint(new Vector3(Length * (0.05f + 0.15f * i), Thick + 0.01f, Width * 0.42f * j));
                        var view = camera.WorldToViewportPoint(point);
                        if (view.x >= 0f && view.x <= 1f && view.y >= 0f && view.y <= 1f && !Covered(point, -camera.transform.forward, pod)) seen++;
                    }
                if (seen >= Mathf.Max(1f, share * 21f)) count++;
            }
            return count;
        }

        /// <summary>Há cápsula ou piso entre o ponto e a câmera?</summary>
        public bool Covered(Vector3 point, Vector3 toCamera, Pod except = null)
        {
            var from = room.InverseTransformPoint(point);
            var way = room.InverseTransformDirection(toCamera);
            if (from.y < -0.01f)
            {
                var hit = from + way * (-from.y / way.y);
                if (Mathf.Abs(hit.x) < FloorEdge && Mathf.Abs(hit.z) < 9.3f) return true;
            }
            var shape = new Bounds(new Vector3(Length / 2f, Thick / 2f, 0f), new Vector3(Length, Thick, Width));
            foreach (var pod in Pods)
                if (pod != except && shape.IntersectRay(new Ray(pod.body.InverseTransformPoint(point), pod.body.InverseTransformDirection(toCamera)), out float distance) && distance > 0f) return true;
            return false;
        }

        void OnGUI()
        {
            style ??= new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(14, Screen.height / 45), normal = { textColor = Color.white } };
            GUI.Label(new Rect(Screen.height * 0.02f, Screen.height * 0.45f, Screen.width, Screen.height * 0.05f), "Maquete: inclinação " + Tilt.ToString("0") + "°  (F2 troca)", style);
        }
    }
}
