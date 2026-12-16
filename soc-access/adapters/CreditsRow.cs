using System;
using System.Collections.Generic;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>One object of the credits as the game laid them out: a text, or a box holding more of
    /// them top to bottom or side by side (<c>CreditsParser.Parse</c>).</summary>
    public sealed class CreditsBlock
    {
        public readonly List<CreditsBlock> Children = new List<CreditsBlock>();

        /// <summary>The text ready to be spoken, or null for a box.</summary>
        public string Text;

        /// <summary>A heading over the names that follow it, not a name.</summary>
        public bool IsHeading;

        /// <summary>Drawn in the highlight colour, which is how the credits draw a role beside the
        /// person who had it.</summary>
        public bool IsHighlighted;

        /// <summary>A box whose children stand side by side.</summary>
        public bool IsHorizontal;

        /// <summary>The drawn object, for scrolling to it.</summary>
        public object Source;
    }

    /// <summary>One line of the credits: a heading, a name, or a name and the roles drawn beside it.</summary>
    public sealed class CreditsRow
    {
        public readonly List<string> Texts = new List<string>();

        public readonly List<object> Sources = new List<object>();

        public bool IsHeading;

        public CreditsRow(params CreditsBlock[] blocks)
        {
            foreach (CreditsBlock block in blocks)
            {
                Add(block);
            }
        }

        public void Add(CreditsBlock block)
        {
            if (string.IsNullOrWhiteSpace(block.Text))
            {
                return;
            }

            Texts.Add(block.Text);
            Sources.Add(block.Source);
            IsHeading |= block.IsHeading;
        }

        /// <summary>The credits' lines in the order they are drawn, blank texts left out.</summary>
        public static List<CreditsRow> Of(CreditsBlock block)
        {
            List<CreditsRow> rows = new List<CreditsRow>();
            Append(rows, block);
            rows.RemoveAll(row => row.Texts.Count == 0);
            return rows;
        }

        private static void Append(List<CreditsRow> rows, CreditsBlock block)
        {
            if (block.Text != null)
            {
                rows.Add(new CreditsRow(block));
                return;
            }

            if (block.IsHorizontal && block.Children.TrueForAll(IsColumn))
            {
                AppendColumns(rows, block.Children);
                return;
            }

            foreach (CreditsBlock child in block.Children)
            {
                Append(rows, child);
            }
        }

        /// <summary>Columns side by side. Where one of them is in the highlight colour it is the roles
        /// of the names beside it, line for line, so a line is one row; otherwise every entry is a name
        /// of its own.</summary>
        private static void AppendColumns(List<CreditsRow> rows, List<CreditsBlock> columns)
        {
            bool paired = columns.Exists(column => column.Children.Exists(entry => entry.IsHighlighted));
            int lines = 0;
            foreach (CreditsBlock column in columns)
            {
                lines = Math.Max(lines, column.Children.Count);
            }

            for (int line = 0; line < lines; line++)
            {
                CreditsRow row = new CreditsRow();
                foreach (CreditsBlock column in columns)
                {
                    if (line >= column.Children.Count)
                    {
                        continue;
                    }

                    if (paired)
                    {
                        row.Add(column.Children[line]);
                    }
                    else
                    {
                        rows.Add(new CreditsRow(column.Children[line]));
                    }
                }

                rows.Add(row);
            }
        }

        private static bool IsColumn(CreditsBlock block)
        {
            return block.Text == null
                && !block.IsHorizontal
                && block.Children.TrueForAll(entry => entry.Text != null && !entry.IsHeading);
        }
    }
}
