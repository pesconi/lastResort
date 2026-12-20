using System.Collections.Generic;
using System.Linq;
using LastResort.Core;
using LastResort.Data;
using LastResort.Hud;
using LastResort.Room;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LastResort.Tests
{
    /// <summary>Tela de escolha refinada (fatia 4.3e): posições sem sobreposição, textos e barras das cartas, animação e ícones.</summary>
    public sealed class ChoiceScreenTests
    {
        static readonly Vector2Int[] Screens =
            { new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1440), new Vector2Int(2560, 1080), new Vector2Int(3440, 1440) };

        readonly List<Object> created = new List<Object>();
        List<UpgradeData> all;
        PlayerTuning baseTuning;
        UpgradeRules rules;

        [SetUp]
        public void Setup()
        {
            all = UpgradeCatalogDefaults.Build();
            created.AddRange(all);
            baseTuning = AssetDatabase.LoadAssetAtPath<PlayerTuning>("Assets/_Project/Dados/AjustesJogador.asset");
            rules = UpgradeRules.CreateDefault();
            created.Add(rules);
            RunState.ResetForTests();
        }

        [TearDown]
        public void Clean()
        {
            foreach (var o in created) if (o != null) Object.DestroyImmediate(o);
            created.Clear();
            RunState.ResetForTests();
        }

        UpgradeData Get(string file) => all.First(u => u.name == file);

        ChoiceCardModel Model(UpgradePick pick, params UpgradePick[] taken) => ChoiceCardModel.Build(baseTuning, taken, pick, rules);

        static Rect Shrink(Rect r) => new Rect(r.x + 0.02f, r.y + 0.02f, r.width - 0.04f, r.height - 0.04f);

        static bool Inside(Rect inner, Rect outer) =>
            inner.xMin >= outer.xMin - 0.01f && inner.yMin >= outer.yMin - 0.01f && inner.xMax <= outer.xMax + 0.01f && inner.yMax <= outer.yMax + 0.01f;

        // ---------------------------------------------------------------- posições

        [Test]
        public void TheCardsAndTheirPartsFitWithoutOverlapInEverySize()
        {
            foreach (var screen in Screens)
                foreach (int count in new[] { 1, 2, 3 })
                {
                    var canvas = HudLayout.CanvasSize(screen.x, screen.y);
                    var layout = HudLayout.UpgradeChoice(canvas, count);
                    string where = screen.x + "x" + screen.y + " (" + count + "): ";
                    var hud = new List<(string, Rect)>
                    {
                        ("vida", HudLayout.Health(canvas)), ("arma", HudLayout.Weapon(canvas)), ("setor", HudLayout.Sector(canvas)),
                        ("chefao", HudLayout.Boss(canvas)), ("aviso", HudLayout.Banner(canvas)), ("apoio", HudLayout.SubBanner(canvas)),
                        ("voz", HudLayout.Voice(canvas)), ("melhorias", HudLayout.Upgrades(canvas)),
                    };
                    var pieces = new List<(string, Rect)> { ("titulo", layout.title), ("dica", layout.hint) };
                    for (int i = 0; i < count; i++)
                    {
                        // A carta selecionada sobe e ganha cantos de mira: a área maior que ela pode ocupar também não toca a HUD nem o título.
                        var reach = new Rect(layout.cards[i].x - 10f, layout.cards[i].y - 26f, layout.cards[i].width + 20f, layout.cards[i].height + 36f);
                        pieces.Add(("carta " + i + " com mira", reach));
                    }
                    foreach (var (name, rect) in pieces)
                    {
                        Assert.IsTrue(rect.xMin >= 0 && rect.yMin >= 0 && rect.xMax <= canvas.x + 0.01f && rect.yMax <= canvas.y + 0.01f, where + name + " saiu da tela");
                        foreach (var (hudName, area) in hud) Assert.IsFalse(rect.Overlaps(area), where + name + " cobre " + hudName);
                    }
                    Assert.IsFalse(layout.Eyebrow.Overlaps(layout.Heading), where + "sobretítulo e título se sobrepõem");
                    Assert.IsTrue(Inside(layout.Heading, layout.title) && Inside(layout.Eyebrow, layout.title), where + "título fora do bloco");
                    Assert.Less(layout.Heading.yMax + 26f, layout.cards[0].y, where + "o título encosta na carta que sobe");
                    for (int i = 1; i < count; i++) Assert.IsFalse(layout.cards[i - 1].Overlaps(layout.cards[i]), where + "cartas se sobrepõem");
                    Assert.IsFalse(layout.cards[count - 1].Overlaps(layout.hint), where + "a carta cobre a ajuda");
                }
        }

        [Test]
        public void EveryPartInsideACardStaysInsideAndNeverOverlaps()
        {
            var size = new Vector2(HudLayout.CardMaxWidth, 476f);
            foreach (int rows in new[] { 0, 1, 2, 3 })
                foreach (bool pact in new[] { false, true })
                    foreach (bool preview in new[] { false, true })
                    {
                        if (pact && preview) continue; // pacto não tem prévia de próximo nível
                        int sections = pact && rows >= 2 ? 2 : 0;
                        var before = sections == 2 ? new[] { 0, rows >= 3 ? 2 : 1 } : null;
                        var parts = HudLayout.ChoiceCard(size, rows, sections, before, preview);
                        var card = new Rect(Vector2.zero, size);
                        string where = rows + " linhas, pacto " + pact + ", prévia " + preview + ": ";
                        var fixedParts = new[] { parts.header, parts.glow, parts.name, parts.level, parts.description, parts.key };
                        foreach (var p in fixedParts) Assert.IsTrue(Inside(p, card), where + "peça fora da carta " + p);
                        Assert.IsFalse(parts.glow.Overlaps(parts.name) || parts.name.Overlaps(parts.level) || parts.level.Overlaps(parts.description), where + "ícone, nome, nível e descrição");
                        var stack = new List<Rect>();
                        stack.AddRange(parts.rows);
                        stack.AddRange(parts.sections);
                        foreach (var r in stack)
                        {
                            Assert.IsTrue(Inside(r, card), where + "linha fora da carta");
                            Assert.IsFalse(r.Overlaps(parts.description), where + "linha cobre a descrição");
                            Assert.IsFalse(r.Overlaps(parts.key), where + "linha cobre a tecla");
                            if (preview) Assert.IsFalse(r.Overlaps(parts.preview), where + "linha cobre a prévia");
                        }
                        for (int i = 0; i < stack.Count; i++)
                            for (int j = i + 1; j < stack.Count; j++) Assert.IsFalse(Shrink(stack[i]).Overlaps(Shrink(stack[j])), where + "linhas se sobrepõem");
                        if (preview) Assert.IsFalse(parts.preview.Overlaps(parts.key), where + "prévia e tecla");
                        Assert.GreaterOrEqual(parts.rowHeight, HudLayout.RowMin);
                    }
        }

        [Test]
        public void TheBodyShopFitsAboveTheVoiceCaptionInEverySize()
        {
            foreach (var screen in Screens)
            {
                var canvas = HudLayout.CanvasSize(screen.x, screen.y);
                var layout = HudLayout.BodyShop(canvas, 10);
                string where = screen.x + "x" + screen.y + ": ";
                var all = new List<(string, Rect)> { ("titulo", layout.title), ("lista", layout.list), ("detalhe", layout.detail), ("mensagem", layout.message), ("ajuda", layout.hint) };
                foreach (var (name, rect) in all)
                {
                    Assert.IsTrue(rect.xMin >= 0 && rect.yMin >= 0 && rect.xMax <= canvas.x + 0.01f && rect.yMax <= canvas.y + 0.01f, where + name + " saiu da tela");
                    Assert.IsFalse(rect.Overlaps(HudLayout.Voice(canvas)), where + name + " cobre a legenda da Voz");
                }
                Assert.IsFalse(layout.list.Overlaps(layout.detail), where + "lista e detalhe");
                Assert.IsFalse(layout.message.Overlaps(layout.list) || layout.message.Overlaps(layout.hint), where + "mensagem");
                Assert.IsFalse(layout.title.Overlaps(layout.list), where + "título e lista");
                Assert.AreEqual(10, layout.rows.Length);
                for (int i = 0; i < layout.rows.Length; i++)
                {
                    Assert.IsTrue(Inside(layout.rows[i], layout.list), where + "linha fora da lista");
                    if (i > 0) Assert.IsFalse(Shrink(layout.rows[i - 1]).Overlaps(Shrink(layout.rows[i])));
                }
                foreach (int rows in new[] { 0, 1, 2, 3 })
                {
                    var parts = HudLayout.ShopDetail(layout.detail.size, rows);
                    var box = new Rect(Vector2.zero, layout.detail.size);
                    var list = new List<Rect> { parts.icon, parts.name, parts.level, parts.description, parts.buy };
                    list.AddRange(parts.rows);
                    foreach (var r in list) Assert.IsTrue(Inside(r, box), where + "peça do detalhe fora");
                    foreach (var r in parts.rows) Assert.IsFalse(r.Overlaps(parts.buy) || r.Overlaps(parts.description), where + "linha do detalhe cobre outra peça");
                    Assert.IsFalse(parts.name.Overlaps(parts.level) || parts.icon.Overlaps(parts.name));
                }
            }
        }

        // ---------------------------------------------------------------- textos, níveis e barras

        [Test]
        public void ACommonCardWritesItsLabelLevelNumbersAndBars()
        {
            var model = Model(new UpgradePick(Get("LaminaAfiada"), 1));
            Assert.AreEqual(CardTier.Common, model.tier);
            Assert.AreEqual("COMUM", model.tierLabel);
            Assert.AreEqual(3, model.squares);
            Assert.AreEqual(ChoiceCardModel.Square.Gained, model.SquareAt(0), "o nível que se ganha tem contorno branco");
            Assert.AreEqual(ChoiceCardModel.Square.Empty, model.SquareAt(1));
            Assert.AreEqual("Nível I", model.levelLine);
            Assert.AreEqual("", model.noLevelText);
            Assert.AreEqual("Lâmina afiada", model.name);
            Assert.IsNotEmpty(model.description);
            Assert.AreEqual(1, model.rows.Count);
            var row = model.rows[0];
            Assert.IsTrue(row.Better);
            Assert.AreEqual("", row.section, "a carta comum não tem GANHO/CUSTO");
            Assert.Less(row.beforeFill, row.afterFill, "a barra cresce no ganho");
            Assert.LessOrEqual(row.afterFill, 1f);
            Assert.AreEqual(row.line.after, row.Shown(1f));
            Assert.AreEqual(row.line.before, row.Shown(0f));
            StringAssert.StartsWith("Nível II: ", model.preview, "prévia do próximo nível");
        }

        [Test]
        public void ARareCardAtLevelTwoShowsTheRarityAndTheLevelStep()
        {
            var blade = Get("LaminaAfiada");
            var owned = new UpgradePick(blade, 1);
            var model = Model(new UpgradePick(blade, 2, UpgradeQuality.Rare, 1.5f), owned);
            Assert.AreEqual(CardTier.Rare, model.tier);
            Assert.AreEqual("RARA  +50%", model.tierLabel);
            Assert.AreEqual("Nível I → II", model.levelLine);
            Assert.AreEqual(ChoiceCardModel.Square.Owned, model.SquareAt(0));
            Assert.AreEqual(ChoiceCardModel.Square.Gained, model.SquareAt(1));
            Assert.AreEqual(ChoiceCardModel.Square.Empty, model.SquareAt(2));
            StringAssert.StartsWith("Nível III: ", model.preview);
            // O antes é o dano de agora, com o nível I já pego.
            Assert.AreEqual(UpgradeInfo.Describe(baseTuning, new[] { owned }, new UpgradePick(blade, 2, UpgradeQuality.Rare, 1.5f))[0].before, model.rows[0].line.before);
        }

        [Test]
        public void AMaxLevelCardHasNoPreviewAndAWeakCardIsLabelledWeak()
        {
            var blade = Get("LaminaAfiada");
            var taken = new[] { new UpgradePick(blade, 1), new UpgradePick(blade, 2) };
            var model = Model(new UpgradePick(blade, 3, UpgradeQuality.Weak, 0.7f), taken);
            Assert.AreEqual("", model.preview, "no nível III não há próximo");
            Assert.AreEqual("FRACA  −30%", model.tierLabel);
            Assert.AreEqual(CardTier.Common, model.tier, "a fraca usa a faixa comum, com o rótulo escrito");
            Assert.AreEqual(ChoiceCardModel.Square.Gained, model.SquareAt(2));
        }

        [Test]
        public void APactHasNoLevelAndSplitsGainAndCost()
        {
            foreach (var pact in all.Where(u => u.isPact))
            {
                var model = Model(new UpgradePick(pact, 1));
                string who = pact.name + ": ";
                Assert.AreEqual(CardTier.Pact, model.tier, who);
                Assert.AreEqual("PACTO", model.tierLabel, who);
                Assert.AreEqual("SEM NÍVEL", model.noLevelText, who);
                Assert.AreEqual(0, model.squares, who);
                Assert.AreEqual("Vale até o fim da tentativa", model.levelLine, who);
                Assert.AreEqual("", model.preview, who);
                Assert.IsTrue(model.rows.Any(r => r.Better) && model.rows.Any(r => !r.Better), who + "um pacto tem ganho e custo");
                Assert.AreEqual("GANHO", model.rows[0].section, who);
                Assert.AreEqual(1, model.rows.Count(r => r.section == "GANHO"), who);
                Assert.AreEqual(1, model.rows.Count(r => r.section == "CUSTO"), who);
                int firstCost = model.rows.FindIndex(r => !r.Better);
                Assert.AreEqual("CUSTO", model.rows[firstCost].section, who);
                Assert.IsTrue(model.rows.Take(firstCost).All(r => r.Better) && model.rows.Skip(firstCost).All(r => !r.Better), who + "ganhos antes dos custos");
            }
        }

        [Test]
        public void EveryOfferedCardOfAnOfferWritesTheSameNumbersAsTheOldDescription()
        {
            // A apresentação não muda número nenhum: o modelo lê as mesmas linhas de UpgradeInfo.
            var taken = new List<UpgradePick>();
            for (int round = 0; round < 8; round++)
            {
                var offer = UpgradeOffers.Plan(all, taken, baseTuning, rules, 3, round + 1, false, new System.Random(40 + round));
                foreach (var card in offer.cards)
                {
                    var model = ChoiceCardModel.Build(baseTuning, taken, card, rules);
                    var lines = UpgradeInfo.Describe(baseTuning, taken, card);
                    Assert.AreEqual(lines.Count, model.rows.Count, card.data.name);
                    foreach (var line in lines) Assert.IsTrue(model.rows.Any(r => r.line.label == line.label && r.line.before == line.before && r.line.after == line.after), card.data.name + ": " + line);
                    Assert.IsNotEmpty(model.tierLabel);
                    Assert.IsNotEmpty(model.name);
                }
                if (offer.cards.Count > 0) taken.Add(offer.cards[0]);
            }
        }

        [Test]
        public void GoldIsReadyAsDataForFusionsButNoCardUsesIt()
        {
            var gold = ChoiceStyles.Of(CardTier.Fusion);
            Assert.AreEqual("FUSÃO", gold.name);
            Assert.Greater(gold.edge.r, gold.edge.b, "dourado");
            foreach (var u in all)
                for (int level = 1; level <= u.MaxLevel(3); level++)
                    Assert.AreNotEqual(CardTier.Fusion, ChoiceStyles.TierOf(new UpgradePick(u, level)), u.name);
            Assert.AreEqual(CardTier.Pact, ChoiceStyles.TierOf(new UpgradePick(all.First(u => u.isPact), 1)));
            Assert.AreEqual(CardTier.Rare, ChoiceStyles.TierOf(new UpgradePick(Get("Calo"), 1, UpgradeQuality.Rare, 1.5f)));
            // Raridades distintas por cor (e sempre com rótulo): comum azul-acinzentado, rara ciano, pacto vermelho.
            Assert.AreNotEqual(ChoiceStyles.Common.edge, ChoiceStyles.Rare.edge);
            Assert.Greater(ChoiceStyles.Pact.edge.r, ChoiceStyles.Pact.edge.b);
            Assert.Greater(ChoiceStyles.Rare.edge.b, ChoiceStyles.Rare.edge.r);
        }

        [Test]
        public void TheDilemmaHintAndTitleAreWrittenOut()
        {
            Assert.AreEqual("Dilema: toda carta tem um custo", ChoiceHint.Title(true));
            Assert.AreEqual("Escolha uma melhoria", ChoiceHint.Title(false));
            Assert.AreEqual("SALA LIMPA", ChoiceHint.Eyebrow());
            StringAssert.Contains("Não dá para pular", ChoiceHint.Plain(3, true));
            StringAssert.DoesNotContain("pular", ChoiceHint.Plain(3, false));
            var keys = ChoiceHint.Pieces(3, false).Where(p => p.key).Select(p => p.text).ToList();
            CollectionAssert.IsSubsetOf(new[] { "1", "2", "3", "ENTER" }, keys);
            StringAssert.Contains("controle", ChoiceHint.Plain(3, false));
        }

        // ---------------------------------------------------------------- animação

        [Test]
        public void TheAnimationEntersCardsInOrderAndEnds()
        {
            Assert.AreEqual(0f, ChoiceMotion.Entry(0f, 0), 0.001f);
            Assert.Less(ChoiceMotion.Entry(0.2f, 2), ChoiceMotion.Entry(0.2f, 0), "a carta de trás entra depois");
            for (int i = 0; i < 3; i++) Assert.AreEqual(1f, ChoiceMotion.Entry(ChoiceMotion.EntryEnd(i), i), 0.001f);
            float total = ChoiceMotion.TotalDuration(3);
            Assert.Less(total, 2f, "a entrada não pode se arrastar");
            Assert.IsFalse(ChoiceMotion.Finished(total - 0.05f, 3));
            Assert.IsTrue(ChoiceMotion.Finished(total, 3));
            for (int i = 0; i < 3; i++) Assert.AreEqual(1f, ChoiceMotion.Spin(total, i), 0.001f);
            // Subir de nível não depende de tempo escalado: as funções só leem segundos reais.
            Assert.AreEqual(0f, ChoiceMotion.SpinFrom(0f), 0.001f);
            Assert.AreEqual(1f, ChoiceMotion.SpinFrom(ChoiceMotion.SpinDuration), 0.001f);
        }

        [Test]
        public void TheNumberSpinsFromTheOldValueToTheNewOneAndEndsExactly()
        {
            var model = Model(new UpgradePick(Get("LaminaAfiada"), 1));
            var row = model.rows[0];
            Assert.AreEqual(row.line.before, row.Shown(0f));
            string middle = row.Shown(0.5f);
            Assert.AreNotEqual(row.line.before, middle);
            Assert.AreNotEqual(row.line.after, middle);
            Assert.AreEqual(row.line.after, row.Shown(1f));
            Assert.AreEqual(row.line.after, row.Shown(2f));
            Assert.AreEqual(5f, ChoiceMotion.SpinValue(0f, 10f, 0.5f), 0.001f);
            Assert.AreEqual(10f, ChoiceMotion.SpinValue(0f, 10f, 1f));
        }

        [Test]
        public void TheLiftMovesWithRealTimeAndSettles()
        {
            float lift = 0f;
            for (int i = 0; i < 60; i++) lift = ChoiceMotion.Lift(lift, true, 1f / 60f);
            Assert.AreEqual(1f, lift, 0.001f);
            for (int i = 0; i < 60; i++) lift = ChoiceMotion.Lift(lift, false, 1f / 60f);
            Assert.AreEqual(0f, lift, 0.001f);
        }

        // ---------------------------------------------------------------- ícones

        [Test]
        public void EveryIconIsAThinLineHexagonWithAGlyph()
        {
            foreach (UpgradeStat stat in System.Enum.GetValues(typeof(UpgradeStat)))
            {
                var tex = UpgradeIcons.For(stat);
                Assert.AreEqual(128, tex.width, stat.ToString());
                Assert.Greater(UpgradeIcons.StrongPixels(tex), 350, stat + ": o desenho saiu vazio");
                Assert.Less(UpgradeIcons.StrongPixels(tex), 3500, stat + ": o desenho virou mancha (a linha tem que ser fina)");
                // O centro do hexágono não é um bloco cheio: a linha é fina.
                Assert.Less(tex.GetPixel(64, 64).a, 1f + 0.001f);
            }
        }
    }
}
