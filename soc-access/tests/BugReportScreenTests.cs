using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Screens;
using SongsOfConquestAccess.UI.Graph;
using static SongsOfConquestAccess.Tests.Graphs;

namespace SongsOfConquestAccess.Tests
{
    /// <summary>
    /// The bug reporter screen's composition, over a stub adapter: which nodes each sub-window emits,
    /// that the "why is it critical" field appears only when the game marks it so, that a disabled
    /// Submit surfaces the game's reason, how a search row reads, and that the screen leaves Escape to
    /// the game.
    /// </summary>
    [TestClass]
    public class BugReportScreenTests
    {
        private static GraphRender Render(BugReportStub stub)
        {
            GraphBuilder builder = new GraphBuilder();
            new BugReportScreen().BuildInto(builder, stub);
            return builder.Build();
        }

        [TestMethod]
        public void BugOrFeedbackEmitsIntroAndTwoButtons()
        {
            HashSet<string> keys = Keys(Render(new BugReportStub
            {
                ActiveWindow = BugReportWindow.BugOrFeedback,
                BugOrFeedbackLines = new[] { "What went wrong?" },
                BugButton = Button("Bug"),
                FeedbackButton = Button("Feedback"),
            }));

            CollectionAssert.AreEquivalent(
                new[] { "bug:intro", "bug:report", "bug:feedback" },
                keys.Where(k => k.StartsWith("bug:")).ToArray());
        }

        [TestMethod]
        public void DescribeIssueEmitsIntroFieldAndConfirm()
        {
            HashSet<string> keys = Keys(Render(new BugReportStub
            {
                ActiveWindow = BugReportWindow.DescribeIssue,
                DescribeIssueLines = new[] { "Describe it." },
                DescribeField = Field("Describe the issue"),
                DescribeConfirmButton = Button("Confirm"),
            }));

            Assert.IsTrue(keys.Contains("describe:intro"));
            Assert.IsTrue(keys.Contains("describe:field"));
            Assert.IsTrue(keys.Contains("describe:confirm"));
        }

        [TestMethod]
        public void ComposeOmitsWhyCriticalWhenNotCritical()
        {
            HashSet<string> keys = Keys(Render(Compose(whyCriticalVisible: false)));

            Assert.IsFalse(keys.Contains("compose:why-critical"));
            Assert.IsTrue(keys.Contains("compose:severity"));
            Assert.IsTrue(keys.Contains("compose:occurrence"));
            Assert.IsTrue(keys.Contains("compose:not-sure"));
            Assert.IsTrue(keys.Contains("compose:subject"));
            Assert.IsTrue(keys.Contains("compose:actual"));
            Assert.IsTrue(keys.Contains("compose:expected"));
            Assert.IsTrue(keys.Contains("compose:strength"));
            Assert.IsTrue(keys.Contains("compose:submit"));
        }

        [TestMethod]
        public void ComposeAddsWhyCriticalOnlyWhenCritical()
        {
            HashSet<string> keys = Keys(Render(Compose(whyCriticalVisible: true)));
            Assert.IsTrue(keys.Contains("compose:why-critical"));
        }

        [TestMethod]
        public void DisabledSubmitSurfacesTheGamesReason()
        {
            BugReportStub stub = Compose(whyCriticalVisible: false);
            stub.SubmitButton = new BugReportButton
            {
                Label = "Send Report",
                Enabled = () => false,
                Visible = true,
                Tooltip = new Tooltip(
                    () => (IReadOnlyList<string>)new[] { "Fill in the subject and expected result." },
                    null),
            };

            GraphNode submit = Node(Render(stub), "compose:submit");
            Assert.IsNotNull(submit);
            List<string> buffer = NodeBuffer.Lines(submit);
            Assert.IsTrue(
                buffer.Any(line => line.Contains("Fill in the subject and expected result.")),
                "Submit's disabled reason should reach the review buffer. Buffer: " + string.Join(" / ", buffer));
        }

        [TestMethod]
        public void SearchRowReadsTitleStateAndUpvotes()
        {
            Assert.AreEqual("Broken tooltip, open, 12", BugReportScreen.SearchRowLabel("Broken tooltip", "open", "12"));
        }

        [TestMethod]
        public void SearchRowWithoutStateReadsTitleAndUpvotes()
        {
            Assert.AreEqual("Broken tooltip, 12", BugReportScreen.SearchRowLabel("Broken tooltip", null, "12"));
        }

        [TestMethod]
        public void SearchRowReadsTheIssueTextTheGameShowsOnHover()
        {
            BugReportIssue issue = new BugReportIssue
            {
                Title = "Broken tooltip",
                Upvotes = "12",
                Tooltip = new Tooltip(() => new[] { "Bug Description", "It is empty." }, null),
            };
            GraphRender render = Render(new BugReportStub
            {
                ActiveWindow = BugReportWindow.ListSearchResult,
                Issues = new List<BugReportIssue> { issue },
            });

            CollectionAssert.Contains(NodeBuffer.Lines(Node(render, "list:issue-0")), "It is empty.");
        }

