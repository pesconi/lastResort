using System.Collections.Generic;
using System.IO;
using LastResort.Core;
using LastResort.Player;
using LastResort.Room;
using NUnit.Framework;

namespace LastResort.Tests
{
    /// <summary>Controles remapeáveis (fatia 3.6b): arquivo tolerante, padrões intactos, troca e conflito.</summary>
    public sealed class ControlsTests
    {
        string folder, path, previousOverride;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "LastResortTests_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            path = Path.Combine(folder, ControlsStore.FileName);
            previousOverride = Persistence.FolderOverride;
            Persistence.FolderOverride = folder;
            ControlScheme.ClearMemory();
        }

        [TearDown]
        public void TearDown()
        {
            ControlScheme.ClearMemory();
            Persistence.FolderOverride = previousOverride;
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        static ControlSlot Slot(string label, ControlDevice device) =>
            System.Array.Find(ControlScheme.Slots, s => s.Label == label && s.Device == device);

        [Test]
        public void Store_RoundTrip()
        {
            var list = new List<ControlOverride> { new ControlOverride { action = "Esquivar", index = 0, path = "<Keyboard>/q" } };
            Assert.IsTrue(ControlsStore.Save(path, list));
            var back = ControlsStore.Load(path, out var status);
            Assert.AreEqual(LoadStatus.Loaded, status);
            Assert.AreEqual(1, back.Count);
            Assert.AreEqual("Esquivar", back[0].action);
            Assert.AreEqual("<Keyboard>/q", back[0].path);
        }

        [Test]
        public void Store_MissingFile_IsDefault()
        {
            var back = ControlsStore.Load(path, out var status);
            Assert.AreEqual(LoadStatus.Missing, status);
            Assert.AreEqual(0, back.Count);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("não é json")]
        [TestCase("{ \"version\": 1, \"overrides\": [ {")]
        [TestCase("{ \"foo\": 1 }")]
        [TestCase("{ \"version\": 99, \"overrides\": [] }")]
        [TestCase("{ \"version\": 0, \"overrides\": [] }")]
        public void Store_Corrupted_FallsBackToDefaultAndKeepsCopy(string content)
        {
            File.WriteAllText(path, content);
            var back = ControlsStore.Load(path, out var status);
            Assert.AreEqual(LoadStatus.Corrupted, status);
            Assert.AreEqual(0, back.Count);
            Assert.IsTrue(File.Exists(path + ControlsStore.CorruptSuffix));
        }

        [Test]
        public void Store_DropsGarbageEntries()
        {
            string json = "{ \"version\": 1, \"overrides\": [ " +
                          "{\"action\":\"\",\"index\":0,\"path\":\"<Keyboard>/q\"}," +
                          "{\"action\":\"Atacar\",\"index\":-1,\"path\":\"<Keyboard>/q\"}," +
                          "{\"action\":\"Atacar\",\"index\":0,\"path\":\"lixo\"}," +
                          "{\"action\":\"Atacar\",\"index\":0,\"path\":\"<Keyboard>/e\"} ] }";
            var list = ControlsStore.Deserialize(json);
            Assert.AreEqual(1, list.Count);
            Assert.AreEqual("<Keyboard>/e", list[0].path);
        }

        [Test]
        public void Scheme_DefaultsMatchTheMapAndTheAcceptedControls()
        {
            using var map = ControlScheme.CreateMap();
            foreach (var slot in ControlScheme.Slots)
            {
                var action = map.FindAction(slot.Action);
                Assert.AreEqual(slot.DefaultPath, action.bindings[slot.Index].path, slot.Label);
                Assert.AreEqual(slot.DefaultPath, action.bindings[slot.Index].effectivePath, slot.Label);
            }
            Assert.AreEqual("<Keyboard>/w", ControlScheme.GetPath(Slot("Mover para cima", ControlDevice.KeyboardMouse)));
            Assert.AreEqual("<Keyboard>/space", ControlScheme.GetPath(Slot("Esquivar", ControlDevice.KeyboardMouse)));
            Assert.AreEqual("<Mouse>/rightButton", ControlScheme.GetPath(Slot("Esquivar (segunda opção)", ControlDevice.KeyboardMouse)));
            Assert.AreEqual("<Mouse>/leftButton", ControlScheme.GetPath(Slot("Atacar", ControlDevice.KeyboardMouse)));
        }

        [Test]
        public void Scheme_Assign_AppliesToNewMaps()
        {
            var dodge = Slot("Esquivar", ControlDevice.KeyboardMouse);
            Assert.IsNull(ControlScheme.Assign(dodge, "<Keyboard>/q"));
            using var map = ControlScheme.CreateMap();
            Assert.AreEqual("<Keyboard>/q", map.FindAction("Esquivar").bindings[dodge.Index].effectivePath);
            Assert.AreEqual("<Keyboard>/space", map.FindAction("Esquivar").bindings[dodge.Index].path);
        }

        [Test]
        public void Scheme_Assign_UsedKeySwapsWithTheOtherAction()
        {
            var up = Slot("Mover para cima", ControlDevice.KeyboardMouse);
            var down = Slot("Mover para baixo", ControlDevice.KeyboardMouse);
            var swapped = ControlScheme.Assign(up, "<Keyboard>/s");
            Assert.AreSame(down, swapped);
            Assert.AreEqual("<Keyboard>/s", ControlScheme.GetPath(up));
            Assert.AreEqual("<Keyboard>/w", ControlScheme.GetPath(down));
        }

        [Test]
        public void Scheme_Assign_SameKeyOnOtherDeviceIsNotAConflict()
        {
            // O mesmo caminho em teclado e em controle nunca coincide, mas um botão de controle não troca com o de teclado.
            var padAttack = Slot("Atacar", ControlDevice.Gamepad);
            Assert.IsNull(ControlScheme.Assign(padAttack, "<Gamepad>/buttonNorth"));
            Assert.AreEqual("<Mouse>/leftButton", ControlScheme.GetPath(Slot("Atacar", ControlDevice.KeyboardMouse)));
        }

        [Test]
        public void Scheme_AssignBackToDefault_DropsTheOverride()
        {
            var dodge = Slot("Esquivar", ControlDevice.KeyboardMouse);
            ControlScheme.Assign(dodge, "<Keyboard>/q");
            ControlScheme.Assign(dodge, "<Keyboard>/space");
            Assert.AreEqual(0, ControlScheme.Overrides.Count);
        }

        [Test]
        public void Scheme_SaveLoad_SurvivesReloadAndRestoreDeletesTheFile()
        {
            var attack = Slot("Atacar", ControlDevice.KeyboardMouse);
            ControlScheme.Assign(attack, "<Keyboard>/j");
            Assert.IsTrue(ControlScheme.Save());
            Assert.IsTrue(File.Exists(ControlScheme.FilePath));
            ControlScheme.ClearMemory();
            Assert.AreEqual("<Mouse>/leftButton", ControlScheme.GetPath(attack));
            ControlScheme.Load();
            Assert.AreEqual(LoadStatus.Loaded, ControlScheme.LastLoadStatus);
            Assert.AreEqual("<Keyboard>/j", ControlScheme.GetPath(attack));

            ControlScheme.RestoreDefaults();
            Assert.IsTrue(ControlScheme.Save());
            Assert.IsFalse(File.Exists(ControlScheme.FilePath));
            Assert.AreEqual("<Mouse>/leftButton", ControlScheme.GetPath(attack));
        }

        [Test]
        public void Scheme_Load_IgnoresUnknownActionsAndCorruptFile()
        {
            File.WriteAllText(path, "{ \"version\": 1, \"overrides\": [ {\"action\":\"Voar\",\"index\":0,\"path\":\"<Keyboard>/q\"} ] }");
            ControlScheme.Load();
            Assert.AreEqual(0, ControlScheme.Overrides.Count);

            File.WriteAllText(path, "}{ quebrado");
            ControlScheme.Load();
            Assert.AreEqual(LoadStatus.Corrupted, ControlScheme.LastLoadStatus);
            Assert.AreEqual(0, ControlScheme.Overrides.Count);
        }
    }
}
