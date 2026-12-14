using System;
using System.Reflection;
using HarmonyLib;
using SongsOfConquest.Client.Battle;
using SongsOfConquest.Client.Battle.Menu;
using SongsOfConquest.Client.UI;
using SongsOfConquest.Common;
using SongsOfConquest.Common.Gamestate;
using SongsOfConquestAccess.UI;
using UnityEngine;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>
    /// The Victory or Defeat banner the game draws over the battlefield as the deciding blow lands
    /// (<c>BattleResultMenu.ShowResultUI</c>, inside <c>BattleOverRoutine</c>, for five seconds before
    /// it loads the map). Present only where the local side is a hostile's (multiplayer-plan.md B6):
    /// everywhere else the post-battle page follows and its header says the same result, but the
    /// player who fought for a hostile gets no page (the server hands the army back first, so
    /// <c>ReactiveAdventureMenuSystem.HandleBattleResult</c> finds no side of theirs), and this banner
    /// is the only result the game shows them.
    /// </summary>
    public sealed class BattleResultBanner : IPresent
    {
        private static readonly FieldInfo BattleOverRoutineField =
            AccessTools.Field(typeof(BattleResultMenu), "_isPlayingBattleOverRoutine");
        private static readonly FieldInfo VictoryContainerField =
            AccessTools.Field(typeof(BattleResultMenu), "_victoryContainer");
        private static readonly FieldInfo VictoryTextField =
            AccessTools.Field(typeof(BattleResultMenu), "_victoryText");
        private static readonly FieldInfo DefeatContainerField =
            AccessTools.Field(typeof(BattleResultMenu), "_defeatContainer");
        private static readonly FieldInfo DefeatTextField =
            AccessTools.Field(typeof(BattleResultMenu), "_defeatText");

        private readonly BattleResultMenu _menu;
        private readonly IClientBattleFacade _facade;

        public BattleResultBanner(BattleSceneInstaller installer)
        {
            // Once per battle: the result menu is unbound, a child of the battle scene's root.
            _menu = installer != null ? installer.GetComponentInChildren<BattleResultMenu>(true) : null;
            _facade = installer != null
                ? Reflect.Resolve<IClientBattleFacade>(Reflect.InstallerContainer(installer))
                : null;
        }

        public bool IsPresent()
        {
            return _menu != null
                && Reflect.Cast<bool>(_menu, BattleOverRoutineField)
                && IsLocalSideHostile()
                && !string.IsNullOrWhiteSpace(Text);
        }

        /// <summary>The banner as the game wrote it, the victory or the defeat one, whichever is
        /// drawn; empty while neither is.</summary>
        public string Text
        {
            get
            {
                if (IsDrawn(VictoryContainerField))
                {
                    return TextOf(VictoryTextField);
                }

                return IsDrawn(DefeatContainerField) ? TextOf(DefeatTextField) : string.Empty;
            }
        }

        /// <summary>The local side is the neutral army: the local player fought for a hostile, or
        /// was offered it and let the AI fight (the battle stays theirs either way).</summary>
        private bool IsLocalSideHostile()
        {
            try
            {
                if (_facade == null || _facade.Teams == null || BattleFacadeState.IsLocalSpectator(_facade))
                {
                    return false;
                }

                ITeamState defender = _facade.Teams.DefendingTeam;
                return defender != null && defender.GetIsNeutral() && _facade.Teams.GetIsLocal(defender.Id);
            }
            catch (Exception exception)
            {
                LogOnce.Warn("BattleResultBanner.IsLocalSideHostile", exception);
                return false;
            }
        }

        private bool IsDrawn(FieldInfo containerField)
        {
            Component container = Reflect.Get<Component>(_menu, containerField);
            return container != null && container.gameObject.activeInHierarchy;
        }

        private string TextOf(FieldInfo textField)
        {
            return SpokenLines.Clean(UITextMeshTextUtility.GetEffectiveText(Reflect.Get<UITextMesh>(_menu, textField)));
        }
    }
}
