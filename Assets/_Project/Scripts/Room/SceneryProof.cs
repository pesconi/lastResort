using System.Collections.Generic;
using LastResort.Core;
using LastResort.Data;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LastResort.Room
{
    /// <summary>
    /// Cenário novo por setor (D-ARTE-11). Esconde o desenho antigo e põe as peças novas no lugar; colisores, malha de navegação e
    /// porta são os mesmos. Cada setor tem o seu <see cref="SceneryKit"/> (<c>CenarioSetor1</c>, <c>CenarioSetor2</c>) e só mudam as salas
    /// que estão nele. O setor 1 vale no jogo normal; o setor 2, por enquanto, só em <c>-lr-teste cenario2</c> (uma sala de teste).
    /// <c>-lr-visual-antigo</c> devolve o antigo; F2 alterna os dois só em <c>-lr-teste cenario|cenario-chefao1|cenario2</c>.
    /// </summary>
    public sealed class SceneryProof : MonoBehaviour
    {
        /// <summary>A sala de teste do setor 2 (Hidroponia A) e a altura do setor em que o atalho a põe.</summary>
        public const int Sector2Room = 4, Sector2Index = 3;
        /// <summary>Só para as provas: a sala que aparece no lugar da sorteada (negativo = a sorteada).</summary>
        public static int ForcedRoom = -1;

        public static bool Enabled => !TestStart.OldLook;
        /// <summary>Atalhos do cenário: F2 e a sala escolhida pelas provas.</summary>
        public static bool Tools => Enabled && TestStart.Active && (TestStart.Mode == TestStartMode.Scenery || TestStart.Mode == TestStartMode.SceneryBoss || Sector2Test);
        /// <summary>Atalho <c>-lr-teste cenario2</c>: o único lugar em que o setor 2 usa o cenário novo.</summary>
        public static bool Sector2Test => TestStart.Active && TestStart.Mode == TestStartMode.Scenery2;
        public static SceneryProof Instance { get; private set; }

        readonly List<Renderer> oldLook = new List<Renderer>();
        readonly List<Light> oldLights = new List<Light>();
        readonly List<GameObject> pieces = new List<GameObject>();
        SceneryKit kit;
        Light sun, playerLight;
        Color ambient;
        ColorAdjustments grade;
        SplitToning toning;
        Color filterBefore, toneBefore;
        float saturationBefore;
        float sunBefore, playerBefore;

        public bool IsOn { get; private set; }
        public RoomScenery Scenery { get; private set; }

        /// <summary>A sala a montar: a sorteada, salvo quando uma prova pede outra.</summary>
        public static int RoomFor(int drawn)
        {
            if (Tools && ForcedRoom >= 0) return ForcedRoom;
            return Sector2Test && Enabled && RunState.Sector == 2 && RunState.Index == Sector2Index ? Sector2Room : drawn;
        }

        /// <summary>O cenário novo do setor, ou nulo se ele ainda usa só o de hoje.</summary>
        public static SceneryKit KitOf(int sector) =>
            sector == 1 || (sector == 2 && Sector2Test) ? Resources.Load<SceneryKit>("CenarioSetor" + sector) : null;

        public static void Install(RoomLayout room, Transform player)
        {
            if (!Enabled || RunState.InFinal) return;
            var kit = KitOf(RunState.Sector);
            if (kit == null) return;
            var scenery = kit.For(RoomFor(RunState.CurrentRoom));
            if (scenery == null) return;
            var proof = new GameObject("Cenario novo").AddComponent<SceneryProof>();
            Instance = proof;
            proof.kit = kit;
            proof.Build(scenery, room, player);
            proof.Set(true);
        }

        void Build(RoomScenery scenery, RoomLayout room, Transform player)
        {
            Scenery = scenery;
            var exit = room.GetComponentInChildren<RoomExit>(true);

            var arena = GameObject.Find("Arena");
            if (arena != null) Collect(arena);
            Collect(room.gameObject);
            var pools = GameObject.Find("Iluminacao");
            if (pools != null)
                foreach (var light in pools.GetComponentsInChildren<Light>(true))
                    if (System.Array.IndexOf(kit.replacedLights, light.name) >= 0)
                    {
                        oldLights.Add(light);
                        // O feixe é filho ou irmão da luz: some junto com ela.
                        foreach (var beam in light.GetComponentsInChildren<Renderer>(true)) Hide(beam);
                    }
            if (pools != null)
                foreach (var beam in pools.GetComponentsInChildren<Renderer>(true))
                    if (beam.name.StartsWith("Feixe")) Hide(beam);

            pieces.Add(Instantiate(scenery.dressing, transform));
            // Filhas dos objetos que a saída já liga e desliga: a porta nova abre junto com a antiga.
            if (exit != null)
            {
                pieces.Add(Place(kit.doorClosed, exit.ClosedVisual));
                pieces.Add(Place(kit.doorOpen, exit.OpenVisual));
            }

            sun = Find("Luz Direcional");
            foreach (var light in player.GetComponentsInChildren<Light>(true)) if (light.name == "Luz Jogador") playerLight = light;
            ambient = RenderSettings.ambientLight;
            if (sun != null) sunBefore = sun.intensity;
            if (playerLight != null) playerBefore = playerLight.intensity;
            if (kit.ownGrade) FindGrade();
        }

        /// <summary>O filtro de cor que o setor já aplicou à cena, guardado para voltar com o cenário antigo.</summary>
        void FindGrade()
        {
            var visual = GameObject.Find("Visual");
            if (visual == null || !visual.TryGetComponent<Volume>(out var volume)) return;
            var profile = volume.profile; // cópia só desta cena; o asset não muda
            if (profile.TryGet(out grade))
            {
                filterBefore = grade.colorFilter.value;
                saturationBefore = grade.saturation.value;
            }
            if (profile.TryGet(out toning)) toneBefore = toning.shadows.value;
        }

        static Light Find(string name)
        {
            var found = GameObject.Find(name);
            return found != null ? found.GetComponent<Light>() : null;
        }

        void Collect(GameObject root)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true)) Hide(renderer);
        }

        void Hide(Renderer renderer)
        {
            if (renderer.enabled && !IsKept(renderer.transform) && !oldLook.Contains(renderer)) oldLook.Add(renderer);
        }

        /// <summary>Parte do desenho de hoje que a sala conserva (a cápsula do início, as placas do chefão).</summary>
        public bool IsKept(Transform part)
        {
            for (; part != null; part = part.parent) if (System.Array.IndexOf(Scenery.keep, part.name) >= 0) return true;
            return false;
        }

        static GameObject Place(GameObject piece, GameObject parent)
        {
            var placed = Instantiate(piece, parent.transform);
            placed.transform.SetPositionAndRotation(piece.transform.position, piece.transform.rotation);
            return placed;
        }

        /// <summary>Liga o cenário novo ou devolve o antigo, na hora.</summary>
        public void Set(bool on)
        {
            IsOn = on;
            foreach (var renderer in oldLook) if (renderer != null) renderer.enabled = !on;
            foreach (var light in oldLights) if (light != null) light.enabled = !on;
            foreach (var piece in pieces) if (piece != null) piece.SetActive(on);
            RenderSettings.ambientLight = on ? kit.ambient : ambient;
            if (sun != null) sun.intensity = on ? kit.sun : sunBefore;
            if (playerLight != null) playerLight.intensity = on ? kit.playerLight : playerBefore;
            if (grade != null)
            {
                grade.colorFilter.value = on ? kit.colorFilter : filterBefore;
                grade.saturation.value = on ? kit.saturation : saturationBefore;
            }
            if (toning != null) toning.shadows.value = on ? kit.shadowTone : toneBefore;
        }

        void Update()
        {
            var keys = Tools ? Keyboard.current : null;
            if (keys != null && keys.f2Key.wasPressedThisFrame) Set(!IsOn);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
