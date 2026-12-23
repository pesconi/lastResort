using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Feedback;
using LastResort.Hud;
using LastResort.Player;
using LastResort.Room;
using LastResort.Style;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Fumaça e capturas da 4.3d. Fumaça (sem <c>-quit</c>): com o atalho <c>fusoes</c> a tentativa já tem as melhorias que liberam as 8 fusões;
    /// cada oferta traz a próxima fusão (dourada, garantida), as 8 são pegas, a HUD mostra os 8 quadros dourados e cada efeito acontece de verdade
    /// contra inimigos reais (um por vez, só com a fusão testada ligada). Capturas (sem <c>-quit</c>, com gráficos): <c>C:\Projects\lastResort-builds\capturas-4-3d</c>.
    /// </summary>
    public static partial class Etapa4_3d
    {
        const string CaptureDir = @"C:\Projects\lastResort-builds\capturas-4-3d";
        static readonly FieldInfo CatalogField = typeof(UpgradeScreen).GetField("catalog", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly FieldInfo FacingField = typeof(PlayerController).GetField("facing", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly FieldInfo AttackPressed = typeof(PlayerInputReader).GetField("attackPressedAt", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly FieldInfo DodgePressed = typeof(PlayerInputReader).GetField("dodgePressedAt", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly FieldInfo AttackLine = typeof(PlayerController).GetField("attack", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly FieldInfo TilesField = typeof(CombatHud).GetField("tiles", BindingFlags.Instance | BindingFlags.NonPublic);

        static void Teleport(PlayerController player, Vector3 point)
        {
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.position = point + Vector3.up * 0.05f;
            body.enabled = true;
        }

        static void Face(PlayerController player, Vector3 direction)
        {
            direction.y = 0f;
            FacingField.SetValue(player, direction.normalized);
            player.transform.rotation = Quaternion.LookRotation(direction.normalized);
        }

        static void SetUpgrades(PlayerController player, params UpgradeData[] list)
        {
            RunState.Upgrades.Clear();
            foreach (var u in list) RunState.AddUpgrade(u);
            player.ApplyUpgrades(RunState.Upgrades);
        }

        static EnemyBrain Dummy(RoomLoader loader, RoomDirector director, Vector3 near, bool ai)
        {
            var at = NavMesh.SamplePosition(near, out var hit, 1.5f, NavMesh.AllAreas) ? hit.position : near;
            var e = Object.Instantiate(loader.PickTemplate(EnemyRole.Civilian, 0), at, Quaternion.identity);
            e.gameObject.SetActive(true);
            e.enabled = ai;
            director.Register(e);
            e.Combatant.Health.Reset(5000); // não morre: a sala não limpa e a conta fica fácil
            return e;
        }

        static void Remove(params EnemyBrain[] enemies)
        {
            foreach (var e in enemies) if (e != null) Object.Destroy(e.gameObject);
        }

        static int Lost(EnemyBrain e) => 5000 - e.Combatant.Health.Current;

        static IEnumerable<float> Wait(float seconds)
        {
            float end = Time.unscaledTime + seconds;
            while (Time.unscaledTime < end) yield return 0f;
        }

        // ================================================================== Fumaça

        public static void SmokeTest()
        {
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-4-3d-" + Guid.NewGuid().ToString("N"));
            bool inGame = false, done = false;
            float start = -1f, since = 0f;
            IEnumerator script = null;

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Etapa4_3d", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > 240f) { errors.Add("Tempo esgotado"); Finish(errors); return; }
                var menu = Object.FindAnyObjectByType<MainMenu>();
                if (!inGame)
                {
                    if (menu == null || frame < 3) return;
                    TestStart.Activate(TestStartMode.Fusions, folder);
                    AudioListener.volume = 0f;
                    menu.StartTestIfPending();
                    inGame = true;
                    since = now;
                    return;
                }
                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                var screen = Object.FindAnyObjectByType<UpgradeScreen>();
                var loader = Object.FindAnyObjectByType<RoomLoader>();
                if (director == null || player == null || screen == null || loader == null || now - since < 1f) return;
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (memory != null && memory.IsShowing) memory.Skip();
                if (script == null) script = Script(player, screen, loader, director, errors).GetEnumerator();
                try { if (!script.MoveNext()) Finish(errors); }
                catch (Exception e) { errors.Add("Exceção: " + e); Finish(errors); }
            }, null);

            void Finish(List<string> errors)
            {
                if (done) return;
                done = true;
                Debug.Log("[Etapa4_3d] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa4_3d] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }

        static IEnumerable<object> Script(PlayerController player, UpgradeScreen screen, RoomLoader loader, RoomDirector director, List<string> errors)
        {
            var catalog = (UpgradeCatalog)CatalogField.GetValue(screen);
            if (catalog.fusions.Length != 8) errors.Add("Catálogo com " + catalog.fusions.Length + " fusões");

            // ---- 1) O atalho dá as 16 melhorias; cada oferta traz uma fusão nova, dourada; as 8 são pegas.
            if (!screen.IsShowing) { yield return null; yield return null; }
            if (!screen.IsShowing) { errors.Add("O atalho fusoes não abriu a primeira oferta"); yield break; }
            int needs = catalog.fusions.SelectMany(f => f.requires).Distinct().Count(n => RunState.Upgrades.LevelOf(n) == 1);
            if (needs != 16) errors.Add("O atalho devia dar as 16 melhorias que liberam as fusões, deu " + needs);
            var taken = new List<FusionEffect>();
            for (int offer = 1; offer <= 8; offer++)
            {
                if (!screen.IsShowing) { errors.Add("Oferta " + offer + " não abriu"); yield break; }
                int at = -1;
                for (int i = 0; i < screen.Cards.Count; i++) if (screen.Cards[i].IsFusion) at = i;
                if (at < 0) { errors.Add("Oferta " + offer + " sem fusão (garantida)"); yield break; }
                var fusion = screen.Cards[at].data;
                if (taken.Contains(fusion.fusionEffect)) errors.Add("A fusão " + fusion.displayName + " veio de novo na oferta " + offer);
                if (screen.Cards.Count(c => c.IsFusion) != 1) errors.Add("Mais de uma fusão na oferta " + offer);
                if (screen.IsDilemma) errors.Add("Oferta com fusão não pode ser dilema");
                var model = screen.Models[at];
                if (model.tier != CardTier.Fusion || model.tierLabel != "FUSÃO" || model.description.Length == 0 || model.fusionNote.Length == 0)
                    errors.Add("Carta da fusão " + fusion.displayName + " mal escrita: " + model.tier + " / " + model.tierLabel);
                Debug.Log("[Etapa4_3d] Oferta " + offer + ": " + string.Join(" | ", screen.Models.Select(m => m.tierLabel + " " + m.name)));
                screen.Choose(at);
                taken.Add(fusion.fusionEffect);
                yield return null;
            }
            foreach (FusionEffect effect in Enum.GetValues(typeof(FusionEffect)))
                if (effect != FusionEffect.None && !player.Fusions.Has(effect)) errors.Add("Fusão " + effect + " não ficou ativa no jogador");
            if (RunState.OfferedFusions.Count != 8) errors.Add("Fusões oferecidas: " + RunState.OfferedFusions.Count);
            yield return null;
            while (screen.IsShowing) { screen.Choose(0); yield return null; } // o resto do atalho (comuns)
            if (RunState.Upgrades.Count(u => u.isFusion) != 8) errors.Add("A tentativa tem " + RunState.Upgrades.Count(u => u.isFusion) + " fusões");
            // nunca repete
            screen.Open();
            if (screen.IsShowing && screen.Cards.Any(c => c.IsFusion)) errors.Add("Fusão já pega voltou à oferta");
            if (screen.IsShowing) screen.Choose(0);

            // ---- 2) HUD: um quadro por melhoria, os das fusões dourados.
            yield return null; yield return null;
            var hud = Object.FindAnyObjectByType<CombatHud>();
            int stacks = HudText.Stack(RunState.Upgrades).Count;
            int tiles = ((System.Collections.IList)TilesField.GetValue(hud)).Count;
            if (tiles != stacks) errors.Add("A HUD mostra " + tiles + " quadros para " + stacks + " melhorias");
            foreach (var f in catalog.fusions)
                if (UpgradeIcons.For(f) == null) errors.Add("Sem ícone para " + f.displayName);

            // ---- 3) Efeitos, um por vez.
            var input = Object.FindAnyObjectByType<PlayerInputReader>();
            typeof(PlayerInputReader).GetProperty("AimingWithPointer").SetValue(input, false, null);
            player.Combatant.Health.Reset(400);
            var spot = player.transform.position;
            Vector3 ahead = Vector3.forward;
            Face(player, ahead);
            UpgradeData F(FusionEffect e) => catalog.fusions.First(f => f.fusionEffect == e);
            int baseDamage = player.BaseTuning.attack.damage;
            var tuning = F(FusionEffect.Corrida).fusionTuning;

            void Press(FieldInfo field) => field.SetValue(input, Time.time);
            bool Busy() => ((ActionTimeline)AttackLine.GetValue(player)).IsRunning;

            // Corrida: golpe normal = dano; depois de esquivar = +50%, uma vez só.
            SetUpgrades(player, F(FusionEffect.Corrida));
            Teleport(player, spot); Face(player, ahead);
            var d = Dummy(loader, director, spot + ahead * 1.2f, false);
            yield return null;
            Press(AttackPressed);
            foreach (var w in Wait(0.7f)) yield return w;
            int hit0 = Lost(d);
            if (hit0 != baseDamage) errors.Add("Corrida: golpe normal causou " + hit0 + ", devia ser " + baseDamage);
            Press(DodgePressed);
            foreach (var w in Wait(0.45f)) yield return w;
            Teleport(player, spot); Face(player, ahead);
            if (!player.Fusions.StrikeArmed) errors.Add("Corrida: não ficou armada depois da esquiva");
            Press(AttackPressed);
            foreach (var w in Wait(0.7f)) yield return w;
            int hit1 = Lost(d) - hit0;
            int want = Mathf.RoundToInt(baseDamage * (1f + tuning.corridaBonus));
            if (hit1 != want) errors.Add("Corrida: golpe depois da esquiva causou " + hit1 + ", devia ser " + want);
            Press(AttackPressed);
            foreach (var w in Wait(0.7f)) yield return w;
            int hit2 = Lost(d) - hit0 - hit1;
            if (hit2 != baseDamage) errors.Add("Corrida: o bônus não se gastou (" + hit2 + ")");
            Remove(d);

            // Eco: o segundo corte sai com a fração do dano, no mesmo alvo.
            SetUpgrades(player, F(FusionEffect.Eco));
            Teleport(player, spot); Face(player, ahead);
            d = Dummy(loader, director, spot + ahead * 1.2f, false);
            yield return null;
            Press(AttackPressed);
            foreach (var w in Wait(0.9f)) yield return w;
            int echo = Mathf.Max(1, Mathf.RoundToInt(baseDamage * tuning.ecoFraction));
            if (Lost(d) != baseDamage + echo) errors.Add("Eco: dano total " + Lost(d) + ", devia ser " + (baseDamage + echo));
            Remove(d);

            // Lâmina fantasma: a esquiva corta quem ela atravessa, uma vez por esquiva.
            SetUpgrades(player, F(FusionEffect.LaminaFantasma));
            Teleport(player, spot); Face(player, ahead);
            d = Dummy(loader, director, spot + ahead * 1.3f, false);
            yield return null;
            Press(DodgePressed);
            foreach (var w in Wait(0.5f)) yield return w;
            if (Lost(d) != tuning.fantasmaDamage) errors.Add("Lâmina fantasma: causou " + Lost(d) + ", devia ser " + tuning.fantasmaDamage);
            Remove(d);

            // Armadura: depois de levar um golpe, cura.
            SetUpgrades(player, F(FusionEffect.Armadura));
            Teleport(player, spot);
            player.Combatant.Health.SetCurrent(80);
            foreach (var w in Wait(0.3f)) yield return w;
            player.Combatant.ReceiveHit(new HitInfo(Team.Enemy, 30, Vector3.back, 0f, "fumaça"));
            int expectHeal = 80 - 30 + tuning.armaduraHeal;
            if (player.Combatant.Health.Current != expectHeal) errors.Add("Armadura: vida " + player.Combatant.Health.Current + ", devia ser " + expectHeal);
            foreach (var w in Wait(0.5f)) yield return w;

            // Revide: ao levar golpe, a onda fere quem está em volta (no quadro seguinte).
            SetUpgrades(player, F(FusionEffect.Revide));
            Teleport(player, spot); Face(player, ahead);
            d = Dummy(loader, director, spot + ahead * 2f, false);
            yield return null;
            player.Combatant.Health.Reset(400);
            player.Combatant.ReceiveHit(new HitInfo(Team.Enemy, 10, Vector3.back, 0f, "fumaça"));
            foreach (var w in Wait(0.3f)) yield return w;
            if (Lost(d) != tuning.revideDamage) errors.Add("Revide: causou " + Lost(d) + ", devia ser " + tuning.revideDamage);
            Remove(d);
            foreach (var w in Wait(0.6f)) yield return w;

            // Ceifa: acertar 2 inimigos de uma vez recarrega a esquiva na hora.
            SetUpgrades(player, F(FusionEffect.Ceifa));
            Teleport(player, spot); Face(player, ahead);
            var d1 = Dummy(loader, director, spot + ahead * 1.2f + Vector3.left * 0.5f, false);
            var d2 = Dummy(loader, director, spot + ahead * 1.2f + Vector3.right * 0.5f, false);
            yield return null;
            Press(DodgePressed);
            foreach (var w in Wait(0.3f)) yield return w;
            Teleport(player, spot); Face(player, ahead);
            float readyBefore = player.DodgeReadiness;
            if (readyBefore >= 0.95f) errors.Add("Ceifa: a esquiva devia estar recarregando (" + readyBefore + ")");
            Press(AttackPressed);
            float readyAtHit = 0f;
            for (float end = Time.unscaledTime + 0.5f; Time.unscaledTime < end;)
            {
                if (Lost(d1) > 0 && Lost(d2) > 0) { readyAtHit = player.DodgeReadiness; break; }
                yield return null;
            }
            if (Lost(d1) == 0 || Lost(d2) == 0) errors.Add("Ceifa: o golpe não acertou os dois");
            else if (readyAtHit < 0.999f) errors.Add("Ceifa: a esquiva não recarregou ao acertar dois (" + readyAtHit + ")");
            Remove(d1, d2);
            foreach (var w in Wait(0.9f)) yield return w;

            // Combo: golpe que acerta termina antes do que o que erra.
            SetUpgrades(player, F(FusionEffect.Combo));
            Teleport(player, spot); Face(player, ahead);
            d = Dummy(loader, director, spot + ahead * 1.2f, false);
            yield return null;
            float t0 = Time.time; // tempo do jogo: a pausa de impacto do golpe que acerta não entra na conta
            Press(AttackPressed);
            yield return null;
            while (Busy() && Time.time - t0 < 2f) yield return null;
            float hitTime = Time.time - t0;
            Remove(d);
            foreach (var w in Wait(0.5f)) yield return w;
            Teleport(player, spot + Vector3.back * 0f); Face(player, -ahead); // virado para o lado vazio: erra
            t0 = Time.time;
            Press(AttackPressed);
            yield return null;
            while (Busy() && Time.time - t0 < 2f) yield return null;
            float missTime = Time.time - t0;
            float recovery = player.BaseTuning.attack.timing.recovery;
            if (!(hitTime < missTime - recovery * 0.4f)) errors.Add("Combo: o golpe que acertou durou " + hitTime.ToString("0.00") + " s e o que errou " + missTime.ToString("0.00") + " s");
            Face(player, ahead);

            // Aríete: o inimigo empurrado contra a parede leva dano extra; longe da parede, não.
            SetUpgrades(player, F(FusionEffect.Ariete));
            if (NavMesh.FindClosestEdge(spot, out var edge, NavMesh.AllAreas))
            {
                Vector3 inward = spot - edge.position; inward.y = 0f;
                inward = inward.sqrMagnitude < 0.0001f ? -edge.normal : inward.normalized;
                var enemyAt = edge.position + inward * 0.35f;
                var playerAt = edge.position + inward * 1.6f;
                if (NavMesh.SamplePosition(enemyAt, out var eh, 0.25f, NavMesh.AllAreas) && NavMesh.SamplePosition(playerAt, out var ph, 0.3f, NavMesh.AllAreas))
                {
                    // A sequência inteira: os dois primeiros socos empurram pouco e é o último que joga o inimigo na parede.
                    // O inimigo anda sozinho; até 3 tentativas com ele ainda colado na parede.
                    int last = player.Weapon.strikes.Length - 1;
                    int sequence = player.Weapon.strikes.Sum(k => k.attack.damage);
                    int best = 0;
                    for (int attempt = 0; attempt < 3 && best < sequence + tuning.arieteDamage; attempt++)
                    {
                        Teleport(player, ph.position);
                        Face(player, -inward);
                        var wall = Dummy(loader, director, eh.position, true);
                        yield return null; yield return null;
                        bool closing = false;
                        for (float end = Time.unscaledTime + 2f; Time.unscaledTime < end; )
                        {
                            closing |= Busy() && player.Strike == last;
                            if (!closing) Press(AttackPressed);
                            yield return null;
                        }
                        best = Mathf.Max(best, Lost(wall));
                        Remove(wall);
                        foreach (var w in Wait(0.4f)) yield return w;
                    }
                    Debug.Log("[Etapa4_3d] Aríete: melhor dano na parede " + best + " (sequência " + sequence + " + batida " + tuning.arieteDamage + ")");
                    if (best < sequence + tuning.arieteDamage) errors.Add("Aríete: inimigo empurrado contra a parede perdeu " + best + ", devia perder ao menos " + (sequence + tuning.arieteDamage));
                }
                else Debug.Log("[Etapa4_3d] Aríete: sem ponto na malha junto à parede; efeito coberto só pelo evento");
            }
            else Debug.Log("[Etapa4_3d] Aríete: sem borda de malha por perto");

            RunState.Abandon();
        }
    }
}
