using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using SongsOfConquest.Client.Menu;
using SongsOfConquest.Client.UI;
using SongsOfConquest.Common;
using SongsOfConquest.Common.Campaign;
using SongsOfConquest.Common.Localization;
using SongsOfConquestAccess.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SongsOfConquestAccess.Adapters
{
    public sealed class CampaignButtonAdapter : IMenuButtonAdapter
    {
        private static readonly AccessTools.FieldRef<CampaignButton, UIButton> ButtonRef =
            AccessTools.FieldRefAccess<CampaignButton, UIButton>("_button");
        private static readonly AccessTools.FieldRef<CampaignButton, UITextMesh> DescriptionTextRef =
            AccessTools.FieldRefAccess<CampaignButton, UITextMesh>("_descriptionText");
        private static readonly AccessTools.FieldRef<CampaignButton, UITextMesh> CampaignNameTextRef =
            AccessTools.FieldRefAccess<CampaignButton, UITextMesh>("_campaignNameText");
        private static readonly AccessTools.FieldRef<CampaignButton, UITextMesh> CampaignSubHeaderTextRef =
            AccessTools.FieldRefAccess<CampaignButton, UITextMesh>("_campaignSubHeaderText");
        private static readonly AccessTools.FieldRef<CampaignButton, ICampaignDefinition> DefinitionRef =
            AccessTools.FieldRefAccess<CampaignButton, ICampaignDefinition>("_definition");
        private static readonly AccessTools.FieldRef<CampaignButton, IPlayerStatsReader> PlayerStatsRef =
            AccessTools.FieldRefAccess<CampaignButton, IPlayerStatsReader>("_playerStatsReader");
        private static readonly AccessTools.FieldRef<CampaignButton, CampaignState> CampaignStateRef =
            AccessTools.FieldRefAccess<CampaignButton, CampaignState>("_campaignState");
        private static readonly MethodInfo HandleBeginHoverMethod =
            AccessTools.Method(typeof(CampaignButton), "HandleBeginHover");

        private readonly CampaignButton _campaignButton;
        private readonly int _campaignNumber;

        public CampaignButtonAdapter(CampaignButton campaignButton, int campaignNumber)
        {
            _campaignButton = campaignButton;
            _campaignNumber = campaignNumber;
            Button = campaignButton != null ? ButtonRef(campaignButton) : null;
        }

        public UIButton Button { get; private set; }

        /// <summary>Which campaign of the page this card is, counted from one; 0 for a card the
        /// page gives no number. Saying where it sits is the screen's wording.</summary>
        public int CampaignNumber
        {
            get { return _campaignNumber; }
        }

        public string GetLabel()
        {
            ICampaignDefinition definition = GetDefinition();
            return MenuButtonTextUtility.JoinParts(
                GetLocalizedText(definition != null ? definition.Title : null, GetText(CampaignNameTextRef)),
                GetLocalizedText(definition != null ? definition.SubTitle : null, GetText(CampaignSubHeaderTextRef)));
        }

        /// <summary>The paragraphs the card draws under its subtitle, apart from the card's name:
        /// they are always on the screen, so a screen can decide where in the readout they belong.
        /// Kept apart rather than collapsed - a campaign blurb can be written in more than one.
        /// </summary>
        public IList<string> GetDescriptionLines()
        {
            ICampaignDefinition definition = GetDefinition();
            return SpokenLines.Of(new[]
            {
                GetLocalizedText(definition != null ? definition.Description : null, GetRawText(DescriptionTextRef)),
            });
        }

        public string GetStatus()
        {
            return BuildProgressStatus();
        }

        public bool IsVisible()
        {
            return _campaignButton != null && MenuButtonAdapterBase.IsButtonVisible(Button);
        }

        public bool IsReady()
        {
            return IsVisible() && Button != null && Button.OnClicked != null;
        }

        public bool IsEnabled()
        {
            return Button != null && Button.Interactable;
        }

        public bool Activate()
        {
            if (!IsVisible() || Button == null || !Button.Active || !Button.Interactable)
            {
                return false;
            }

            return NativeSelectionUtility.Click(Button);
        }

        public void FocusNative()
        {
            if (!IsVisible() || Button == null)
            {
                return;
            }

            Component buttonComponent = Button;
            if (EventSystem.current != null && buttonComponent != null)
            {
                EventSystem.current.SetSelectedGameObject(buttonComponent.gameObject);
            }

            if (_campaignButton != null && HandleBeginHoverMethod != null)
            {
                HandleBeginHoverMethod.Invoke(_campaignButton, new object[] { null });
            }
        }

        private string GetText(AccessTools.FieldRef<CampaignButton, UITextMesh> fieldRef)
        {
            return _campaignButton != null
                ? UITextMeshTextUtility.Spoken(fieldRef(_campaignButton))
                : string.Empty;
        }

        private ICampaignDefinition GetDefinition()
        {
            return _campaignButton != null ? DefinitionRef(_campaignButton) : null;
        }

        private CampaignState GetCampaignState()
        {
            return _campaignButton != null ? CampaignStateRef(_campaignButton) : null;
        }

        private string BuildProgressStatus()
        {
            return CampaignProgress.BuildMissionStatus(
                GetDefinition(),
                GetCampaignState(),
                _campaignButton != null ? PlayerStatsRef(_campaignButton) : null,
                null);
        }

        private static string GetLocalizedText(string localizationKey, string fallback)
        {
            return CampaignProgress.GetLocalizedText(localizationKey, fallback);
        }

        // The mesh's text as the game wrote it, line breaks and all.
        private string GetRawText(AccessTools.FieldRef<CampaignButton, UITextMesh> fieldRef)
        {
            return _campaignButton != null
                ? UITextMeshTextUtility.GetEffectiveText(fieldRef(_campaignButton))
                : string.Empty;
        }
    }
}
