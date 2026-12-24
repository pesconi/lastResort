using System.Collections.Generic;
using LastResort.Core;
using LastResort.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LastResort.Room
{
    /// <summary>
    /// Cenário novo nas salas do setor 1 (D-ARTE-11), no jogo normal e nos atalhos. Esconde o desenho antigo e põe as peças novas no lugar;
    /// colisores, malha de navegação e porta são os mesmos. <c>-lr-visual-antigo</c> devolve o antigo; F2 alterna os dois só em
    /// <c>-lr-teste cenario|cenario-chefao1</c>.
    /// </summary>
    public sealed class SceneryProof : MonoBehaviour
    {
        public const string KitPath = "CenarioSetor1";
        /// <summary>Só para as provas: a sala que aparece no lugar da sorteada (negativo = a sorteada).</summary>
        public static int ForcedRoom = -1;

        public static bool Enabled => !TestStart.OldLook;
        /// <summary>Atalhos do cenário: F2 e a sala escolhida pelas provas.</summary>
        public static bool Tools => Enabled && TestStart.Active && (TestStart.Mode == TestStartMode.Scenery || TestStart.Mode == TestStartMode.SceneryBoss);
        public static SceneryProof Instance { get; private set; }

        readonly List<Renderer> oldLook = new List<Renderer>();
        readonly List<Light> oldLights = new List<Light>();
        readonly List<GameObject> pieces = new List<GameObject>();
        SceneryKit kit;
        Light sun, playerLight;
        Color ambient;
        float sunBefore, playerBefore;

        public bool IsOn { get; private set; }
        public RoomScenery Scenery { get; private set; }

        /// <summary>A sala a montar: a sorteada, salvo quando uma prova pede outra.</summary>
        public static int RoomFor(int drawn) => Tools && ForcedRoom >= 0 ? ForcedRoom : drawn;

        public static void Install(RoomLayout room, Transform player)
        {
            if (!Enabled || RunState.InFinal || RunState.Sector != 1) return;
            var kit = Resources.Load<SceneryKit>(KitPath);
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
