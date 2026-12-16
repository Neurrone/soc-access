using System.Collections.Generic;
using SongsOfConquest.Credits;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.UI;
using SongsOfConquestAccess.UI.Graph;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>
    /// The credits, opened from the main menu's Extras and at the end of a campaign: one row per name
    /// with the roles drawn beside it, under the headings the page draws, then the page's buttons. Read
    /// as the changelog is (<see cref="ChangelogScreen"/>): each heading opens a region and names it,
    /// said on entering; one with nothing under it is a row.
    /// A company's logo is a row of its own, above the section it stands over.
    /// </summary>
    public sealed class CreditsScreen : LiveScreen<CreditsAdapter>
    {
        private const string TextStop = "credits";
        private const string ButtonsStop = "credits-buttons";

        // The rows' nodes, keyed on the adapter's list of them: the credits run to hundreds of rows and
        // the text does not change while the page is up.
        private readonly NodeMemo _nodes = new NodeMemo();

        protected override object ResolveMenu()
        {
            return MainMenuSources.Credits.Current;
        }

        /// <summary>One adapter per page: each visit loads a scene of its own, and the game writes the
        /// text once, so neither an opening nor a language is tracked.</summary>
        protected override CreditsAdapter Adapt(object menu)
        {
            return new CreditsAdapter((CreditsMenu)menu, MainMenuSources.ManagerContainer.Current);
        }

        public override string Key
        {
            get { return "credits"; }
        }

        /// <summary>Layer 1: a main-menu page.</summary>
        public override int Layer
        {
            get { return 1; }
        }

        public override string ScreenName
        {
            get { return Live != null ? Live.Title : null; }
        }

        /// <summary>The page hides its header band as it closes, and the cursor standing on Back or
        /// Options falls onto a row: that is the page leaving, not a move, and stays silent while the
        /// band is gone.</summary>
        public override bool IsWorkable
        {
            get { return Live != null && Live.BackButton != null && Live.BackButton.IsVisible(); }
        }

        /// <summary>Escape presses it, which runs the handler the game's own Escape runs
        /// (<c>MainMenuManager.HandleBackClicked</c>).</summary>
        public override IMenuButtonAdapter BackButton
        {
            get { return Live != null ? Live.BackButton : null; }
        }

        /// <summary>The page has gone, or the mod is stopping: the adapter hands the scrolling back.
        /// </summary>
        public override void OnPop()
        {
            base.OnPop();
            Forget();
        }

        public override void Build(GraphBuilder builder)
        {
            if (!IsActive())
            {
                return;
            }

            builder.BeginStop(TextStop);
            BuildRows(builder, Live.Rows, Live.Reveal);

            builder.BeginStop(ButtonsStop);
            GraphNodes.MenuButton(builder, "credits:back", Live.BackButton);
            GraphNodes.MenuButton(builder, "credits:options", Live.OptionsButton);
        }

        public void BuildRows(GraphBuilder builder, IReadOnlyList<CreditsRow> rows, System.Action<CreditsRow> reveal)
        {
            List<NodeDeclaration> nodes = _nodes.For(rows) ?? _nodes.Keep(rows, RowNodes(rows, reveal));
            bool inSection = false;
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].IsHeading || rows[i].StartsSection)
                {
                    if (inSection)
                    {
                        builder.PopContext();
                    }

                    inSection = NamesSection(rows, i);
                    if (i == 0 || rows[i - 1].LogoName == null || rows[i].LogoName != null)
                    {
                        // A heading under a logo stays in the logo's region: jumping to the section
                        // lands on the logo.
                        builder.SetRegion("credits:section:" + i);
                    }

                    if (inSection)
                    {
                        builder.PushContext(rows[i].Texts[0]);
                        continue;
                    }
                }

                if (inSection)
                {
                    builder.AddItem(nodes[i]);
                    continue;
                }

                // Outside every section: counting these would call them a list with the sections
                // between them.
                builder.StartRow(positions: false);
                builder.AddItem(nodes[i]);
                builder.EndRow();
            }

            if (inSection)
            {
                builder.PopContext();
            }

            builder.SetRegion(null);
        }

        private static List<NodeDeclaration> RowNodes(IReadOnlyList<CreditsRow> rows, System.Action<CreditsRow> reveal)
        {
            List<NodeDeclaration> nodes = new List<NodeDeclaration>(rows.Count);
            for (int i = 0; i < rows.Count; i++)
            {
                CreditsRow row = rows[i];
                CreditsRow heading = i > 0 && NamesSection(rows, i - 1) ? rows[i - 1] : null;
                NodeVtable vtable = GraphNodes.Text(() => RowText(row));
                vtable.OnFocusVisual = () =>
                {
                    // A section's first row brings the heading drawn above it into view too.
                    if (heading != null)
                    {
                        reveal(heading);
                    }

                    reveal(row);
                };
                nodes.Add(new SyntheticNode(ControlId.Structural("credits:row:" + i), vtable));
            }

            return nodes;
        }

        private static string RowText(CreditsRow row)
        {
            return row.LogoName != null
                ? ModText.Get(ModStrings.Screens.LogoGraphic, row.LogoName)
                : ModText.JoinListWithCommas(row.Texts);
        }

        private static bool NamesSection(IReadOnlyList<CreditsRow> rows, int index)
        {
            return rows[index].IsHeading
                && index + 1 < rows.Count
                && !rows[index + 1].IsHeading
                && !rows[index + 1].StartsSection;
        }
    }
}
