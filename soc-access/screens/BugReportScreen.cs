using System;
using System.Collections.Generic;
using SongsOfConquest.Client.Menu.BugReporting;
using SongsOfConquest.Client.UI;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.UI;
using SongsOfConquestAccess.UI.Graph;
using UnityEngine;
using SongsOfConquestAccess.Scopes;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>
    /// The game's bug reporter, made navigable as a graph. It is one window that swaps eight
    /// mutually-exclusive sub-windows under a single <c>BugReporterController</c>: bug-or-feedback,
    /// describe-issue, a loading spinner, the YouTrack search results, the compose-and-send form, a
    /// thank-you, an error, and a Discord feedback page. The build reads which sub-window is drawing
    /// now (<see cref="IBugReportAdapter.ActiveWindow"/>) and emits that one's nodes.
    ///
    /// Because the eight windows share one adapter instance, the manager - which announces a name only
    /// on arrival - would say nothing when the wizard steps from one window to the next. So the screen
    /// watches the active window in its own update and re-announces the controller's header when it
    /// moves (the header is the screen's name).
    ///
    /// The mouse-only screenshot draw tools of the compose window are left out: they only raise the
    /// report's strength, which the fields already do.
    ///
    /// ESCAPE is the game's. <c>BugReporterController.Open</c> registers <c>UI.ExitMenu</c> (and
    /// <c>UI.Cancel</c> off gamepad) on its own <c>Close</c>, so the key already shuts the reporter;
    /// the screen does not claim it.
    /// </summary>
    public sealed class BugReportScreen : LiveScreen<IBugReportAdapter>
    {
        private const string Stop = "bug-report";
        private const string IssuesStop = "bug-report-issues";
        private const string UpvoteStop = "bug-report-upvote";
        private const string NewIssueStop = "bug-report-new-issue";
        private const string DetailsRegion = "bug-report-details";
        private const string ButtonsRegion = "bug-report-buttons";

        private static readonly ScreenSource<IBugReporterController> Source =
            LazyMenus.FromProject<IBugReporterController>();

        private static readonly ScreenSource<IBugReporterShortcut> ShortcutSource =
            ScreenSource<IBugReporterShortcut>.FromProject();

        private readonly GameTextEditor _editor = new GameTextEditor();

        // The window the screen last announced a name for. Mod-owned: it outlives no menu (the
        // adapter does), but a screen lives for the whole mod load, so it is reset when the page is
        // left. There is no hook that fires on a window swap; the update reads it from the game.
        [ModOwned("a said-text baseline")]
        private BugReportWindow _lastWindow = BugReportWindow.None;

        /// <summary>Opens the reporter through the game's own shortcut, which takes the screenshot
        /// first and shows the form on the next frame, so the form is not in the picture.</summary>
        public static bool Open()
        {
            IBugReporterShortcut shortcut = ShortcutSource.Current;
            if (shortcut == null)
            {
                return false;
            }

            shortcut.Open("accessibility mod");
            return true;
        }

        protected override object ResolveMenu()
        {
            return Source.Current;
        }

        protected override IBugReportAdapter Adapt(object menu)
        {
            return new BugReportAdapter((BugReporterController)menu);
        }

        /// <summary>A project-container menu: one object for the whole process, so the adapter is
        /// built again for each opening and each language (adapter-lifetime-plan.md, Phase 2).</summary>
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
            get { return "bug-report"; }
        }

        /// <summary>Layer 100: a system dialog over whatever raised it (the HUD button, the options
        /// page, or a crash).</summary>
        public override int Layer
        {
            get { return 100; }
        }

        /// <summary>The shown window's header. The reporter is on (and this screen on top, so the page
        /// under it does not announce itself) while <c>BeginBugReport</c> runs, before any window is
        /// shown; the header then still says what the last opening ended on, so there is no name
        /// until a window shows and <see cref="OnUpdate"/> says it.</summary>
        public override string ScreenName
        {
            get { return Live != null && Live.ActiveWindow != BugReportWindow.None ? HeaderName(Live) : null; }
        }

        public override object InitialFocusStop
        {
            get { return Stop; }
        }

        /// <summary>The page's own editor, over the wizard's fields. GraphScreen takes the rest of its
        /// lifecycle: the raw-input and field-ownership answers, the per-frame update, and the
        /// abandon on leaving and on popping.</summary>
        public override GameTextEditor Editor
        {
            get { return _editor; }
        }

        public override void OnUpdate()
        {
            base.OnUpdate();
            if (IsActive())
            {
                // The wizard turned in place: say the window's new header, which the manager's
                // arrival-only announcement will not. SayNameIfChanged is silent when the header did
                // not move (the loading and error windows keep the previous one).
                BugReportWindow window = Live.ActiveWindow;
                if (window != _lastWindow)
                {
                    _lastWindow = window;
                    SayNameIfChanged();
                }
            }
            else
            {
                _lastWindow = BugReportWindow.None;
            }
        }

        public override void OnPop()
        {
            base.OnPop();
            _lastWindow = BugReportWindow.None;
            Forget();
        }

        public override void Build(GraphBuilder builder)
        {
            if (!IsActive())
            {
                return;
            }

            BuildInto(builder, Live);
        }

        /// <summary>The build proper, over any adapter: the production path passes <c>Live</c>, a test
        /// passes a stub. Never gated on <c>IsActive</c> so a test can drive one window at a time.</summary>
        public void BuildInto(GraphBuilder builder, IBugReportAdapter live)
        {
            if (live == null)
            {
                return;
            }

            builder.BeginStop(Stop);
            ControlId start = null;

            switch (live.ActiveWindow)
            {
                case BugReportWindow.BugOrFeedback:
                    Take(ref start, Paragraphs(builder, "bug:intro", live.BugOrFeedbackLines));
                    Take(ref start, Button(builder, "bug:report", live.BugButton));
                    Take(ref start, Button(builder, "bug:feedback", live.FeedbackButton));
                    break;

                case BugReportWindow.DescribeIssue:
                    Take(ref start, Paragraphs(builder, "describe:intro", live.DescribeIssueLines));
                    Take(ref start, Field(builder, "describe:field", live.DescribeField));
                    Take(ref start, Button(builder, "describe:confirm", live.DescribeConfirmButton));
                    break;

                case BugReportWindow.ComposeIssue:
                    builder.SetRegion(DetailsRegion);
                    Take(ref start, Slider(builder, "compose:severity", live.SeveritySlider));
                    Take(ref start, Field(builder, "compose:why-critical", live.WhyCriticalField));
                    Take(ref start, Slider(builder, "compose:occurrence", live.OccurrenceSlider));
                    Take(ref start, Toggle(builder, "compose:not-sure", live.NotSureToggle));
                    Take(ref start, Field(builder, "compose:subject", live.SubjectField));
                    Take(ref start, Field(builder, "compose:actual", live.ActualField));
                    Take(ref start, Field(builder, "compose:expected", live.ExpectedField));
                    Take(ref start, Text(builder, "compose:strength", () => live.ReportStrengthText));
                    builder.SetRegion(ButtonsRegion);
                    Take(ref start, Button(builder, "compose:submit", live.SubmitButton));
                    builder.SetRegion(null);
                    break;

                case BugReportWindow.ListSearchResult:
                    Take(ref start, Paragraphs(builder, "list:intro", live.ListSearchLines));
                    builder.BeginStop(IssuesStop);
                    IList<BugReportIssue> issues = live.Issues;
                    for (int i = 0; i < issues.Count; i++)
                    {
                        Take(ref start, Issue(builder, "list:issue-" + i, issues[i]));
                    }

                    builder.BeginStop(UpvoteStop);
                    Take(ref start, Upvote(builder, "list:upvote", live.LastIssue));
                    builder.BeginStop(NewIssueStop);
                    Take(ref start, Toggle(builder, "list:report-anyway", live.ReportAnywayToggle));
                    Take(ref start, Button(builder, "list:new-issue", live.NewIssueButton));
                    break;

                case BugReportWindow.ThankYou:
                    Take(ref start, Paragraphs(builder, "thanks:intro", live.ThankYouLines));
                    Take(ref start, Button(builder, "thanks:close", live.CloseButton));
                    break;

                case BugReportWindow.Error:
                    Take(ref start, Paragraphs(builder, "error:message", live.ErrorLines));
                    Take(ref start, Button(builder, "error:ok", live.ErrorOkButton));
                    break;

                case BugReportWindow.Loading:
                    Take(ref start, Text(builder, "loading:text", () => live.LoadingText));
                    break;

                case BugReportWindow.Feedback:
                    Take(ref start, Paragraphs(builder, "feedback:intro", live.FeedbackLines));
                    Take(ref start, Button(builder, "feedback:discord", live.DiscordButton));
                    break;
            }

            if (start != null)
            {
                builder.SetStart(start);
            }
        }

        /// <summary>The reporter's header, which is the screen's name. Static so a test can prove the
        /// name follows the game's header without seating a live adapter.</summary>
        public static string HeaderName(IBugReportAdapter live)
        {
            string header = live != null ? live.Header : null;
            return string.IsNullOrWhiteSpace(header) ? null : header;
        }

        /// <summary>A search-result row's label from the game's own facts: the issue title, its state
        /// where it has one, and its upvote count. A row with no state reads as title and count.</summary>
        public static string SearchRowLabel(string title, string state, string upvotes)
        {
            title = title ?? string.Empty;
            upvotes = upvotes ?? string.Empty;
            if (string.IsNullOrWhiteSpace(state))
            {
                return ModText.Get(ModStrings.Common.ListSeparator, title, upvotes);
            }

            return ModText.Get(ModStrings.Screens.BugReportSearchResult, title, state, upvotes);
        }

        private ControlId Paragraphs(GraphBuilder builder, string key, IList<string> lines)
        {
            if (lines == null || lines.Count == 0)
            {
                return null;
            }

            IList<string> captured = lines;
            ControlId id = ControlId.For(Marker(key), key);
            builder.AddItem(new SyntheticNode(id, GraphNodes.Paragraphs(() => captured)));
            return id;
        }

        private ControlId Text(GraphBuilder builder, string key, Func<string> text)
        {
            ControlId id = ControlId.For(Marker(key), key);
            builder.AddItem(new SyntheticNode(id, GraphNodes.Text(text)));
            return id;
        }

        private ControlId Button(GraphBuilder builder, string key, BugReportButton button)
        {
            if (button == null || !button.Visible)
            {
                return null;
            }

            BugReportButton captured = button;
            NodeVtable vtable = GraphNodes.Button(
                () => captured.Label,
                () => { if (captured.Click != null) captured.Click(); },
                captured.Enabled,
                captured.Tooltip,
                captured.Details == null ? (Func<IList<string>>)null : () => captured.Details);
            return Place(builder, key, vtable, button.Subject);
        }

        private ControlId Field(GraphBuilder builder, string key, BugReportField field)
        {
            if (field == null || !field.Visible)
            {
                return null;
            }

            BugReportField captured = field;
            NodeVtable vtable = GraphNodes.EditField(
                () => captured.Label,
                // Nothing while the game holds the keyboard: the echo is already speaking the keys.
                () => _editor.Editing || captured.Value == null ? null : captured.Value(),
                () => _editor.Request(captured.Field),
                () => captured.Enabled,
                captured.Tooltip);
            GraphNodes.DoNotDrawTooltip(vtable);
            Component subject = captured.Field != null ? captured.Field.MonoTransform : null;
            return Place(builder, key, vtable, subject);
        }

        private ControlId Slider(GraphBuilder builder, string key, BugReportSlider slider)
        {
            if (slider == null || !slider.Visible)
            {
                return null;
            }

            BugReportSlider captured = slider;
            NodeVtable vtable = GraphNodes.Slider(
                captured.Label,
                captured.Value,
                (sign, large) => { if (captured.Adjust != null) captured.Adjust(sign, large); },
                () => captured.Enabled,
                captured.Tooltip);
            return Place(builder, key, vtable, slider.Subject);
        }

        private ControlId Toggle(GraphBuilder builder, string key, BugReportToggle toggle)
        {
            if (toggle == null || !toggle.Visible)
            {
                return null;
            }

            BugReportToggle captured = toggle;
            NodeVtable vtable = GraphNodes.Checkbox(
                () => captured.Label,
                () => captured.State != null && captured.State(),
                () => { if (captured.Toggle != null) captured.Toggle(); },
                () => captured.Enabled,
                captured.Tooltip);
            return Place(builder, key, vtable, toggle.Subject);
        }

        private ControlId Issue(GraphBuilder builder, string key, BugReportIssue issue)
        {
            if (issue == null)
            {
                return null;
            }

            BugReportIssue captured = issue;
            NodeVtable vtable = GraphNodes.Text(
                () => SearchRowLabel(captured.Title, captured.State, captured.Upvotes),
                tooltip: captured.Tooltip);
            ControlId id = Place(builder, key, vtable, issue.Subject);
            vtable.OnFocusVisual = captured.Focus;
            vtable.OnBlurVisual = captured.Unfocus;
            return id;
        }

        /// <summary>The vote button of the issue last focused. The game draws it on the hovered row and
        /// hides it when the pointer leaves, so it is a stop of its own that names its issue.</summary>
        private ControlId Upvote(GraphBuilder builder, string key, BugReportIssue issue)
        {
            if (issue == null)
            {
                return null;
            }

            BugReportIssue captured = issue;
            NodeVtable vtable = GraphNodes.Button(
                () => ModText.Get(ModStrings.Common.ListSeparator, captured.UpvoteLabel, captured.Title),
                () => { if (captured.Upvote != null) captured.Upvote(); });
            vtable.OnFocusVisual = captured.FocusUpvote;
            vtable.OnBlurVisual = captured.Unfocus;
            ControlId id = ControlId.For(Marker(key), key);
            builder.AddItem(new SyntheticNode(id, vtable));
            return id;
        }

        // A drawn node tied to the game component when there is one, so native selection follows the
        // cursor; a synthetic node on a stable marker otherwise (and always under test).
        private ControlId Place(GraphBuilder builder, string key, NodeVtable vtable, Component subject)
        {
            if (subject != null)
            {
                vtable.OnFocusVisual = () => NativeSelectionUtility.Select(subject);
                ControlId id = ControlId.For(subject, key);
                builder.AddItem(new DrawnNode(id, vtable, subject));
                return id;
            }

            ControlId synthetic = ControlId.For(Marker(key), key);
            builder.AddItem(new SyntheticNode(synthetic, vtable));
            return synthetic;
        }

        private static void Take(ref ControlId start, ControlId id)
        {
            if (start == null && id != null)
            {
                start = id;
            }
        }
    }
}
