using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.UI;

namespace SongsOfConquestAccess.Events
{
    // These events correspond to visual adventure-map notifications shown by the game.
    // They model native notification UI so screen-reader output follows the same feedback
    // sighted players receive.
    // Detailed adventure-map notification with an icon and optional body text.
    // Used for claim notifications, claim-with-resources popups, pillage/repair,
    // siege state changes, artifact notifications, and similar large floating
    // notifications displayed by IconNotification.ShowNotification(...).
    public sealed class AdventureIconNotificationEvent : IAccessibilityEvent
    {
        public AdventureIconNotificationEvent(string header, string body)
        {
            Header = header ?? string.Empty;
            Body = body ?? string.Empty;
        }

        public string Kind { get { return AccessibilityEvents.Notification.AdventureIcon; } }
        public string Header { get; private set; }

        public string Body { get; private set; }

        public string GetSpeechText()
        {
            return SpokenLines.Clean(NotificationSpeechText.JoinNonEmpty(Header, Body));
        }
    }

    // Small floating adventure-map notification text.
    // Used for resource rewards, penalties, bacteria/stat changes, commander
    // messages, entity messages, inventory/market feedback, cursor messages,
    // and other transient text displayed by SimpleNotification.Show(...).
    public sealed class AdventureSimpleNotificationEvent : IAccessibilityEvent
    {
        public AdventureSimpleNotificationEvent(string text)
        {
            Text = text ?? string.Empty;
        }

        public string Kind { get { return AccessibilityEvents.Notification.AdventureSimple; } }
        public string Text { get; private set; }

        public string GetSpeechText()
        {
            return SpokenLines.Clean(Text);
        }
    }

    // Wielder level-up popup shown above the commander on the adventure map.
    // The native component displays only the wielder name and the reached level
    // number, so speech mirrors those visible fields without adding extra wording.
    public sealed class CommanderLevelUpNotificationEvent : IAccessibilityEvent
    {
        public CommanderLevelUpNotificationEvent(string wielderName, int reachedLevel)
        {
            WielderName = wielderName ?? string.Empty;
            LevelText = reachedLevel.ToString();
        }

        public string Kind { get { return AccessibilityEvents.Notification.CommanderLevelUp; } }
        public string WielderName { get; private set; }

        public string LevelText { get; private set; }

        public string GetSpeechText()
        {
            return SpokenLines.Clean(ModText.Get(ModStrings.Events.LeveledUpTo, WielderName, LevelText));
        }
    }

    // Persistent right-side adventure notification HUD entry.
    // Used for strategic/log-style notifications such as lost entities, beacon
    // progress, town threats, player defeated/disconnected, remaining rounds,
    // hostile growth, and commander max-level messages.
    public sealed class AdventureHudNotificationEvent : IAccessibilityEvent
    {
        public AdventureHudNotificationEvent(string text)
        {
            Text = text ?? string.Empty;
        }

        public string Kind { get { return AccessibilityEvents.Notification.AdventureHud; } }
        public string Text { get; private set; }

        public string GetSpeechText()
        {
            return SpokenLines.Clean(Text);
        }
    }

    // Transient objective update animation shown on the adventure HUD.
    // Used when objectives are added, updated, or completed; speech mirrors the
    // visible header plus objective line including progress/optional text.
    public sealed class ObjectiveNotificationEvent : IAccessibilityEvent
    {
        public ObjectiveNotificationEvent(string text)
        {
            Text = text ?? string.Empty;
        }

        public string Kind { get { return AccessibilityEvents.Notification.Objective; } }
        public string Text { get; private set; }

        public string GetSpeechText()
        {
            return SpokenLines.Clean(Text);
        }
    }

    // Non-modal adventure-map new-turn popup shown when control returns to a
    // local human player/team in online or hotseat-style games. Modal versions
    // requiring confirm/cancel are handled as popup screens, not notifications.
    public sealed class AdventureNewTurnPopupEvent : IAccessibilityEvent
    {
        public AdventureNewTurnPopupEvent(string text)
        {
            Text = text ?? string.Empty;
        }

        public string Kind { get { return AccessibilityEvents.Notification.AdventureNewTurn; } }
        public string Text { get; private set; }

        public string GetSpeechText()
        {
            return SpokenLines.Clean(Text);
        }
    }

    // A local human's turn has started in a hot-seat game where the game itself names no one: the
    // timed new-round popup, or a hand-over between allies, which shows no popup at all
    // (multiplayer-plan.md A1, owner decision 3). The name is the one the game draws for the player.
    public sealed class PlayerTurnEvent : IAccessibilityEvent
    {
        public PlayerTurnEvent(string playerName)
        {
            PlayerName = playerName ?? string.Empty;
        }

