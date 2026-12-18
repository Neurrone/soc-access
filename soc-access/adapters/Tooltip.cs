using System.Collections.Generic;
using System;
using SongsOfConquest.Client.Menu.Tooltip;
using SongsOfConquest.Common.Details;
using SongsOfConquest.Common.Localization;
using UnityEngine;
using SongsOfConquestAccess.Scopes;

namespace SongsOfConquestAccess.Adapters
{
    public sealed class Tooltip
    {
        [ModOwned("an empty answer nobody writes")]
        private static readonly IReadOnlyList<string> EmptyLines = new string[0];
        private readonly Func<IReadOnlyList<string>> _getTextLines;
        private readonly Func<bool> _getIsLong;
        private bool _isLongAsked;
        private bool _isLong;
        // The headings of the rows the control's own readout gives in words of its own, asked when
        // the readout is read (a player can turn the label's part off between reads). Null for every
        // tooltip whose control says none of its rows.
        private Func<IList<string>> _rowsSaidElsewhere;

        public Tooltip(
            Func<IReadOnlyList<string>> getTextLines,
            VisualTooltipMetadata visualMetadata,
            TileInstruction primaryInstruction = TileInstruction.None,
            TileInstruction secondaryInstruction = TileInstruction.None,
            Func<bool> isLong = null)
        {
            _getTextLines = getTextLines;
            VisualMetadata = visualMetadata;
            PrimaryInstruction = primaryInstruction;
            SecondaryInstruction = secondaryInstruction;
            _getIsLong = isLong;
        }

        // Whether the game's own details behind this tooltip are one of its long dossiers
        // (NativeTooltipUtility.IsLongForComponent). Asked once per tooltip instance and remembered:
        // a tooltip wraps one game widget, whose details class does not change under it, and the
        // question is put on every build of every node that points here. A tooltip the mod composed
        // itself is short, so the default is false.
        public bool IsLong
        {
            get
            {
                if (!_isLongAsked)
                {
                    _isLongAsked = true;
                    _isLong = _getIsLong != null && _getIsLong();
                }

                return _isLong;
            }
        }

        // Final tooltip lines after optional adapter enrichment. These are raw
        // localized semantic lines and may still contain native rich-text tags
        // or layout spacing. Focus speech sanitizes them when composing output.
        public IReadOnlyList<string> TextLines
        {
            get { return _getTextLines != null ? _getTextLines() ?? EmptyLines : EmptyLines; }
        }

        /// <summary>Whether the control's readout gives some of these rows itself
        /// (<see cref="WithRowsSaidElsewhere"/>).</summary>
        public bool SaysRowsElsewhere
        {
            get { return _rowsSaidElsewhere != null; }
        }

        /// <summary>The lines the focus readout speaks: <see cref="TextLines"/> without the rows the
        /// control's own readout already gives. The review buffer keeps <see cref="TextLines"/>.
        /// </summary>
        public IReadOnlyList<string> ReadoutLines
        {
            get
            {
                IReadOnlyList<string> lines = TextLines;
                return _rowsSaidElsewhere == null
                    ? lines
                    : DetailsTextUtility.WithoutRows(lines, _rowsSaidElsewhere());
            }
        }

        /// <summary>This tooltip, for a control whose readout gives the rows drawn under
        /// <paramref name="headers"/> in words of its own: a troop label's "7 / 7 health" is the
        /// "Health" row. The headers are the game's own heading text, asked at read time; null or
        /// empty leaves every row in.</summary>
        public Tooltip WithRowsSaidElsewhere(Func<IList<string>> headers)
        {
            Tooltip copy = new Tooltip(
                _getTextLines,
                VisualMetadata,
                PrimaryInstruction,
                SecondaryInstruction,
                _getIsLong);
            copy._rowsSaidElsewhere = headers;
            return copy;
        }

        public VisualTooltipMetadata VisualMetadata { get; private set; }

