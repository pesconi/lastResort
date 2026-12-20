using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastResort.Core
{
    /// <summary>Golpes e gestos do chefão 2 (o duelista).</summary>
    public enum DuelistMove { None, PhaseChange, Slash, Finisher, Dash, Backshot, Hold, Dodge }

    /// <summary>O que o duelista sabe na hora de escolher o próximo gesto.</summary>
    public struct DuelistSituation
    {
        public int phase;
        public float distance;
        /// <summary>Golpes que faltam na sequência em curso, contando o próximo (0 = fora de uma sequência).</summary>
        public int comboRemaining;
        public bool dodgeWanted;
        public bool holdReady;
        public bool dashReady;
        public bool backshotDue;
        /// <summary>Sorteio de 0 a 1 (injetado, para teste).</summary>
        public float roll;
    }

    /// <summary>Distâncias e chances da escolha (valores vêm de <c>DuelistTuning</c>).</summary>
    public struct DuelistRules
    {
        public float strikeRange;
        public float comboAbortRange;
        public float dashMinDistance;
        public float holdChance;
    }

    /// <summary>
    /// Escolha do próximo gesto do duelista, sem Unity: esquiva (se a cota deixa) > barreiras (a partir da fase 2) >
    /// avanço (longe) > sequência de golpes ou recuo com tiro (perto). Em sequência, só continua se o alvo ficou perto.
    /// </summary>
    public static class DuelistPlanner
    {
        public static DuelistMove Choose(in DuelistRules rules, in DuelistSituation s)
        {
            if (s.comboRemaining > 0)
            {
                if (s.distance > rules.comboAbortRange) return DuelistMove.None;
                return s.comboRemaining == 1 ? DuelistMove.Finisher : DuelistMove.Slash;
            }
            if (s.dodgeWanted) return DuelistMove.Dodge;
            if (s.holdReady && s.roll < rules.holdChance) return DuelistMove.Hold;
            if (s.distance >= rules.dashMinDistance && s.dashReady) return DuelistMove.Dash;
            if (s.distance <= rules.strikeRange) return s.backshotDue ? DuelistMove.Backshot : DuelistMove.Slash;
            return DuelistMove.None;
        }
    }

    /// <summary>
    /// Teto para a esquiva do duelista: só esquiva depois de levar <c>hitsToDodge</c> golpes dentro de <c>window</c> segundos,
    /// respeita uma pausa e tem um máximo por fase. Sem isto, ele fugiria de tudo e a luta viraria espera.
    /// </summary>
    public sealed class DodgeBudget
    {
        readonly int hitsToDodge, maxPerPhase;
        readonly float window, cooldown;
        readonly List<float> hits = new List<float>();
        float lastDodge = float.NegativeInfinity;
        int phase, usedInPhase;

        public int TotalUsed { get; private set; }

        public DodgeBudget(int hitsToDodge, float window, float cooldown, int maxPerPhase)
        {
            this.hitsToDodge = Math.Max(1, hitsToDodge);
            this.window = window;
            this.cooldown = cooldown;
            this.maxPerPhase = Math.Max(0, maxPerPhase);
        }

        public void RegisterHit(float now) => hits.Add(now);

        public bool Wanted(float now, int currentPhase)
        {
            if (currentPhase != phase) { phase = currentPhase; usedInPhase = 0; }
            if (usedInPhase >= maxPerPhase || now < lastDodge + cooldown) return false;
            hits.RemoveAll(t => now - t > window);
            return hits.Count >= hitsToDodge;
        }

        public void Used(float now)
        {
            lastDodge = now;
            usedInPhase++;
            TotalUsed++;
            hits.Clear();
        }
    }
}