        [TestMethod]
        public void SearchResultsAreAStopBetweenTheInstructionAndTheNewIssueControls()
        {
            GraphRender render = Render(new BugReportStub
            {
                ActiveWindow = BugReportWindow.ListSearchResult,
                ListSearchLines = new[] { "Look through the list." },
                Issues = new List<BugReportIssue> { new BugReportIssue { Title = "One" }, new BugReportIssue { Title = "Two" } },
                ReportAnywayToggle = Toggle("Not in the list"),
                NewIssueButton = Button("Report new issue"),
            });

            object intro = Node(render, "list:intro").StopKey;
            object issues = Node(render, "list:issue-0").StopKey;
            object newIssue = Node(render, "list:report-anyway").StopKey;
            Assert.AreEqual(3, new HashSet<object> { intro, issues, newIssue }.Count);
            Assert.AreEqual(issues, Node(render, "list:issue-1").StopKey);
            Assert.AreEqual(newIssue, Node(render, "list:new-issue").StopKey);
        }

        [TestMethod]
        public void UpvoteButtonIsAStopOfItsOwnForTheLastFocusedIssue()
        {
            int votes = 0;
            BugReportIssue issue = new BugReportIssue
            {
                Title = "Broken tooltip",
                UpvoteLabel = "I have the same issue",
                Upvote = () => votes++,
            };
            BugReportStub stub = new BugReportStub
            {
                ActiveWindow = BugReportWindow.ListSearchResult,
                Issues = new List<BugReportIssue> { issue },
                ReportAnywayToggle = Toggle("Not in the list"),
            };
            Assert.IsFalse(Keys(Render(stub)).Contains("list:upvote"));

            stub.LastIssue = issue;
            GraphRender render = Render(stub);
            GraphNode upvote = Node(render, "list:upvote");
            Assert.AreEqual(3, new HashSet<object>
            {
                Node(render, "list:issue-0").StopKey, upvote.StopKey, Node(render, "list:report-anyway").StopKey,
            }.Count);
            CollectionAssert.Contains(NodeBuffer.Lines(upvote), "I have the same issue, Broken tooltip");
            Assert.IsNull(Node(render, "list:issue-0").Vtable.OnActivate);
            upvote.Vtable.OnActivate();
            Assert.AreEqual(1, votes);
        }

        [TestMethod]
        public void ScreenNameFollowsTheHeader()
        {
            Assert.AreEqual("Welcome to the bug reporter",
                BugReportScreen.HeaderName(new BugReportStub { Header = "Welcome to the bug reporter" }));
            Assert.IsNull(BugReportScreen.HeaderName(new BugReportStub { Header = "   " }));
            Assert.IsNull(BugReportScreen.HeaderName(null));
        }

        [TestMethod]
        public void EscapeIsLeftToTheGame()
        {
            Assert.IsFalse(new BugReportScreen().ConsumesBack);
        }

        private static BugReportStub Compose(bool whyCriticalVisible)
        {
            return new BugReportStub
            {
                ActiveWindow = BugReportWindow.ComposeIssue,
                SeveritySlider = Slider("Inconvenience", "Minor"),
                WhyCriticalField = new BugReportField { Label = "Why is it critical", Visible = whyCriticalVisible },
                OccurrenceSlider = Slider("Perceived Occurrence", "Often"),
                NotSureToggle = Toggle("I'm not sure"),
                SubjectField = Field("Subject"),
                ActualField = Field("Actual result"),
                ExpectedField = Field("Expected result"),
                ReportStrengthText = "Report Strength: Poor",
                SubmitButton = Button("Send Report"),
            };
        }

        private static BugReportButton Button(string label)
        {
            return new BugReportButton { Label = label, Enabled = () => true, Visible = true };
        }

        private static BugReportField Field(string label)
        {
            return new BugReportField { Label = label, Value = () => string.Empty, Enabled = true, Visible = true };
        }

        private static BugReportSlider Slider(string label, string value)
        {
            return new BugReportSlider { Label = () => label, Value = () => value, Enabled = true, Visible = true };
        }

        private static BugReportToggle Toggle(string label)
        {
            return new BugReportToggle { Label = label, State = () => false, Enabled = true, Visible = true };
        }

        /// <summary>A hand-set adapter: every getter returns what the test put in it, defaulting to
        /// nothing, so a window's build reads only the facts the test cares about.</summary>
        private sealed class BugReportStub : IBugReportAdapter
        {
            public bool IsPresent()
            {
                return true;
            }

            public BugReportWindow ActiveWindow { get; set; }
            public string Header { get; set; }

            public IList<string> BugOrFeedbackLines { get; set; }
            public BugReportButton BugButton { get; set; }
            public BugReportButton FeedbackButton { get; set; }

            public IList<string> DescribeIssueLines { get; set; }
            public BugReportField DescribeField { get; set; }
            public BugReportButton DescribeConfirmButton { get; set; }

            public BugReportSlider SeveritySlider { get; set; }
            public BugReportField WhyCriticalField { get; set; }
            public BugReportSlider OccurrenceSlider { get; set; }
            public BugReportToggle NotSureToggle { get; set; }
            public BugReportField SubjectField { get; set; }
            public BugReportField ActualField { get; set; }
            public BugReportField ExpectedField { get; set; }
            public string ReportStrengthText { get; set; }
            public BugReportButton SubmitButton { get; set; }

            public IList<string> ListSearchLines { get; set; }
            public IList<BugReportIssue> Issues { get; set; } = new List<BugReportIssue>();
            public BugReportIssue LastIssue { get; set; }
            public BugReportToggle ReportAnywayToggle { get; set; }
            public BugReportButton NewIssueButton { get; set; }

            public IList<string> ThankYouLines { get; set; }
            public BugReportButton CloseButton { get; set; }

            public IList<string> ErrorLines { get; set; }
            public BugReportButton ErrorOkButton { get; set; }

            public string LoadingText { get; set; }

            public IList<string> FeedbackLines { get; set; }
            public BugReportButton DiscordButton { get; set; }
        }
    }
}
