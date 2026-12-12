using System.Collections.Generic;
using HarmonyLib;
using SongsOfConquest.Client.Adventure;
using SongsOfConquest.Client.UI;
using UnityEngine;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>
    /// The new-round popup in its confirm-required form: the hot-seat hand-over between local humans
    /// who are enemies, with strict turns and no turn timers (<c>ReactiveAdventureMenuSystem.ShowNewTurnPopup</c>).
    /// It draws "Your turn", the incoming player's name and a Confirm button inside its strict
    /// container; the timed form, which closes itself after two seconds, draws its other container
    /// instead and is not this.
    /// </summary>
    public sealed class HandOverPopup : IPresent
    {
        private static readonly AccessTools.FieldRef<AdventureNewRoundPopup, GameObject> StrictContainerRef =
            AccessTools.FieldRefAccess<AdventureNewRoundPopup, GameObject>("_strictContainer");

        private static readonly AccessTools.FieldRef<AdventureNewRoundPopup, UIButton> ConfirmButtonRef =
            AccessTools.FieldRefAccess<AdventureNewRoundPopup, UIButton>("_strictConfirmButton");

        private readonly AdventureNewRoundPopup _popup;
        private readonly GameObject _strictContainer;

        // The texts the strict container draws outside its button, in hierarchy order ("Your turn",
        // then the name). Walked once here: the prefab's layout does not change while it lives.
        private readonly List<UITextMesh> _texts = new List<UITextMesh>();
        private readonly List<string> _lines = new List<string>();

        public HandOverPopup(AdventureNewRoundPopup popup)
        {
            _popup = popup;
            _strictContainer = StrictContainerRef(popup);
            ConfirmButton = ConfirmButtonRef(popup);
            if (_strictContainer == null)
            {
                return;
            }

            Transform button = ConfirmButton != null ? ConfirmButton.transform : null;
            UITextMesh[] texts = _strictContainer.GetComponentsInChildren<UITextMesh>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] != null && (button == null || !texts[i].transform.IsChildOf(button)))
                {
                    _texts.Add(texts[i]);
                }
            }
        }

        /// <summary>Whether this popup is up waiting for a confirm: shown, and showing its strict
        /// container. Asked of any popup, so the map's listener can tell whether the game names the
        /// incoming player itself.</summary>
        public static bool IsAwaitingConfirm(AdventureNewRoundPopup popup)
        {
            return GameObjects.IsLive(popup) && GameObjects.IsLive(StrictContainerRef(popup));
        }

        /// <summary>The Confirm button; its click is the popup's own <c>Hide</c>.</summary>
        public UIButton ConfirmButton { get; private set; }

        /// <summary>What the popup draws above its button, one entry per drawn text: "Your turn" and,
        /// in a hot-seat game, the incoming player's name. The name text is hidden where the game
        /// gives no name.</summary>
        public IReadOnlyList<string> Lines
        {
            get
            {
                _lines.Clear();
                for (int i = 0; i < _texts.Count; i++)
                {
                    if (!GameObjects.IsLive(_texts[i]))
                    {
                        continue;
                    }

                    string text = UITextMeshTextUtility.Spoken(_texts[i]);
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        _lines.Add(text);
                    }
                }

                return _lines;
            }
        }

        public bool IsPresent()
        {
            return IsAwaitingConfirm(_popup);
        }
    }
}