        // What the game's own instruction rows said a click here would do. Only
        // the map and battle tile adapters classify them; everywhere else both
        // stay None.
        public TileInstruction PrimaryInstruction { get; private set; }

        public TileInstruction SecondaryInstruction { get; private set; }

        /// <summary>This tooltip, drawn without natively selecting its control first (see
        /// <see cref="VisualTooltipMetadata.SelectsComponent"/>), for a control the game treats being
        /// selected as being chosen.</summary>
        public Tooltip ShownWithoutSelecting()
        {
            Tooltip copy = new Tooltip(
                _getTextLines,
                VisualMetadata != null ? VisualMetadata.WithoutSelecting() : null,
                PrimaryInstruction,
                SecondaryInstruction,
                _getIsLong);
            copy._rowsSaidElsewhere = _rowsSaidElsewhere;
            return copy;
        }

        public static Tooltip ForComponent(Component component, ILocalizationHandler localization)
        {
            if (component == null)
            {
                return null;
            }

            return new Tooltip(
                () => NativeTooltipUtility.GetTooltipLinesForComponent(component, localization),
                VisualTooltipMetadata.ForComponent(component),
                isLong: () => NativeTooltipUtility.IsLongForComponent(component));
        }

        public static Tooltip ForComponent(Component component, RectTransform anchor, ILocalizationHandler localization)
        {
            return ForComponent(component, anchor, null, localization);
        }

        public static Tooltip ForComponent(
            Component component,
            RectTransform anchor,
            TooltipAnchor[] anchors,
            ILocalizationHandler localization)
        {
            if (component == null)
            {
                return null;
            }

            return new Tooltip(
                () => NativeTooltipUtility.GetTooltipLinesForComponent(component, localization),
                VisualTooltipMetadata.ForComponent(component, anchor, anchors),
                isLong: () => NativeTooltipUtility.IsLongForComponent(component));
        }

    }

    public sealed class VisualTooltipMetadata
    {
        private VisualTooltipMetadata()
        {
        }

        public VisualTooltipMetadata(ITooltipable mapTooltipable, Vector2 screenPoint, IDetails mapDetails)
        {
            IsMapTooltip = true;
            MapTooltipable = mapTooltipable;
            ScreenPoint = screenPoint;
            MapDetails = mapDetails;
        }

        public Component Component { get; private set; }

        public RectTransform Anchor { get; private set; }

        public TooltipAnchor[] Anchors { get; private set; }

        public ITooltipable MapTooltipable { get; private set; }

        public Vector2 ScreenPoint { get; private set; }

        public IDetails MapDetails { get; private set; }

        public bool IsMapTooltip { get; private set; }

        /// <summary>Whether drawing the tooltip natively selects its component first, which gives
        /// the control the game's own highlight. False where the game takes the selection as a
        /// choice: a world choice card's selection proxy chooses the card.</summary>
        public bool SelectsComponent { get; private set; } = true;

        public VisualTooltipMetadata WithoutSelecting()
        {
            return new VisualTooltipMetadata
            {
                Component = Component,
                Anchor = Anchor,
                Anchors = Anchors,
                MapTooltipable = MapTooltipable,
                ScreenPoint = ScreenPoint,
                MapDetails = MapDetails,
                IsMapTooltip = IsMapTooltip,
                SelectsComponent = false
            };
        }

        public static VisualTooltipMetadata ForComponent(Component component)
        {
            if (component == null)
            {
                return null;
            }

            return new VisualTooltipMetadata
            {
                Component = component
            };
        }

        public static VisualTooltipMetadata ForComponent(Component component, RectTransform anchor)
        {
            return ForComponent(component, anchor, null);
        }

        public static VisualTooltipMetadata ForComponent(Component component, RectTransform anchor, TooltipAnchor[] anchors)
        {
            if (component == null)
            {
                return null;
            }

            return new VisualTooltipMetadata
            {
                Component = component,
                Anchor = anchor,
                Anchors = anchors
            };
        }

    }
}
