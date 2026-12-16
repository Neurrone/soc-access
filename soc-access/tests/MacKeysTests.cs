using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Input;
using UnityEngine.InputSystem;

namespace SongsOfConquestAccess.Tests
{
    /// <summary>
    /// The one modifier rule a Mac adds (<see cref="MacKeys"/>): a Ctrl chord on an arrow key is
    /// Cmd there, because Mission Control owns Ctrl+arrows, and nothing else moves - Ctrl stays the
    /// physical Control key the game's own click and split handlers read. And the Command key is a
    /// modifier of its own in every match, so a chord the app menu takes never fires the bare key.
    /// The rule takes the platform as an argument here, so the tests say what a Mac hears without
    /// running on one.
    /// </summary>
    [TestClass]
    public class MacKeysTests
    {
        private bool _spelling;

        [TestInitialize]
        public void Setup()
        {
            _spelling = ChordNames.MacSpelling;
        }

        [TestCleanup]
        public void Cleanup()
        {
            ChordNames.MacSpelling = _spelling;
        }

        [TestMethod]
        public void OnlyACtrlChordOnAnArrowBecomesCmdAndOnlyOnAMac()
        {
            Assert.IsTrue(MacKeys.CtrlBecomesCmd(new KeyboardBinding(Key.LeftArrow, ctrl: true), mac: true));
            Assert.IsTrue(MacKeys.CtrlBecomesCmd(new KeyboardBinding(Key.UpArrow, ctrl: true, shift: true), mac: true));
            Assert.IsFalse(MacKeys.CtrlBecomesCmd(new KeyboardBinding(Key.LeftArrow, ctrl: true), mac: false));
            Assert.IsFalse(MacKeys.CtrlBecomesCmd(new KeyboardBinding(Key.Home, ctrl: true), mac: true));
            Assert.IsFalse(MacKeys.CtrlBecomesCmd(new KeyboardBinding(Key.Enter, ctrl: true), mac: true));
            Assert.IsFalse(MacKeys.CtrlBecomesCmd(new KeyboardBinding(Key.LeftArrow, shift: true), mac: true));
            // The table corners: Ctrl+Alt on an arrow is Cmd+Option, off VoiceOver's Ctrl+Option.
            KeyboardBinding corner = new KeyboardBinding(Key.LeftArrow, ctrl: true, alt: true);
            Assert.IsTrue(MacKeys.CtrlBecomesCmd(corner, mac: true));
            Assert.IsTrue(corner.Alt);
            // A chord that already names Cmd (captured with Command held) is what it says.
            Assert.IsFalse(MacKeys.CtrlBecomesCmd(new KeyboardBinding(Key.LeftArrow, ctrl: true, cmd: true), mac: true));
        }

        [TestMethod]
        public void ACapturedCmdChordKeepsCommandInItsIdentity()
        {
            KeyboardBinding plain = new KeyboardBinding(Key.Q);
            KeyboardBinding cmd = new KeyboardBinding(Key.Q, cmd: true);
            Assert.AreNotEqual(plain.Id, cmd.Id);
            Assert.IsTrue(cmd.CmdHere);
            Assert.IsFalse(plain.CmdHere);
            // The id of every chord without Command reads as it did before the flag existed.
            Assert.AreEqual("keyboard:Q:ctrl=False:shift=False:alt=False", plain.Id);
        }

        [TestMethod]
        public void TheCodecKeepsCommandOnlyWhereItIsSet()
        {
            string encoded = KeybindCodec.Encode(new SongsOfConquestAccess.Input.InputBinding[]
            {
                new KeyboardBinding(Key.Q),
                new KeyboardBinding(Key.LeftArrow, cmd: true),
            });
            Assert.AreEqual("Q,0,0,0,;LeftArrow,0,0,0,,1", encoded);

            var decoded = KeybindCodec.Decode(encoded);
            Assert.AreEqual(2, decoded.Count);
            Assert.IsFalse(decoded[0].Cmd);
            Assert.IsTrue(decoded[1].Cmd);
            Assert.AreEqual(Key.LeftArrow, decoded[1].Key);
        }

        [TestMethod]
        public void TheChordIsSpelledForThePlatform()
        {
            ChordNames.MacSpelling = true;
            Assert.AreEqual("Option+Enter", ChordNames.Of(new KeyboardBinding(Key.Enter, alt: true)));
            Assert.AreEqual("Cmd+Enter", ChordNames.Of(new KeyboardBinding(Key.Enter, cmd: true)));
            Assert.AreEqual("Ctrl+Enter", ChordNames.Of(new KeyboardBinding(Key.Enter, ctrl: true)));
            ChordNames.MacSpelling = false;
            Assert.AreEqual("Alt+Enter", ChordNames.Of(new KeyboardBinding(Key.Enter, alt: true)));
        }

        [TestMethod]
        public void AConflictChordCarriesCommand()
        {
            var chord = ModKeybindConflicts.ChordOf(new KeyboardBinding(Key.Q, cmd: true));
            Assert.IsTrue(chord.Cmd);
            Assert.IsTrue(chord.Equals(new ModKeybindConflicts.Chord(false, false, false, "q", true)));
            Assert.IsFalse(chord.Equals(new ModKeybindConflicts.Chord(false, false, false, "q")));
            // The game's display string names the same key by the platform's word for it.
            var parsed = ModKeybindConflicts.ParseGameDisplay("Left Command + Q");
            Assert.AreEqual(1, parsed.Count);
            Assert.IsTrue(parsed[0].Cmd);
            Assert.AreEqual("q", parsed[0].KeyToken);
        }
    }
}
