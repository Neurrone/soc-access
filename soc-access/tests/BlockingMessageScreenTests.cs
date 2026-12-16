using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Screens;
using SongsOfConquestAccess.UI.Graph;
using static SongsOfConquestAccess.Tests.Graphs;

namespace SongsOfConquestAccess.Tests
{
    [TestClass]
    public class BlockingMessageScreenTests
    {
        [TestMethod]
        public void HeaderAndMessageAreRowsAndTheCursorStartsOnTheMessage()
        {
            GraphBuilder builder = new GraphBuilder();
            new BlockingMessageScreen().BuildInto(builder, new Stub());
            GraphRender render = builder.Build();

            Assert.AreEqual("Disconnected", Node(render, "blocking-message:header").Vtable.Announcements[0].Text());
            GraphNode message = Node(render, "blocking-message:message");
            Assert.AreEqual("Trying to reconnect...", message.Vtable.Announcements[0].Text());
            Assert.AreEqual(message.Id, render.StartKey);
        }

        [TestMethod]
        public void AMessageUpForAFrameOrTwoIsNotAScreen()
        {
            OpenFrames open = new OpenFrames();
            Assert.IsFalse(open.HasStayed(true, 10));
            Assert.IsFalse(open.HasStayed(true, 12));
            Assert.IsFalse(open.HasStayed(false, 13));

            Assert.IsFalse(open.HasStayed(true, 14));
            Assert.IsTrue(open.HasStayed(true, 17));
        }

        private sealed class Stub : IBlockingMessageAdapter
        {
            public bool IsPresent()
            {
                return true;
            }

            public IList<string> HeaderLines { get { return new[] { "Disconnected" }; } }
            public IList<string> MessageLines { get { return new[] { "Trying to reconnect..." }; } }
        }
    }
}
