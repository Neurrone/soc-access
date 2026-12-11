using System.Collections.Generic;
using SongsOfConquest.ClientView.Menu.Main;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.UI;
using SongsOfConquestAccess.UI.Graph;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>
    /// The game's changelog, opened from the main menu's footer: one row per line of the text, then
    /// the address it came from, then the close. Each heading opens a region
    /// and names it, said on entering; one with nothing under it (the changelog's own title) is a row.
    ///
    /// ESCAPE IS THE MOD'S here and presses the drawn cross: <c>ChangelogMenu.Open</c> registers only
    /// <c>UI.Cancel</c>, the gamepad binding.
    /// </summary>
    public sealed class ChangelogScreen : LiveScreen<ChangelogAdapter>
    {
        private const string TextStop = "changelog";
        private const string CloseStop = "changelog-close";

        protected override object ResolveMenu()
        {
            return MainMenuSources.Changelog.Current;
        }

        protected override ChangelogAdapter Adapt(object menu)
        {
            return new ChangelogAdapter((ReadURL)menu);
        }

        /// <summary>One adapter per opening and per language (adapter-lifetime-plan.md, Phase 5): the
        /// window lives in the scene every main-menu page is loaded over, so the same object opens and
        /// closes for the whole stay. No subject token: there is one changelog, its text read from the
        /// game every frame.</summary>
        protected override bool TracksPresence
        {
            get { return true; }
        }

        protected override bool TracksLanguage
        {
            get { return true; }
        }

        public override string Key
        {
            get { return "changelog"; }
        }

        /// <summary>Layer 1: over the main menu that opens it.</summary>
        public override int Layer
        {
            get { return 1; }
        }

        public override string ScreenName
        {
            get { return Live != null ? Live.Title : null; }
        }

        public override bool ConsumesBack
        {
            get { return Live != null; }
        }

        public override bool Back()
        {
            return Live != null && Live.Close();
        }

        public override void Build(GraphBuilder builder)
        {
            if (!IsActive())
            {
                return;
            }

            builder.BeginStop(TextStop);
            IReadOnlyList<ChangelogAdapter.Line> lines = Live.Lines;
            ChangelogAdapter.Line heading = null;
            for (int i = 0; i < lines.Count; i++)
            {
                ChangelogAdapter.Line line = lines[i];
                ChangelogAdapter.Line named = null;
                if (line.IsHeading)
                {
                    if (heading != null)
                    {
                        builder.PopContext();
                        heading = null;
                    }

                    builder.SetRegion("changelog:section:" + i);
                    if (i + 1 < lines.Count && !lines[i + 1].IsHeading)
                    {
                        heading = line;
                        builder.PushContext(line.Text);
                        continue;
                    }
                }
                else if (i > 0 && ReferenceEquals(lines[i - 1], heading))
                {
                    named = heading;
                }

                NodeVtable vtable = GraphNodes.Text(() => line.Text);
                vtable.OnFocusVisual = () =>
                {
                    // A section's first line brings the heading drawn above it into view too.
                    if (named != null)
                    {
                        Live.Reveal(named);
                    }

                    Live.Reveal(line);
                };
                SyntheticNode node = new SyntheticNode(ControlId.Structural("changelog:line:" + i), vtable);
                if (heading != null)
                {
                    builder.AddItem(node);
                }
                else
                {
                    AddUncounted(builder, node);
                }
            }

            if (heading != null)
            {
                builder.PopContext();
            }

            builder.SetRegion(null);
            AddUncounted(builder, new SyntheticNode(
                ControlId.Structural("changelog:source"),
                GraphNodes.Text(() => Live.Source)));

            builder.BeginStop(CloseStop);
            GraphNodes.DrawnClose(
                builder,
                "changelog:close",
                Live.CloseButton,
                () => MenuButtonAdapterBase.IsButtonVisible(Live.CloseButton),
                () => Live.Close());
        }

        /// <summary>A row outside every section. These are the changelog's two ends, and counting them
        /// would call them 1 and 2 of a list with all the sections between them.</summary>
        private static void AddUncounted(GraphBuilder builder, SyntheticNode node)
        {
            builder.StartRow(positions: false);
            builder.AddItem(node);
            builder.EndRow();
        }
    }
}
