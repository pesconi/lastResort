using System;
using System.Collections.Generic;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// Mede a tentativa em curso (salas, tempo, dano sofrido, causa da morte) para o relatório local.
    /// Estático como <see cref="RunState"/>, porque cada sala recarrega a cena. Alimentado pelo <see cref="RoomDirector"/>.
    /// </summary>
    public static class AttemptLog
    {
        static int trackedRun = -1;
        static float startReal, startPlay, roomStartPlay;
        static string lastSource;

        /// <summary>Tentativa sendo medida; nula fora de uma.</summary>
        public static AttemptReport Current { get; private set; }
        /// <summary>Tempo de jogo da tentativa até agora; 0 fora de uma.</summary>
        public static float PlaySeconds => Current == null ? 0f : Time.time - startPlay;
        /// <summary>A última tentativa terminada (para a tela de fim e as fumaças).</summary>
        public static AttemptReport Last { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            trackedRun = -1;
            Current = null;
            Last = null;
            lastSource = null;
        }

        /// <summary>Uma sala do setor começou. Abre uma tentativa nova quando o <see cref="RunState"/> trocou de tentativa.</summary>
        public static void EnterRoom(string roomName)
        {
            if (!RunState.HasRun) return;
            if (Current == null || trackedRun != RunState.Runs)
            {
                trackedRun = RunState.Runs;
                startReal = Time.realtimeSinceStartup;
                startPlay = Time.time;
                lastSource = null;
                Current = new AttemptReport
                {
                    startedAt = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss"),
                    seed = RunState.Seed,
                    bodyLevels = BodyShop.Snapshot(BodyState.Data),
                };
            }
            CloseRoom();
            roomStartPlay = Time.time;
            if (Current.deepestSector != RunState.Sector)
            {
                Current.deepestSector = RunState.Sector;
                Current.sequenceLength += RunState.Sequence.Length;
            }
            Current.deepestRoom = RunState.Index; // só se anda para a frente
            Current.rooms.Add(new RoomReport { sector = RunState.Sector, index = RunState.Index, room = roomName });
        }

        /// <summary>O jogador levou um golpe.</summary>
        public static void PlayerHit(in HitResult result)
        {
            if (Current == null || Current.rooms.Count == 0) return;
            var room = Current.rooms[Current.rooms.Count - 1];
            room.damageTaken += result.damageDealt;
            room.hitsTaken++;
            Current.damageTaken += result.damageDealt;
            Current.hitsTaken++;
            lastSource = DeathCauseName.Clean(result.hit.source);
        }

        public static void RoomCleared()
        {
            if (Current == null || Current.rooms.Count == 0) return;
            var room = Current.rooms[Current.rooms.Count - 1];
            if (room.cleared) return;
            room.cleared = true;
            Current.roomsCleared++;
        }

        /// <summary>A sala em curso foi planejada com este número de ondas.</summary>
        public static void RoomWaves(int count)
        {
            if (Current == null || Current.rooms.Count == 0) return;
            Current.rooms[Current.rooms.Count - 1].waves = count;
        }

        /// <summary>O jogador comprou uma melhoria do corpo: a tentativa passa a levá-la.</summary>
        public static void BodyChanged()
        {
            if (Current != null) Current.bodyLevels = BodyShop.Snapshot(BodyState.Data);
        }

        /// <summary>A tentativa ganhou moeda do corpo (sala ou chefão).</summary>
        public static void CurrencyEarned(int amount)
        {
            if (Current != null) Current.currencyEarned += amount;
        }

        /// <summary>O jogador escolheu uma melhoria na tela que abre ao limpar a sala; fica na sala recém-limpa.</summary>
        public static void UpgradeChosen(string name)
        {
            if (Current == null || Current.rooms.Count == 0) return;
            Current.rooms[Current.rooms.Count - 1].upgrade = name;
        }

        /// <summary>A tela de escolha abriu: o que foi oferecido (e se foi dilema) fica na sala recém-limpa.</summary>
        public static void UpgradesOffered(IReadOnlyList<UpgradePick> cards, bool dilemma)
        {
            if (Current == null || Current.rooms.Count == 0) return;
            var room = Current.rooms[Current.rooms.Count - 1];
            room.dilemma = dilemma;
            room.offers.Clear();
            foreach (var c in cards)
                room.offers.Add(new OfferCardReport { name = c.data.displayName, level = c.level, quality = QualityName(c), pact = c.IsPact, fusion = c.IsFusion });
        }

        /// <summary>A carta escolhida: nome, nível e qualidade, e a marca na lista do que foi oferecido.</summary>
        public static void UpgradeChosen(in UpgradePick pick)
        {
            if (Current == null || Current.rooms.Count == 0) return;
            var room = Current.rooms[Current.rooms.Count - 1];
            room.upgrade = pick.data.displayName;
            room.upgradeLevel = pick.level;
            room.upgradeQuality = QualityName(pick);
            foreach (var o in room.offers)
                if (o.name == pick.data.displayName) o.chosen = true;
        }

        static string QualityName(in UpgradePick pick) =>
            pick.quality == UpgradeQuality.Rare ? "rara" : pick.quality == UpgradeQuality.Weak ? "fraca" : "comum";

        /// <summary>Fecha a tentativa com o desfecho (<see cref="AttemptReport.Death"/> etc.) e grava, se a gravação estiver ligada.</summary>
        public static AttemptReport End(string outcome)
        {
            if (Current == null) return null;
            CloseRoom();
            var report = Current;
            report.outcome = outcome;
            report.deathCause = outcome == AttemptReport.Death ? lastSource ?? "desconhecido" : "";
            report.currencyBalance = BodyState.Currency;
            report.realSeconds = Time.realtimeSinceStartup - startReal;
            report.playSeconds = Time.time - startPlay;
            Current = null;
            Last = report;
            Persistence.WriteReport(report);
            return report;
        }

        static void CloseRoom()
        {
            if (Current == null || Current.rooms.Count == 0) return;
            var room = Current.rooms[Current.rooms.Count - 1];
            if (room.seconds <= 0f) room.seconds = Time.time - roomStartPlay;
        }
    }
}
