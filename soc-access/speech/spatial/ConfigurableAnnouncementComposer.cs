using System;
using System.Collections.Generic;
using SongsOfConquestAccess.Localization;

namespace SongsOfConquestAccess.Speech.Spatial
{
    public static class ConfigurableAnnouncementComposer
    {
        public static string Compose(AnnouncementGroupDefinition group, IEnumerable<AnnouncementPart> parts)
        {
            return Compose(
                group,
                parts,
                ModSettings.GetAnnouncementOrder,
                ModSettings.GetAnnouncementElementEnabled,
                ModSettings.GetAnnouncementElementSuffix);
        }

        public static string Compose(
            AnnouncementGroupDefinition group,
            IEnumerable<AnnouncementPart> parts,
            Func<AnnouncementGroupDefinition, IReadOnlyList<string>> getOrder,
            Func<AnnouncementGroupDefinition, AnnouncementElementDefinition, bool> isEnabled,
            Func<AnnouncementGroupDefinition, AnnouncementElementDefinition, bool> includeSuffix)
        {
            List<RenderedPart> rendered = Select(group, parts, getOrder, isEnabled, includeSuffix);
            if (rendered.Count == 0)
            {
                return string.Empty;
            }

            // The part before decides how the two are joined: with its suffix, or with nothing
            // between them. Both joins are one ModString with both parts in it, so a language can
            // punctuate and order the pair its own way.
            string composed = rendered[0].Text;
            for (int i = 1; i < rendered.Count; i++)
            {
                composed = Join(rendered[i - 1], composed, rendered[i].Text);
            }

            return composed;
        }

        /// <summary>The join <see cref="Compose"/> puts after <paramref name="previous"/>: its
        /// suffix, or nothing between the two.</summary>
        public static string Join(RenderedPart previous, string composed, string next)
        {
            return ModText.Get(
                previous != null && previous.Suffix ? ModStrings.Common.ListSeparator : ModStrings.Common.PhraseSeparator,
                composed,
                next);
        }

        /// <summary>
        /// The parts the player has on, in the player's order, each with whether it is separated
        /// from the next: what <see cref="Compose"/> joins, for a group whose joins differ by part.
        /// </summary>
        public static List<RenderedPart> Select(
            AnnouncementGroupDefinition group,
            IEnumerable<AnnouncementPart> parts,
            Func<AnnouncementGroupDefinition, IReadOnlyList<string>> getOrder,
            Func<AnnouncementGroupDefinition, AnnouncementElementDefinition, bool> isEnabled,
            Func<AnnouncementGroupDefinition, AnnouncementElementDefinition, bool> includeSuffix)
        {
            List<RenderedPart> rendered = new List<RenderedPart>();
            if (group == null || parts == null)
            {
                return rendered;
            }

            Dictionary<string, string> texts = new Dictionary<string, string>();
            foreach (AnnouncementPart part in parts)
            {
                if (part == null || string.IsNullOrWhiteSpace(part.Key) || string.IsNullOrWhiteSpace(part.Text))
                {
                    continue;
                }

                if (!texts.ContainsKey(part.Key))
                {
                    texts.Add(part.Key, part.Text);
                }
            }

            IReadOnlyList<string> order = getOrder != null ? getOrder(group) : GetDefaultOrder(group);
            if (order == null)
            {
                order = new string[0];
            }
            for (int i = 0; i < order.Count; i++)
            {
                string key = order[i];
                string text;
                AnnouncementElementDefinition element = group.GetElement(key);
                if (element == null || !texts.TryGetValue(key, out text))
                {
                    continue;
                }

                bool enabled = isEnabled != null ? isEnabled(group, element) : element.DefaultEnabled;
                if (!enabled)
                {
                    continue;
                }

                bool suffix = includeSuffix != null ? includeSuffix(group, element) : element.DefaultSuffix;
                rendered.Add(new RenderedPart(key, text, suffix));
            }

            return rendered;
        }

        public sealed class RenderedPart
        {
            public RenderedPart(string key, string text, bool suffix)
            {
                Key = key;
                Text = text;
                Suffix = suffix;
            }

            public string Key { get; private set; }

            public string Text { get; private set; }

            /// <summary>Whether this part is separated from the one after it.</summary>
            public bool Suffix { get; private set; }
        }

        private static IReadOnlyList<string> GetDefaultOrder(AnnouncementGroupDefinition group)
        {
            if (group == null || group.Elements == null)
            {
                return new string[0];
            }

            List<string> keys = new List<string>();
            for (int i = 0; i < group.Elements.Count; i++)
            {
                keys.Add(group.Elements[i].Key);
            }

            return keys;
        }
    }
}
