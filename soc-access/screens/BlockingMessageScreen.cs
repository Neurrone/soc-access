using System.Collections.Generic;
using SongsOfConquest.Client.Menu;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.UI;
using SongsOfConquestAccess.UI.Graph;
using UnityEngine;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>
    /// The message the game puts over everything while it waits for something: reconnecting to an
    /// online game, moving the game to a new host, restoring purchases, checking a web address, sending
    /// a player report. One menu draws all of them (<c>BlockingSystemMessageMenu</c>), so one screen
    /// reads all of them.
    ///
    /// It has nothing to press and nothing dismisses it. The header is the screen's name and the cursor
    /// starts on the message, so arrival reads both; each is a row the arrows can go back to. The arrows
    /// are all the mod takes: Escape is not claimed, and a letter does not start a search.
    ///
    /// The menu shows the latest of several messages and can go from one to the next without closing.
    /// The texts are the subject (<see cref="SubjectToken"/>), so a changed message is read as a new
    /// arrival.
    /// </summary>
    public sealed class BlockingMessageScreen : LiveScreen<IBlockingMessageAdapter>
    {
        private const string RowsStop = "blocking-message";

        private readonly ScreenSource<IBlockingSystemMessageMenu> _source =
            ScreenSource<IBlockingSystemMessageMenu>.FromProject();

        private readonly OpenFrames _open = new OpenFrames();

        protected override object ResolveMenu()
        {
            return _source.Current as BlockingSystemMessageMenu;
        }

        protected override IBlockingMessageAdapter Adapt(object menu)
        {
            return new BlockingMessageAdapter((BlockingSystemMessageMenu)menu);
        }

        protected override object SubjectToken(object menu)
        {
            return BlockingMessageAdapter.ShownText((BlockingSystemMessageMenu)menu);
        }

        /// <summary>Only a message that stays up: see <see cref="OpenFrames"/>.</summary>
        public override bool IsActive()
        {
            return _open.HasStayed(base.IsActive(), Time.frameCount);
        }

        /// <summary>The game has the message up but it has not stayed long enough to be this screen.
        /// </summary>
        public bool IsJustUp
        {
            get { return base.IsActive() && !_open.HasStayed(true, Time.frameCount); }
        }

        public override string Key
        {
            get { return "blocking-message"; }
        }

        /// <summary>Layer 90: over every page, the report dialog included, and under the dialogs (100):
        /// the game gives a system popup a higher selection priority than this message, so a popup
        /// raised over it is the one that can be worked.</summary>
        public override int Layer
        {
            get { return 90; }
        }

        public override string ScreenName
        {
            get { return Live != null ? string.Join(" ", Live.HeaderLines) : null; }
        }

        public override bool AllowsTypeahead
        {
            get { return false; }
        }

        public override void Build(GraphBuilder builder)
        {
            if (IsActive())
            {
                BuildInto(builder, Live);
            }
        }

        /// <summary>The build proper, over any adapter: the production path passes <c>Live</c>, a test
        /// passes a stub.</summary>
        public void BuildInto(GraphBuilder builder, IBlockingMessageAdapter live)
        {
            builder.BeginStop(RowsStop);
            AddRow(builder, "blocking-message:header", live.HeaderLines);
            AddRow(builder, "blocking-message:message", live.MessageLines);
        }

        // The last row added is the start: the message, or the header where there is no message.
        private void AddRow(GraphBuilder builder, string key, IList<string> lines)
        {
            if (lines.Count == 0)
            {
                return;
            }

            ControlId id = ControlId.For(Marker(key), key);
            builder.AddItem(new SyntheticNode(id, GraphNodes.Paragraphs(() => lines)));
            builder.SetStart(id);
        }
    }
}
