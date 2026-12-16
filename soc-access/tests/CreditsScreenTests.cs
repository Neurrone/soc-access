using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Screens;
using SongsOfConquestAccess.UI.Graph;
using static SongsOfConquestAccess.Tests.Graphs;

namespace SongsOfConquestAccess.Tests
{
    [TestClass]
    public class CreditsScreenTests
    {
        [TestMethod]
        public void ANameAndTheRolesDrawnBesideItAreOneRow()
        {
            CreditsBlock page = Box(Across(
                Box(Name("Magnus Alm"), Name("Carl Toftfelt"), Name("Kim Tough")),
                Box(Role("CEO"), Role("Writer"))));

            CollectionAssert.AreEqual(new[] { "Magnus Alm|CEO", "Carl Toftfelt|Writer", "Kim Tough" }, Lines(page));
        }

        [TestMethod]
        public void NamesSideBySideAreARowEachAndBlankTextsAreNone()
        {
            CreditsBlock page = Box(
                Heading(" "),
                Across(Box(Name("José Borba"), Name("Robin Romaric")), Box(Name("Magnus Holmgren"))),
                Box());

            CollectionAssert.AreEqual(new[] { "José Borba", "Magnus Holmgren", "Robin Romaric" }, Lines(page));
        }

        [TestMethod]
        public void AHeadingNamesTheRowsUnderItAndOneWithNoneIsARow()
        {
            List<CreditsRow> rows = CreditsRow.Of(Box(Heading("Localization"), Heading("Polish team"), Name("Jarosław Sawiuk")));
            GraphBuilder builder = new GraphBuilder();
            new CreditsScreen().BuildRows(builder, rows, row => { });
            GraphRender render = builder.Build();

            Assert.AreEqual("Localization", Node(render, "credits:row:0").Vtable.Announcements[0].Text());
            Assert.IsNull(Node(render, "credits:row:1"));
            GraphNode name = Node(render, "credits:row:2");
            Assert.AreEqual("Jarosław Sawiuk", name.Vtable.Announcements[0].Text());
            Assert.AreEqual("Polish team", name.Parent.Vtable.Announcements[0].Text());
        }

        [TestMethod]
        public void ALogoIsARowAboveTheSectionItStandsOver()
        {
            List<CreditsRow> rows = CreditsRow.Of(Box(Heading("Music"), Name("Carl Toftfelt"), Logo("Coffee Stain"), Heading("Publisher"), Name("Kim Tough")));
            GraphBuilder builder = new GraphBuilder();
            new CreditsScreen().BuildRows(builder, rows, row => { });
            GraphRender render = builder.Build();

            GraphNode logo = Node(render, "credits:row:2");
            Assert.AreEqual("Graphic, Coffee Stain logo", logo.Vtable.Announcements[0].Text());
            Assert.AreNotSame(Node(render, "credits:row:1").Parent, logo.Parent);
            Assert.AreEqual("Publisher", Node(render, "credits:row:4").Parent.Vtable.Announcements[0].Text());
        }

        [TestMethod]
        public void ALogoNamedByTheTextBesideItIsNotReadButStillEndsTheSection()
        {
            List<CreditsRow> rows = CreditsRow.Of(Box(Heading("LQA"), Logo("Wwise"), Name("Powered by Wwise")));

            Assert.AreEqual(2, rows.Count);
            Assert.IsTrue(rows[1].StartsSection);
        }

        private static List<string> Lines(CreditsBlock page)
        {
            return CreditsRow.Of(page).ConvertAll(row => string.Join("|", row.Texts));
        }

        private static CreditsBlock Box(params CreditsBlock[] children)
        {
            CreditsBlock box = new CreditsBlock();
            box.Children.AddRange(children);
            return box;
        }

        private static CreditsBlock Across(params CreditsBlock[] columns)
        {
            CreditsBlock box = Box(columns);
            box.IsHorizontal = true;
            return box;
        }

        private static CreditsBlock Name(string text)
        {
            return new CreditsBlock { Text = text };
        }

        private static CreditsBlock Role(string text)
        {
            return new CreditsBlock { Text = text, IsHighlighted = true };
        }

        private static CreditsBlock Logo(string name)
        {
            return new CreditsBlock { LogoName = name };
        }

        private static CreditsBlock Heading(string text)
        {
            return new CreditsBlock { Text = text, IsHeading = true };
        }
    }
}
