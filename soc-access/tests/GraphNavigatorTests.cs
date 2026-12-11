using System.Collections.Generic;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.UI;
using SongsOfConquestAccess.UI.Graph;
using static SongsOfConquestAccess.Tests.Graphs;

namespace SongsOfConquestAccess.Tests
{
    /// <summary>
    /// The re-announce: what a control whose CONTENT the player moved within asks the navigator for
    /// (a tile grid's cursor walks a whole board inside one node), and what the navigator does with
    /// the memory it keeps so the answer reads as a landing does.
    ///
    /// Read through the differ's own fields rather than by running a frame: <c>EnsureFocus</c> draws
    /// the game's tooltip window and asks Unity whether a node is still drawn, neither of which can
    /// be compiled outside the engine. What the fields are FOR is asserted against the real
    /// announcer below.
    /// </summary>
    [TestClass]
    public class GraphNavigatorTests
    {
        [TestInitialize]
        public void Setup()
        {
            GraphAnnouncer.Reset();
            NodeHints.Reset();
        }

        [TestCleanup]
        public void Cleanup()
        {
            GraphAnnouncer.Reset();
            NodeHints.Reset();
        }

        private static object Field(GraphNavigator navigator, string name)
        {
            FieldInfo field = typeof(GraphNavigator).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, name + " is gone from the navigator; this test is about it");
            return field.GetValue(navigator);
        }

        private static void SetField(GraphNavigator navigator, string name, object value)
        {
            typeof(GraphNavigator)
                .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(navigator, value);
        }

        [TestMethod]
        public void ReannounceFocusedForgetsTheReadoutAndKeepsTheNodeItWasComposedAgainst()
        {
            GraphRender render = Renderer(b =>
            {
                b.BeginStop("board");
                b.PushContext("Battlefield");
                b.AddItem(new SyntheticNode(Id("tile"), Vt("Grass")));
                b.PopContext();
            })();
            GraphNode tile = Node(render, "tile");

            // What a frame leaves behind once the landing on the board has been read out: the
            // readout, the node it was composed against, the buffer it filled, the live baseline.
            GraphNavigator navigator = new GraphNavigator();
            SetField(navigator, "_lastSpokenKey", tile.Id);
            SetField(navigator, "_lastSpokenNode", tile);
            SetField(navigator, "_bufferKey", tile.Id);
            SetField(navigator, "_bufferReadout", "Grass");
            SetField(navigator, "_bufferLines", new List<string> { "Grass" });
            SetField(navigator, "_liveKey", tile.Id);
            ((List<string>)Field(navigator, "_liveValues")).Add("Grass");

            navigator.ReannounceFocused();

            Assert.IsNull(Field(navigator, "_lastSpokenKey"), "the next frame sees the node as freshly landed on");
            Assert.AreSame(tile, Field(navigator, "_lastSpokenNode"), "and composes it against the same chain");
            Assert.IsNull(Field(navigator, "_bufferKey"), "the review buffer is filled again");
            Assert.IsNull(Field(navigator, "_bufferReadout"));
            Assert.IsNull(Field(navigator, "_bufferLines"));
            Assert.IsNull(Field(navigator, "_liveKey"), "and the live watch baselines itself again");
            Assert.AreEqual(0, ((List<string>)Field(navigator, "_liveValues")).Count);

            // What keeping the node buys, said by the composer the navigator hands the pair to: the
            // leaf alone, as a landing within the same stop reads it, and not the whole arrival.
            Assert.AreEqual("Grass", GraphAnnouncer.Compose(tile, tile));
            Assert.AreEqual("Battlefield, Grass", GraphAnnouncer.ComposeFull(tile));
        }

        /// <summary>The landing a screen asks to have READ although the cursor is already on it -
        /// the mod options window's announcement order, whose Move buttons redraw the table under the
        /// cursor and leave it on the very cell it was on. What the frame then does with the two
        /// fields is asserted against the composer at the end: a label in front and no node to come
        /// from is the whole arrival, the row's position included.</summary>
        [TestMethod]
        public void FocusArrivalAsksForTheLandingToBeReadWithTheLabelInFrontOfIt()
        {
            GraphNavigator navigator = new GraphNavigator();
            ControlId cell = Id("cell");

            navigator.FocusArrival(cell, "Wielder");

            Assert.IsNotNull(Field(navigator, "_pendingFocus"), "the landing is asked for as any other is");
            Assert.AreEqual(true, Field(navigator, "_pendingArrival"), "and is read even where the cursor is already on it");
            Assert.AreEqual("Wielder", Field(navigator, "_pendingArrivalLabel"));

            // An ordinary landing asked for afterwards is an ordinary landing: the two are cleared
            // with the request that carried them, never left to colour the next one.
            navigator.FocusNode(cell);
            Assert.AreEqual(false, Field(navigator, "_pendingArrival"));
            Assert.IsNull(Field(navigator, "_pendingArrivalLabel"));
        }

        private sealed class Page : SongsOfConquestAccess.Screens.GraphScreen
        {
            public override string Key
            {
                get { return "page"; }
            }

            public override bool IsActive()
            {
                return true;
            }

            public override void Build(GraphBuilder builder)
            {
            }
        }

        /// <summary>A screen describing a new subject (adapter-lifetime-plan.md, Phase 4) starts as a
        /// fresh opening does: everything kept for it goes. The focused screen keeps the navigator and
        /// the very state object the graph holds, emptied; another screen's state is dropped as a
        /// closed one's is.</summary>
        [TestMethod]
        public void ForgetStateStartsTheScreenAsAFreshOpening()
        {
            GraphNavigator navigator = new GraphNavigator();
            Page covered = new Page();
            Page focused = new Page();
            navigator.Attach(covered);
            navigator.Attach(focused);
            GraphState state = (GraphState)Field(navigator, "_state");
            state.CurKey = Id("row/3");
            state.StopMemory["actions"] = Id("action/1");
            state.Expanded.Add(Id("group"));
            navigator.FocusNode(Id("row/4"));

            navigator.ForgetState(covered);
            Assert.IsFalse(navigator.HasState(covered), "a screen the navigator is not on loses its kept state");

            navigator.ForgetState(focused);
            Assert.AreSame(focused, navigator.Screen, "the navigator stays on the screen");
            Assert.AreSame(state, Field(navigator, "_state"), "the state is emptied in place");
            Assert.IsNull(state.CurKey, "the next frame seats the cursor on the landing");
            Assert.AreEqual(0, state.StopMemory.Count, "no Tab-stop remembers a position");
            Assert.AreEqual(0, state.Expanded.Count);
            Assert.IsNull(Field(navigator, "_pendingFocus"), "a landing asked for the old subject is not made");
        }
    }
}
