using System.Linq;
using LastResort.Core;
using LastResort.Data;
using LastResort.Feedback;
using LastResort.Player;
using LastResort.Style;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// No jogador: pega as armas simples por que ele passa e, nas travadas, estende a mão e é recusado. Nada disto tira o controle, muda a
    /// velocidade ou interrompe golpe: os gestos são só desenho, e o combate os corta. A regra está em <see cref="FloorWeaponRules"/>.
    /// A arma na mão vai com ele para a sala seguinte, com os golpes que restam, e se perde com a tentativa.
    /// </summary>
    public sealed class WeaponPickup : MonoBehaviour
    {
        const string RefuseClip = "recusa";
        /// <summary>Quanto o tronco se inclina ao pegar e ao tocar a arma travada (graus).</summary>
        const float PickLean = 38f, RefuseLean = 30f;
        /// <summary>Entrada e saída do braço ao pegar (s), e a saída quando o combate corta.</summary>
        const float PickIn = 0.05f, PickOut = 0.16f, CutOut = 0.05f;

        static WeaponData carried;
        static int carriedHits, carriedRun;
        static float lastRefusal;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            carried = null;
            lastRefusal = float.NegativeInfinity;
        }

        PlayerController player;
        CharacterAnimator model;
        Renderer[] pieces;
        HandReach reach;
        HandScan scan;
        RefusalPanel panel;

        /// <summary>A arma a caminho da mão, e a peça na mão que ela vira na chegada.</summary>
        FloorWeapon flying;
        Transform grip;
        Vector3 floorSpot, gripCentre, gripAxis;
        Quaternion floorTurn;
        float flightAge, pickWeight;

        /// <summary>A arma travada que está lendo a mão, e há quanto tempo.</summary>
        FloorWeapon reaching;
        float reachAge;
        bool accused;

        /// <summary>O que está escrito agora junto da arma ("" = nada).</summary>
        public string RefusalText => panel != null ? panel.Text : "";
        public RefusalPanel Panel => panel;
        /// <summary>A arma no ar entre o chão e a mão (nulo: nenhuma).</summary>
        public FloorWeapon Flying => flying;
        /// <summary>A arma travada está lendo a mão agora.</summary>
        public bool Reading => scan != null && scan.Reading;

        public static WeaponPickup Install(PlayerController player)
        {
            var made = player.gameObject.AddComponent<WeaponPickup>();
            made.player = player;
            made.model = player.GetComponentInChildren<CharacterAnimator>();
            made.pieces = made.model != null ? made.model.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            if (made.model != null) made.reach = new HandReach(made.model.Animator);
            FloorWeapon.RingMaterial = player.SwingVisual != null ? player.SwingVisual.GetComponent<Renderer>().sharedMaterial : null;
            if (carried != null && carriedRun == RunState.Runs) player.SetWeapon(carried, carriedHits);
            else carried = null;
            player.WeaponBroke += made.OnBroke;
            return made;
        }

        void OnDestroy()
        {
            if (player != null) player.WeaponBroke -= OnBroke;
            if (flying != null) Destroy(flying.gameObject);
            if (scan != null) Destroy(scan.gameObject);
            if (panel != null) Destroy(panel.gameObject);
        }

        void Update()
        {
            if (player.IsDead) carried = null;
            else
            {
                Remember();
                Read();
                Look();
            }
        }

        /// <summary>Depois da animação do corpo: a mão vai por cima dela, e a arma no ar persegue a mão já no lugar.</summary>
        void LateUpdate()
        {
            Fly();
            MoveReading();
            ShowHeld();
        }

        void Remember()
        {
            carried = player.HeldPiece != null && player.Wear.Breakable ? player.Weapon : null;
            carriedHits = player.Wear.Left;
            carriedRun = RunState.Runs;
        }

        /// <summary>A mão na arma travada: se o combate cortou o gesto antes de ela acusar, não houve recusa e ela pode tentar de novo.</summary>
        void Read()
        {
            if (reaching == null) return;
            if (!player.IsFree || model == null || !model.ArmBusy)
            {
                reaching = null;
                return;
            }
            reachAge += Time.deltaTime;
            if (accused || reachAge < RefusalBeat.AccuseAt) return;
            accused = true;
            reaching.Refuse();
            lastRefusal = Time.time;
            if (panel == null) panel = RefusalPanel.Build(transform);
            panel.Show(reaching);
            AudioService.Play(SoundCue.WeaponRefused);
        }

        void MoveReading()
        {
            if (reaching == null || reach == null)
            {
                if (scan != null) scan.Hide();
                return;
            }
            // A mão pousa logo acima da arma; repelida, é jogada para trás do ombro.
            Vector3 weapon = reaching.transform.position + Vector3.up * 0.12f;
            Vector3 thrown = reach.Shoulder + transform.right * 0.45f - transform.forward * 0.35f + Vector3.up * 0.25f;
            float push = RefusalBeat.Push(reachAge);
            reach.Apply(Vector3.Lerp(weapon, thrown, push), RefusalBeat.ArmWeight(reachAge), Mathf.Lerp(RefuseLean, -12f, push));
            if (scan == null) scan = HandScan.Build(FloorWeapon.RingMaterial);
            scan.Show(reachAge, weapon, reach.Hand.position, reach.Elbow);
        }

        void Look()
        {
            bool free = player.IsFree && reaching == null && flying == null && (model == null || !model.Gesturing);
            if (!free) return;
            FloorWeapon best = null;
            var act = FloorWeaponAct.None;
            float nearest = float.MaxValue;
            foreach (var item in FloorWeapon.All)
            {
                Vector3 to = item.transform.position - transform.position;
                to.y = 0f;
                float distance = to.magnitude;
                if (distance >= nearest) continue;
                var d = item.Data;
                var what = FloorWeaponRules.Decide(true, player.HeldPiece != null, d.Locked, item.Refused, distance, Vector3.Dot(transform.forward, to) > 0f,
                    d.takeRadius, d.refuseRadius, Time.time - lastRefusal, d.refuseInterval);
                if (what == FloorWeaponAct.None) continue;
                (best, act, nearest) = (item, what, distance);
            }
            if (act == FloorWeaponAct.Take) Take(best);
            else if (act == FloorWeaponAct.Refuse) StartReaching(best);
        }

        void Take(FloorWeapon item)
        {
            // A arma já vale no toque; o voo e o gesto são só desenho, então atacar no meio deles não perde nada.
            player.SetWeapon(item.Data.weapon);
            Remember(); // vale para a sala seguinte mesmo que a porta se abra neste quadro
            AudioService.Play(SoundCue.WeaponPicked);
            var piece = pieces.FirstOrDefault(p => p != null && p.name == item.Data.weapon.heldPiece);
            item.LeaveFloor();
            if (reach == null || piece == null)
            {
                Destroy(item.gameObject);
                return;
            }
            flying = item;
            flightAge = 0f;
            (floorSpot, floorTurn) = (item.Body.position, item.Body.rotation);
            FindGrip(piece);
        }

        /// <summary>Onde fica o meio da arma e para onde ela aponta, medidos no osso que a carrega: é ali que o voo termina.</summary>
        void FindGrip(Renderer piece)
        {
            grip = piece is SkinnedMeshRenderer skin ? skin.bones.FirstOrDefault(b => b.name == piece.name) ?? reach.Hand : piece.transform;
            var (centre, axis) = WeaponCarrier.Measure(piece);
            gripCentre = grip.InverseTransformPoint(centre);
            gripAxis = grip.InverseTransformDirection(axis);
        }

        void Fly()
        {
            bool going = flying != null;
            if (going && player.HeldPiece != flying.Data.weapon.heldPiece)
            {
                Destroy(flying.gameObject); // quebrou ou foi trocada antes de chegar
                flying = null;
                going = false;
            }
            if (going) flightAge += Time.deltaTime;
            // O combate manda no braço: o gesto sai de baixo dele, mas a arma segue até a mão onde ela estiver.
            float step = Time.deltaTime / (!player.IsFree ? CutOut : going ? PickIn : PickOut);
            pickWeight = Mathf.MoveTowards(pickWeight, going && player.IsFree ? 1f : 0f, step);
            if (reach != null) reach.Apply(floorSpot, pickWeight, PickLean);
            if (!going) return;
            if (WeaponFlight.Arrived(flightAge))
            {
                Destroy(flying.gameObject);
                flying = null;
                return;
            }
            float t = WeaponFlight.Progress(flightAge);
            Vector3 along = grip.TransformDirection(gripAxis);
            if (Vector3.Dot(along, floorTurn * Vector3.forward) < 0f) along = -along;
            flying.Body.SetPositionAndRotation(WeaponFlight.Position(floorSpot, grip.TransformPoint(gripCentre), t),
                Quaternion.Slerp(floorTurn, Quaternion.FromToRotation(floorTurn * Vector3.forward, along) * floorTurn, t));
        }

        void StartReaching(FloorWeapon item)
        {
            reaching = item;
            reachAge = 0f;
            accused = false;
            if (model != null) model.PlayArm(RefuseClip, RefusalBeat.Seconds);
        }

        void ShowHeld()
        {
            string held = flying == null ? player.HeldPiece : null;
            foreach (var piece in pieces)
                if (piece != null && IsWeapon(piece.name)) piece.enabled = piece.name == held;
        }

        readonly System.Collections.Generic.HashSet<string> known = new System.Collections.Generic.HashSet<string>();

        /// <summary>Só mexe em peças que alguma arma já usou: o resto do modelo não é daqui.</summary>
        bool IsWeapon(string piece)
        {
            if (player.HeldPiece != null) known.Add(player.HeldPiece);
            return known.Contains(piece);
        }

        void OnBroke(WeaponData weapon)
        {
            var piece = pieces.FirstOrDefault(p => p != null && p.name == weapon.heldPiece);
            // No ponto da pancada: neste quadro o modelo ainda não chegou ao gesto do impacto.
            Vector3 at = transform.position + Vector3.up * 1.1f + transform.forward * 1.1f;
            WeaponShards.Spawn(piece != null ? piece.sharedMaterial : null, at, transform.forward);
            AudioService.Play(SoundCue.WeaponBroke);
        }
    }
}
