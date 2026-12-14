using HarmonyLib;
using SongsOfConquest.Client.Chat;
using SongsOfConquest.Common.Chat;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Buffers;
using SongsOfConquestAccess.Screens;
using SongsOfConquestAccess.Speech;

namespace SongsOfConquestAccess
{
    /// <summary>
    /// THE ONE CHAT EVENT: a message has landed. Nothing here decides whether the chat page is
    /// showing - the page finds its own window (<see cref="ChatSource"/>) - and losing this call
    /// costs one announcement and nothing else: the history the page reads is keyed on what the
    /// window itself drew, not on this hook.
    /// </summary>
    [HarmonyPatch]
    public static class ChatPatches
    {
        [HarmonyPatch(typeof(ChatWindowBehavior), "HandleNewMessage")]
        [HarmonyPostfix]
        private static void HandleNewMessagePostfix(int teamId, ChatMessage message)
        {
            ChatAdapter adapter = ChatSource.Current;
            if (adapter == null || !adapter.IsLocalTeamMessage(teamId))
            {
                return;
            }

            // Every message the window shows, the player's own included, is kept in the chat review
            // buffer as the window reads it; the buffer is never cleared.
            SocAccessMod.Instance?.ReviewBuffers?.AppendLine(ReviewBufferKind.Chat, adapter.SpokenLine(message));

            ChatScreen chatScreen = SocAccessMod.Instance?.ScreenManager?.Registered<ChatScreen>();
            if (adapter.IsOpen && chatScreen != null && chatScreen.Live != null)
            {
                chatScreen.RefreshAndAnnounce(message);
                return;
            }

            // The window is closed: the line itself, as the open window reads it (owner, B2).
            if (!adapter.IsOpen && !adapter.IsOwnMessage(message))
            {
                string text = adapter.SpokenLine(message);
                if (!string.IsNullOrWhiteSpace(text))
                {
                    SpeechPipeline.Output(new SpeechRequest(text, interrupt: false));
                }
            }
        }
    }
}
