using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Feedback;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// Sorteia os lampejos de rosto (4.7) nas salas de combate do setor que os liga (<c>SectorDefinition.faceFlash</c>): de tempos em
    /// tempos, uma sombra com cabeça humana mostra um rosto por uma fração de segundo. Raro (pausa longa entre eles e teto por sala),
    /// nunca enquanto alguma sombra avisa um golpe, e o lampejo é cortado se a sombra começar a atacar ou morrer.
    /// Nenhum texto, nenhuma explicação. As regras (quando) ficam em <see cref="FaceFlashPlanner"/>.
    /// </summary>
    public sealed class FaceFlashDirector : MonoBehaviour
    {
        [SerializeField] private RoomLoader loader;
        [SerializeField] private RoomDirector director;

        const float RecheckDelay = 0.8f;

        FaceFlashRules rules;
        bool manualOnly;
        System.Random rng;
        float notBefore;
        int doneInRoom;
        FaceFlash current;
        EnemyBrain host;

        public int FlashesDone => doneInRoom;
        public bool Flashing => current != null && current.Active;
        public bool Enabled => rules.enabled;

        void Start()
        {
            var sector = loader != null ? loader.Sector : null;
            if (sector == null || !sector.faceFlash.enabled || RunState.IsLastRoom || RunState.InFinal) return;
            rules = sector.faceFlash;
            rng = new System.Random(unchecked((RunState.HasRun ? RunState.Seed : 0) * 2477 + RunState.Index * 9173 + 5));
            notBefore = Time.time + FaceFlashPlanner.FirstDelay(rng, rules);
        }

        /// <summary>Só para os testes e a fumaça: pede um lampejo agora na sombra dada, respeitando as mesmas regras.</summary>
        public bool TryFlashNow(EnemyBrain enemy, float duration, float now)
        {
            if (!rules.enabled) return false;
            if (!FaceFlashPlanner.CanStart(rules, now, notBefore, doneInRoom, Flashing, AnyWarning())) return false;
            return StartOn(enemy, duration, now);
        }

        /// <summary>Liga as regras direto e só aceita lampejos pedidos por <see cref="TryFlashNow"/> (a fumaça e as capturas não passam pelo carregador).</summary>
        public void Configure(FaceFlashRules newRules, int seed)
        {
            rules = newRules;
            rng = new System.Random(seed);
            notBefore = 0f;
            doneInRoom = 0;
            manualOnly = true;
        }

        static Renderer HeadOf(EnemyBrain e)
        {
            var head = e.transform.Find("Visual/Cabeca");
            return head != null ? head.GetComponent<Renderer>() : null;
        }

        static bool AnyWarning()
        {
            foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                if (e.enabled && !e.Combatant.IsDead && e.IsWindingUp) return true;
            return false;
        }

        bool StartOn(EnemyBrain enemy, float duration, float now)
        {
            if (enemy == null || enemy.Combatant.IsDead || enemy.IsAttacking) return false;
            var head = HeadOf(enemy);
            if (head == null) return false;
            var flash = enemy.GetComponent<FaceFlash>();
            if (flash == null) flash = enemy.gameObject.AddComponent<FaceFlash>();
            if (!flash.Begin(head, FaceArt.Neutral(), duration)) return false;
            current = flash;
            host = enemy;
            doneInRoom++;
            notBefore = now + duration + FaceFlashPlanner.Gap(rng, rules);
            return true;
        }

        void Update()
        {
            if (!rules.enabled) return;
            if (Flashing)
            {
                // Corta o lampejo se a sombra ataca ou morre: o rosto nunca cobre um aviso.
                if (host == null || host.Combatant.IsDead || host.IsAttacking) current.Cancel();
                return;
            }
            if (manualOnly) return;
            float now = Time.time;
            if (now < notBefore || director == null || director.Status != RoomDirector.Outcome.Fighting) return;
            if (!FaceFlashPlanner.CanStart(rules, now, notBefore, doneInRoom, false, AnyWarning()))
            {
                if (doneInRoom < rules.maxPerRoom) notBefore = now + RecheckDelay;
                return;
            }
            var candidates = new System.Collections.Generic.List<EnemyBrain>();
            foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                if (!e.Combatant.IsDead && !e.IsAttacking && HeadOf(e) != null) candidates.Add(e);
            if (candidates.Count == 0) { notBefore = now + RecheckDelay; return; }
            StartOn(candidates[rng.Next(candidates.Count)], FaceFlashPlanner.Duration(rng, rules), now);
        }
    }
}
