using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Input;
using SongsOfConquestAccess.Localization;

namespace SongsOfConquestAccess.Tests
{
    /// <summary>What the command list holds and in what order (<see cref="AvailableCommands"/>).</summary>
    [TestClass]
    public class AvailableCommandsTests
    {
        private static IReadOnlyList<AvailableCommands.Group> Collect(InputAction[] claimed, params InputAction[] global)
        {
            return AvailableCommands.Collect(claimed.Contains, global.Contains);
        }

        [TestMethod]
        public void ListsTheScreensOwnCommandsBeforeTheSharedOnes()
        {
            IReadOnlyList<AvailableCommands.Group> groups = Collect(
                new[]
                {
                    AccessibilityActions.UiNext,
                    AccessibilityActions.JumpToBookmarks[0],
                    AccessibilityActions.NextWielder,
                },
                AccessibilityActions.SummarizeResources,
                AccessibilityActions.ToggleMod);

            CollectionAssert.AreEqual(
                new[]
                {
                    ModStrings.Screens.AdventureMap,
                    ModStrings.Screens.Cursor,
                    ModStrings.Screens.General,
                    ModStrings.Screens.Bookmarks,
                },
                groups.Select(group => group.Caption).ToArray());
        }

        [TestMethod]
        public void PutsAGroupHeldOnlyByAGlobalCommandAfterTheCursor()
        {
            IReadOnlyList<AvailableCommands.Group> groups = Collect(
                new[] { AccessibilityActions.UiNext }, AccessibilityActions.SummarizeResources);

            Assert.AreEqual(ModStrings.Screens.Cursor, groups[0].Caption);
            Assert.AreEqual(ModStrings.Screens.AdventureMap, groups[1].Caption);
        }

        [TestMethod]
        public void LeavesOutACommandWhoseKeyAnEarlierOneTakes()
        {
            IReadOnlyList<AvailableCommands.Group> groups = Collect(
                new[] { AccessibilityActions.MapMoveNorth, AccessibilityActions.UiUp });

            Assert.AreEqual(1, groups.Count);
            Assert.AreSame(AccessibilityActions.MapMoveNorth, groups[0].Commands.Single().Action);
        }

        [TestMethod]
        public void GivesTheKeyThePlayerChose()
        {
            InputAction action = AccessibilityActions.NextWielder;
            InputBinding chosen = AccessibilityActions.ToggleMod.Defaults[0];
            action.SetOverride(new[] { chosen });
            try
            {
                Assert.AreSame(chosen, Collect(new[] { action })[0].Commands.Single().Binding);
            }
            finally
            {
                action.ClearOverride();
            }
        }

        [TestMethod]
        public void NoOtherCommandHoldsTheKeysThatWorkEverywhere()
        {
            foreach (InputAction global in new[]
                { AccessibilityActions.ListCommands, AccessibilityActions.ToggleMod, AccessibilityActions.SubmitBugReport })
            {
                Assert.IsFalse(
                    AccessibilityActions.NON_GLOBAL_ACTIONS.Any(
                        action => action.Defaults.Any(binding => binding.Id == global.Defaults[0].Id)),
                    global.Key);
            }
        }
    }
}