        public string Kind { get { return AccessibilityEvents.Notification.AdventureNewTurn; } }
        public string PlayerName { get; private set; }

        public string GetSpeechText()
        {
            return ModText.Get(ModStrings.Events.PlayerTurn, PlayerName);
        }
    }

    // Another copy's human has ended their turn, or taken it back, in an online game, or every other
    // human has now ended theirs. The game draws this only as an icon in the turn order.
    public sealed class TurnEndedEvent : IAccessibilityEvent
    {
        public TurnEndedEvent(PlayerLineKind line, string playerName)
        {
            Line = line;
            PlayerName = playerName ?? string.Empty;
        }

        public string Kind { get { return AccessibilityEvents.Notification.TurnEnded; } }
        public PlayerLineKind Line { get; private set; }

        public string PlayerName { get; private set; }

        public string GetSpeechText()
        {
            switch (Line)
            {
                case PlayerLineKind.Done:
                    return ModText.Get(ModStrings.Events.PlayerEndedTurn, PlayerName);
                case PlayerLineKind.Undone:
                    return ModText.Get(ModStrings.Events.PlayerCancelledEndTurn, PlayerName);
                default:
                    return ModText.Get(ModStrings.Events.AllOtherPlayersEndedTurn);
            }
        }
    }

    // An ally has sent the player resources. The game draws this only as a passing "+500" on the
    // resource bar, which names no one.
    public sealed class ResourcesReceivedEvent : IAccessibilityEvent
    {
        public ResourcesReceivedEvent(string senderName, int amount, string resourceName)
        {
            SenderName = senderName ?? string.Empty;
            Amount = amount;
            ResourceName = resourceName ?? string.Empty;
        }

        public string Kind { get { return AccessibilityEvents.Notification.ResourcesReceived; } }
        public string SenderName { get; private set; }

        public int Amount { get; private set; }

        public string ResourceName { get; private set; }

        public string GetSpeechText()
        {
            string resources = ModText.Get(ModStrings.Common.ResourceAmount, Amount, ResourceName);
            return string.IsNullOrWhiteSpace(SenderName)
                ? ModText.Get(ModStrings.Events.AnAllySentResources, resources)
                : ModText.Get(ModStrings.Events.AllySentResources, SenderName, resources);
        }
    }

    // World-lore panel notification from AdventureMenuSystem.ShowWorldNotification(...).
    // Used for larger map-entity messages and denied interactions that display
    // localized header/body/effects text in the world lore panel.
    public sealed class WorldMessageNotificationEvent : IAccessibilityEvent
    {
        public WorldMessageNotificationEvent(int entityId, int commanderId, string header, string body, string effects)
        {
            EntityId = entityId;
            CommanderId = commanderId;
            Header = header ?? string.Empty;
            Body = body ?? string.Empty;
            Effects = effects ?? string.Empty;
        }

        public string Kind { get { return AccessibilityEvents.Notification.WorldMessage; } }
        public int EntityId { get; private set; }

        public int CommanderId { get; private set; }

        public string Header { get; private set; }

        public string Body { get; private set; }

        public string Effects { get; private set; }

        public string GetSpeechText()
        {
            return SpokenLines.Clean(NotificationSpeechText.JoinNonEmpty(Header, Body, Effects));
        }

    }

    // Lightweight centered global adventure notification.
    // Used for short centered messages such as game-saved style feedback.
    public sealed class CenteredNotificationEvent : IAccessibilityEvent
    {
        private readonly string _text;

        public CenteredNotificationEvent(string text)
        {
            _text = SpokenLines.Clean(text);
            if (string.IsNullOrWhiteSpace(_text))
            {
                throw new System.ArgumentException("Centered notification text must be non-empty.", "text");
            }
        }

        public string Kind { get { return AccessibilityEvents.Notification.Centered; } }
        public string GetSpeechText()
        {
            return _text;
        }
    }

    // Prominent centered adventure notification.
    // Used for major centered warnings or loss-style messages that the game
    // displays through CenteredNotificationHeavy.
    public sealed class CenteredHeavyNotificationEvent : IAccessibilityEvent
    {
        private readonly string _text;

        public CenteredHeavyNotificationEvent(string text)
        {
            _text = SpokenLines.Clean(text);
            if (string.IsNullOrWhiteSpace(_text))
            {
                throw new System.ArgumentException("Centered heavy notification text must be non-empty.", "text");
            }
        }

        public string Kind { get { return AccessibilityEvents.Notification.CenteredHeavy; } }
        public string GetSpeechText()
        {
            return _text;
        }
    }

    public static class NotificationSpeechText
    {
        public static string JoinNonEmpty(params string[] values)
        {
            return ModText.JoinList(ModStrings.UI.LabelValue, values);
        }
    }
}
