using System.Collections.Generic;
using HarmonyLib;
using SongsOfConquest.Client.Menu;
using SongsOfConquestAccess.UI;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>The game's blocking message read as native facts: a header and a message, and nothing
    /// to press.</summary>
    public interface IBlockingMessageAdapter : IPresent
    {
        IList<string> HeaderLines { get; }
        IList<string> MessageLines { get; }
    }

    /// <summary>
    /// Reads the one <c>BlockingSystemMessageMenu</c>. The menu keeps a stack of messages, one per
    /// owner, and draws the last of them, so the drawn texts are what is read.
    /// </summary>
    public sealed class BlockingMessageAdapter : IBlockingMessageAdapter
    {
        private static readonly AccessTools.FieldRef<BlockingSystemMessageMenu, BlockingSystemMessageMenu.Settings> SettingsRef =
            AccessTools.FieldRefAccess<BlockingSystemMessageMenu, BlockingSystemMessageMenu.Settings>("_settings");

        private readonly BlockingSystemMessageMenu _menu;
        private readonly BlockingSystemMessageMenu.Settings _settings;

        public BlockingMessageAdapter(BlockingSystemMessageMenu menu)
        {
            _menu = menu;
            _settings = SettingsRef(menu);
        }

        public bool IsPresent()
        {
            return _menu.IsOpen && GameObjects.IsLive(_settings.ContainerCanvasGroup);
        }

        public IList<string> HeaderLines
        {
            get { return SpokenLines.Of(new[] { UITextMeshTextUtility.GetEffectiveText(_settings.HeaderText) }); }
        }

        public IList<string> MessageLines
        {
            get { return SpokenLines.Of(new[] { UITextMeshTextUtility.GetEffectiveText(_settings.DescriptionText) }); }
        }

        /// <summary>What the menu is showing: the two texts as the game wrote them, or null while it is
        /// closed.</summary>
        public static object ShownText(BlockingSystemMessageMenu menu)
        {
            if (!menu.IsOpen)
            {
                return null;
            }

            BlockingSystemMessageMenu.Settings settings = SettingsRef(menu);
            return settings.HeaderText.Text + "\n" + settings.DescriptionText.Text;
        }
    }
}
