using System.Collections.Generic;
using System.Net;
using System.Text.RegularExpressions;
using HarmonyLib;
using SongsOfConquest.Client.UI;
using SongsOfConquest.ClientView.Menu.Main;
using SongsOfConquestAccess.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>The game's changelog window. <c>ChangelogMenu</c> opens and closes it;
    /// <c>ReadURL</c>, which owns it, downloads the text and writes it in.</summary>
    public sealed class ChangelogAdapter : IPresent
    {
        private static readonly AccessTools.FieldRef<ReadURL, ChangelogMenu> MenuRef =
            AccessTools.FieldRefAccess<ReadURL, ChangelogMenu>("_changelogMenu");
        private static readonly AccessTools.FieldRef<ReadURL, UITextMesh> TextRef =
            AccessTools.FieldRefAccess<ReadURL, UITextMesh>("webText");
        private static readonly AccessTools.FieldRef<ReadURL, UITextMesh> SourceRef =
            AccessTools.FieldRefAccess<ReadURL, UITextMesh>("_sourceText");
        private static readonly AccessTools.FieldRef<ChangelogMenu, GameObject> ContainerRef =
            AccessTools.FieldRefAccess<ChangelogMenu, GameObject>("_container");
        private static readonly AccessTools.FieldRef<ChangelogMenu, UIButton> CloseButtonRef =
            AccessTools.FieldRefAccess<ChangelogMenu, UIButton>("_closeButton");

        // The game highlights the headings and nothing else on a line's start, over whatever tags the
        // web page left closing there.
        private static readonly Regex HeadingStart = new Regex(@"^\s*(</[^>]*>)*<(color=|hl>)", RegexOptions.Compiled);

        private readonly GameObject _container;
        private readonly ScrollRect _scrollRect;
        private readonly UITextMesh _text;
        private readonly UITextMesh _source;
        private readonly UITextMesh _title;

        // Over twelve thousand characters, so split when the game writes a new text and not per frame.
        private string _raw;
        private List<Line> _lines = new List<Line>();

        public ChangelogAdapter(ReadURL reader)
        {
            ChangelogMenu menu = MenuRef(reader);
            _container = menu != null ? ContainerRef(menu) : null;
            CloseButton = menu != null ? CloseButtonRef(menu) : null;
            _text = TextRef(reader);
            _scrollRect = _text != null ? _text.GetComponentInParent<ScrollRect>(true) : null;
            _source = SourceRef(reader);
            Transform title = _source != null ? _source.transform.parent.Find("Title") : null;
            _title = title != null ? title.GetComponent<UITextMesh>() : null;
        }

        public UIButton CloseButton { get; private set; }

        public string Title
        {
            get { return UITextMeshTextUtility.Spoken(_title); }
        }

        public string Source
        {
            get { return UITextMeshTextUtility.Spoken(_source); }
        }

        /// <summary>The changelog, one entry per line the game drew.</summary>
        public IReadOnlyList<Line> Lines
        {
            get
            {
                string raw = _text != null ? ((TMP_Text)_text).text : null;
                if (!string.Equals(raw, _raw))
                {
                    _raw = raw;
                    _lines = Split(raw);
                }

                return _lines;
            }
        }

        public bool IsPresent()
        {
            return GameObjects.IsLive(_container);
        }

        public void Reveal(Line line)
        {
            ScrollView.RevealParagraph(_scrollRect, _text, line.Paragraph);
        }

        private static List<Line> Split(string raw)
        {
            List<Line> lines = new List<Line>();
            string[] paragraphs = (raw ?? string.Empty).Replace("<br>", "\n").Split('\n');
            for (int i = 0; i < paragraphs.Length; i++)
            {
                // The text is a web page's, and the game decodes only some of its entities.
                string text = WebUtility.HtmlDecode(SpokenLines.Clean(paragraphs[i]));
                if (text.Length > 0)
                {
                    lines.Add(new Line { Text = text, Paragraph = i, IsHeading = HeadingStart.IsMatch(paragraphs[i]) });
                }
            }

            return lines;
        }

        public bool Close()
        {
            return NativeSelectionUtility.Click(CloseButton);
        }

        public sealed class Line
        {
            public string Text;

            /// <summary>Where the line is in the drawn text, blank lines counted.</summary>
            public int Paragraph;

            public bool IsHeading;
        }
    }
}
