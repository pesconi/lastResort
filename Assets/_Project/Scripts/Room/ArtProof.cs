using System.Collections.Generic;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Hud;
using LastResort.Player;
using LastResort.Style;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace LastResort.Room
{
    /// <summary>
    /// O visual do jogo: veste os inimigos, os chefões e o jogador com os modelos, dá ao jogador os punhos (<see cref="ArtProofKit.weapon"/>) e as armas
    /// que caem no chão, e faz a mancha na roupa crescer por inimigo morto. Nos inimigos só o desenho muda. Com as ferramentas de teste
    /// (<see cref="Tools"/>) há também um de cada na cápsula e as teclas F1 (filtro) e F3 (mancha); o jogador comum nunca as vê.
    /// </summary>
    public sealed class ArtProof : MonoBehaviour
    {
        public const string KitPath = "ProvaArte";

        /// <summary>O filtro escolhido vale de uma sala para a outra.</summary>
        public static bool FilterOn { get; set; } = true;

        /// <summary>A mancha na roupa do protagonista vale de uma sala para a outra e zera na tentativa seguinte.</summary>
        public static StainLevel Stain { get; private set; } = new StainLevel();

        /// <summary>Só as fumaças e capturas da A1: salas e vitrine com Civis, como na prova que o dono aprovou.</summary>
        public static bool OnlyCivilians { get; set; }

        /// <summary>O visual novo vale sempre, menos com <c>-lr-visual-antigo</c> (comparações).</summary>
        public static bool Enabled => !TestStart.OldLook;

        /// <summary>Ferramentas da prova (F1, F3, vitrine, sem memórias): no atalho <c>arte</c> ou com <c>-lr-arte</c>.</summary>
        public static bool Tools => TestStart.Active && (TestStart.Mode == TestStartMode.Art || TestStart.Art);

        /// <summary>As salas do atalho <c>arte</c> (os oito inimigos em rodízio); com <c>-lr-arte</c> as salas são as do outro atalho.</summary>
        public static bool ArtRooms => TestStart.Active && TestStart.Mode == TestStartMode.Art;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            FilterOn = true;
            Stain = new StainLevel();
            OnlyCivilians = false;
        }

        ArtProofKit kit;
        PlayerController player;
        PersonLook hero;
        MemoryOverlay memory;
        readonly List<(CharacterAnimator body, CharacterAct act)> showcase = new List<(CharacterAnimator, CharacterAct)>();
        GUIStyle label;

        /// <summary>Chamado pelo <see cref="RoomLoader"/> antes de os inimigos nascerem: o molde já sai vestido.</summary>
        public static ArtProof Install(PlayerController player, System.Func<EnemyRole, EnemyBrain> templateOf,
            System.Func<EnemyDefinition, EnemyBrain> bossOf, bool cleanRoom)
        {
            var kit = Resources.Load<ArtProofKit>(KitPath);
            if (kit == null)
            {
                Debug.LogError("[ArtProof] Falta Resources/" + KitPath);
                return null;
            }
            if (!Tools) FilterOn = true; // quem volta depois do final recomeça com o filtro
            var proof = new GameObject("Prova de arte").AddComponent<ArtProof>();
            proof.kit = kit;
            proof.player = player;
            var civilian = templateOf(EnemyRole.Civilian);
            if (civilian != null) Arm(Dress(civilian.transform, kit.civilian, "Visual"), kit.DropOf(EnemyRole.Civilian));
            foreach (var entry in kit.cast)
            {
                var template = templateOf(entry.role);
                if (template == null || entry.model == null) continue;
                HideGrey(template.transform);
                Arm(Dress(template.transform, entry.model), kit.DropOf(entry.role));
            }
            foreach (var entry in kit.bosses)
            {
                var template = entry.boss != null && entry.model != null ? bossOf(entry.boss) : null;
                if (template == null) continue;
                // Os avisos do chão são filhos da raiz e continuam; só as colunas da troca de fase e das barreiras saem, porque tapariam o corpo inteiro (fica o anel, e o contorno acende).
                Dress(template.transform, entry.model, "Visual", "Aviso Fase/Coluna", "Aviso Seguro/Coluna");
            }
            if (kit.player != null) proof.hero = Dress(player.transform, kit.player, "Corpo", "Frente").GetComponent<PersonLook>();
            if (kit.weapon != null) player.SetWeapon(kit.weapon);
            WeaponPickup.Install(player);
            if (cleanRoom && Tools) proof.PlaceShowcase();
            return proof;
        }

        /// <summary>Apaga toda forma cinza do molde, menos o aviso do golpe (a linha de mira, a faixa no chão) e a marca do salto do Guarda.</summary>
        static void HideGrey(Transform body)
        {
            Transform warning = body.Find("Aviso"), target = body.Find("Alvo");
            foreach (var r in body.GetComponentsInChildren<Renderer>(true))
                if ((warning == null || !r.transform.IsChildOf(warning)) && (target == null || !r.transform.IsChildOf(target))) r.enabled = false;
        }

        /// <summary>Esconde as formas cinza e põe o modelo no lugar. Colisor, agente, aviso do chão e luz ficam como estão.</summary>
        static GameObject Dress(Transform body, GameObject model, params string[] hidden)
        {
            foreach (string part in hidden)
            {
                var old = body.Find(part);
                if (old == null) continue;
                foreach (var r in old.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            }
            var made = Instantiate(model, body, false);
            made.name = model.name;
            return made;
        }

        /// <summary>O modelo passa a deixar a arma no chão quando o dono morrer.</summary>
        static void Arm(GameObject model, WeaponDropData drop)
        {
            if (drop != null) model.AddComponent<WeaponCarrier>().Carry(drop);
        }

        void OnEnable() => Combatant.AnyHit += OnAnyHit;
        void OnDisable() => Combatant.AnyHit -= OnAnyHit;

        void OnAnyHit(Combatant target, HitResult result)
        {
            if (result.killed && target.Team == Team.Enemy && kit.stain != null) Stain.AddKill(kit.stain.killsToMax);
        }

        void Start()
        {
            memory = FindAnyObjectByType<MemoryOverlay>();
        }

        static readonly (float right, float ahead, float turn, CharacterAct act)[] Stands =
        {
            (-6.4f, -4.2f, 165f, CharacterAct.Hesitate), (-1.6f, 4.4f, 180f, CharacterAct.Idle),
            (-2.4f, -5.4f, 200f, CharacterAct.Strike), (4.6f, 3.2f, 235f, CharacterAct.Move),
        };

        /// <summary>Um de cada, na ordem do conjunto; o que não muda de lugar é o Civil que hesita.</summary>
        static readonly (float right, float ahead, float turn, CharacterAct act)[] CastStands =
        {
            (-1.6f, 4.4f, 180f, CharacterAct.Strike), (4.6f, 3.2f, 235f, CharacterAct.Strike),
            (-2.4f, -5.4f, 200f, CharacterAct.Strike), (1.6f, 4.6f, 205f, CharacterAct.Strike),
            (-5.6f, 1.6f, 160f, CharacterAct.Strike), (-8.6f, 0.2f, 150f, CharacterAct.Strike),
            (-4.6f, -1.2f, 175f, CharacterAct.Strike),
        };

        void PlaceShowcase()
        {
            // Relativo à câmera, para ficarem em arco diante do jogador, de frente para quem olha.
            Vector3 ahead = new Vector3(0.7071f, 0f, 0.7071f), right = new Vector3(0.7071f, 0f, -0.7071f);
            bool mixed = !OnlyCivilians && kit.cast.Length > 0;
            for (int i = 0; i < (mixed ? 1 + Mathf.Min(kit.cast.Length, CastStands.Length) : Stands.Length); i++)
            {
                var s = mixed && i > 0 ? CastStands[i - 1] : Stands[i];
                var model = mixed && i > 0 ? kit.cast[i - 1].model : kit.civilian;
                Vector3 at = player.transform.position + right * s.right + ahead * s.ahead;
                if (!NavMesh.SamplePosition(at, out var hit, 3f, NavMesh.AllAreas)) continue;
                var go = Instantiate(model, hit.position, Quaternion.Euler(0f, 45f + s.turn, 0f), transform);
                go.name = "Vitrine";
                showcase.Add((go.GetComponent<CharacterAnimator>(), s.act));
            }
        }

        void Update()
        {
            if (Tools && memory != null && memory.IsShowing) memory.Skip(); // a prova é de arte: sem memórias no caminho
            var keys = Tools ? Keyboard.current : null;
            if (keys != null && keys.f1Key.wasPressedThisFrame) FilterOn = !FilterOn;
            bool cleaned = Stain.Enter(RunState.Runs);
            if (keys != null && keys.f3Key.wasPressedThisFrame && kit.stain != null) Stain.Cycle(kit.stain.testSteps);
            if (hero != null)
            {
                bool moved = hero.StainPlace != Stain.Place;
                if (moved) hero.SetStainPlace(Stain.Place);
                hero.SetStain(Stain.Value, hero.IsNew || cleaned || moved);
                hero.SetStainFilter(FilterOn ? 1f : 0f, hero.IsNew);
            }

            foreach (var (body, act) in showcase)
                body.Pose(act, act == CharacterAct.Strike ? Mathf.Repeat(Time.time / 2.6f, 1f) : 0f);

            PersonLook.BirthFilter = FilterOn ? 1f : 0f;
            foreach (var look in PersonLook.All)
                if (look.HasShadow) look.SetFilter(FilterOn ? 1f : 0f, look.IsNew);
        }

        /// <summary>O mesmo que a tecla, e a queda do filtro no final (<see cref="FinalScene"/>).</summary>
        public static void Set(bool filterOn) => FilterOn = filterOn;

        void OnGUI()
        {
            if (!Tools) return;
            // Embaixo do painel do setor: o rodapé é da legenda da Voz e o alto do meio é dos avisos e do chefão.
            float scale = HudLayout.Scale(Screen.width, Screen.height);
            Rect panel = HudLayout.Sector(HudLayout.CanvasSize(Screen.width, Screen.height));
            var area = new Rect(panel.x * scale, (panel.yMax + 8f) * scale, panel.width * scale, 28f * scale);
            if (label == null) label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperRight, richText = false, wordWrap = false };
            label.fontSize = Mathf.RoundToInt(19f * scale);
            string text = "F1: " + (FilterOn ? "tirar o filtro" : "ligar o filtro") + "   F3: mancha " + Mathf.RoundToInt(Stain.Value * 100f) + "% (lugar " + (Stain.Place + 1) + " de " + StainLevel.Places + ")";
            label.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
            GUI.Label(new Rect(area.x + 1.5f, area.y + 1.5f, area.width, area.height), text, label);
            label.normal.textColor = new Color(0.85f, 0.9f, 0.95f, 0.9f);
            GUI.Label(area, text, label);
        }
    }
}
