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
        // What the control's own readout already gives of this tooltip, asked when the readout is
        // read (a player can turn the label's part off between reads). Null for every tooltip whose
        // control says none of it.
        private Func<SaidElsewhere> _saidElsewhere;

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

        /// <summary>Whether the control's readout gives some of this tooltip itself
        /// (<see cref="WithSaidElsewhere"/>).</summary>
        public bool SaysRowsElsewhere
        {
            get { return _saidElsewhere != null; }
        }

        /// <summary>The lines the focus readout speaks: <see cref="TextLines"/> without what the
        /// control's own readout already gives. The review buffer keeps <see cref="TextLines"/>.
        /// </summary>
        public IReadOnlyList<string> ReadoutLines
        {
            get
            {
                IReadOnlyList<string> lines = TextLines;
                return _saidElsewhere == null ? lines : SaidElsewhere.Without(lines, _saidElsewhere());
            }
        }

        /// <summary>This tooltip, for a control whose readout gives some of it in words of its own:
        /// a troop label's "7 / 7 health" is the "Health" row, a troop row's "Hunters, 1 / 50" is the
        /// "Hunter" title. Asked at read time; null says nothing is given.</summary>
        public Tooltip WithSaidElsewhere(Func<SaidElsewhere> said)
        {
            // Asks this tooltip whether it is long rather than asking the game again: a screen may
            // wrap the same tooltip on every build, and the answer is this one's to remember.
            Tooltip original = this;
            Tooltip copy = new Tooltip(
                _getTextLines,
                VisualMetadata,
                PrimaryInstruction,
                SecondaryInstruction,
                () => original.IsLong);
            copy._saidElsewhere = said;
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
            copy._saidElsewhere = _saidElsewhere;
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
