using System;
using System.Collections.Generic;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.UI.Graph;
using UnityEngine;
using SongsOfConquestAccess.Scopes;

namespace SongsOfConquestAccess.UI
{
    /// <summary>
    /// Factories for the control descriptions screens hand to the graph builder. A screen says what
    /// a control is and how to work it; everything about how that reads aloud lives here, so two
    /// screens with a button announce it identically.
    ///
    /// Every piece of text is a delegate, resolved at speak time, never a captured string: a graph is
    /// rebuilt from live game state on every operation, and a control that cached its label would go
    /// on announcing the state the game was in when the screen was first built.
    ///
    /// Every factory takes the same cross-cutting parameters (enabled, tooltip, details), even where
    /// a kind rarely uses one: a factory whose signature omits a concern loses it screen by screen.
    /// </summary>
    public static class GraphNodes
    {
        /// <summary>The control's name - always the first part, so the path diff can tell when a
        /// container's label merely repeats the control inside it.</summary>
        public static NodeAnnouncement LabelPart(Func<string> label)
        {
            return new NodeAnnouncement(label, kind: AnnouncementKinds.Label);
        }

        /// <summary>Speaks only while the control is unavailable, and watched live so a control that
        /// becomes available under the cursor says so. The word is "unavailable", the state word
        /// Endless Space 2 Access uses (owner ruling 2026-09-06: the graph screens take ES2's role
        /// and state words exactly).</summary>
        public static NodeAnnouncement DisabledPart(Func<bool> enabled)
        {
            return new NodeAnnouncement(
                () => enabled == null || enabled() ? null : ModText.Get(ModStrings.UI.StatusUnavailable),
                live: true,
                kind: AnnouncementKinds.Enabled);
        }

        /// <summary>Which one of a set of alternatives is in force. Only the chosen one says anything,
        /// which is the silence a tab bar keeps and is also what lets focus entering the group land on
        /// the alternative already chosen rather than at the top of the list.</summary>
        public static NodeAnnouncement SelectedPart(Func<bool> selected)
        {
            return new NodeAnnouncement(
                () => selected != null && selected() ? ModText.Get(ModStrings.UI.Selected) : null,
                live: true,
                kind: AnnouncementKinds.Selected);
        }

        /// <summary>What the control currently holds, watched live by default so a value the game
        /// changes on its own speaks under the cursor.</summary>
        public static NodeAnnouncement ValuePart(Func<string> value, bool watch = true)
        {
            return new NodeAnnouncement(value, live: watch, kind: AnnouncementKinds.Value);
        }

        /// <summary>
        /// How a tooltip reaches the player, decided from the tooltip itself so no screen has to
        /// guess and no two screens can disagree.
        ///
        /// The line is drawn where the game itself draws it: a LONG tooltip is one whose details
        /// object is one of the game's dossier classes - a troop's or a wielder's, the stat blocks
        /// the player walks at their own pace - and a SHORT one is everything else, the sentence or
        /// two that explains the control, which is exactly what saying it outright is for. Short is
        /// always announced. Long is announced only for a player who asked for it
        /// (<see cref="ModSettings.ReadLongTooltips"/>); otherwise it is
        /// <see cref="TooltipMode.Indicate"/> - the review buffer alone, which holds every tooltip
        /// whatever this answers.
        ///
        /// The answer is fixed into the section when the node is built (the engine's
        /// <c>NodeSection.Mode</c> is a field), so a cache that keeps built nodes across frames keeps
        /// <see cref="ModeKey"/> with its own key and builds again when it moves.
        /// </summary>
        public static TooltipMode ModeFor(Tooltip tooltip)
        {
            try
            {
                if (tooltip == null)
                {
                    return TooltipMode.None;
                }

                return tooltip.IsLong && !ModeKey
                    ? TooltipMode.Indicate
                    : TooltipMode.Announce;
            }
            catch (Exception e)
            {
                // Logged ONCE. The question is put for every tooltip-bearing node that is declared,
                // so a widget whose details read throws would write a line a frame; and the answer
                // that matters - the tooltip stays in the review buffer and out of the readout - is
                // the same whether or not anybody reads the log.
                if (!_modeFailureLogged)
                {
                    _modeFailureLogged = true;
                    SocAccessMod.Instance?.LogWarning("tooltip: deciding how loudly a tooltip reads threw: " + e);
                }

                return TooltipMode.None;
            }
        }

        [ModOwned("a warning logged once")]
        private static bool _modeFailureLogged;

        /// <summary>Everything <see cref="ModeFor"/> reads besides the tooltip: the player's Read
        /// long tooltips setting. A cache of built nodes (<see cref="SheetSnapshot"/>,
        /// <see cref="NodeMemo"/>, <see cref="TroopHudRows"/>) keeps this with its key, because a
        /// node kept from before the setting moved would go on reading its tooltip the old way.
        /// </summary>
        public static bool ModeKey
        {
            get { return ModSettings.ReadLongTooltips; }
        }

        /// <summary>
        /// A control's tooltip as a declared SECTION - the single place it is written down, from which
        /// the engine derives what the review buffer holds and what the focus readout says about it.
        ///
        /// The mode is the tooltip's own (<see cref="ModeFor"/>), never a screen's choice. The section
        /// also marks the node as pointing at a tooltip, which is what makes focus draw the game's own
        /// tooltip window for it. Null when there is no tooltip.
        /// </summary>
        public static NodeSection TooltipSection(Tooltip tooltip)
        {
            if (tooltip == null)
            {
                return null;
            }

            Tooltip it = tooltip;
            return NodeSection.Derived(
                () => SpokenLines.Of(it.TextLines),
                ModeFor(it),
                () => it.VisualMetadata != null,
                it,
                spoken: it.SaysRowsElsewhere ? (Func<IList<string>>)(() => SpokenLines.Of(it.ReadoutLines)) : null);
        }

        /// <summary>
        /// The declared sections of a control, in the order they read: what the control DRAWS beyond
        /// its readout first, then its tooltip. Null when there is neither of them, which is a
        /// complete declaration - the buffer still has the control's own readout.
        /// </summary>
        public static IList<NodeSection> Sections(Func<IList<string>> details, Tooltip tooltip)
        {
            List<NodeSection> list = null;
            Add(ref list, NodeSection.Buffer(details == null ? null : (Func<IList<string>>)(() => SpokenLines.Of(details()))));
            Add(ref list, TooltipSection(tooltip));
            return list;
        }

        /// <summary>A control the player activates. An unavailable one stays focusable and readable
        /// and simply swallows the activation.</summary>
        public static NodeVtable Button(
            Func<string> label,
            Action activate,
            Func<bool> enabled = null,
            Tooltip tooltip = null,
            Func<IList<string>> details = null)
        {
            NodeVtable vtable = new NodeVtable
            {
                ControlType = ControlTypes.Button,
                Announcements = Parts(label, enabled),
                Sections = Sections(details, tooltip),
                OnActivate = Guarded(activate, enabled),
            };
            Aim(vtable, tooltip);
            return vtable;
        }

        /// <summary>One of a menu page's own drawn buttons, declared straight onto the builder: a
        /// button the game is not drawing is not in the tree at all, a drawn but disabled one stays
        /// and says so, and arriving on it moves the game's own selection onto it so the page looks
        /// where the cursor is. A page whose buttons carry a tooltip, or which shows the cursor its
        /// own way, passes them.</summary>
        public static void MenuButton(
            GraphBuilder builder,
            string key,
            IMenuButtonAdapter button,
            Tooltip tooltip = null,
            Action onFocusVisual = null)
        {
            if (button == null || button.Button == null || !button.IsVisible())
            {
                return;
            }

            NodeVtable vtable = Button(button.GetLabel, () => button.Activate(), button.IsEnabled, tooltip);
            vtable.OnFocusVisual = onFocusVisual ?? (() => NativeSelectionUtility.Select(button.Button));
            builder.AddItem(new DrawnNode(ControlId.For(button.Button, key), vtable, button.Button));
        }

        /// <summary>A HUD BUTTON WITH NO WIDGET THE SCREEN CAN KEY ON, declared straight onto the
        /// builder from its structural key alone: the adventure map's and the battle HUD's command
        /// buttons, which the mod reads off a panel the game rebinds rather than off one object per
        /// button. A button the game is not drawing is not in the tree at all; a drawn but disabled
        /// one stays and says so.</summary>
        public static void SyntheticButton(
            GraphBuilder builder,
            string key,
            bool drawn,
            Func<string> label,
            Action activate,
            Func<bool> enabled = null,
            Tooltip tooltip = null,
            Action onFocusVisual = null)
        {
            if (!drawn)
            {
                return;
            }

            NodeVtable vtable = Button(label, activate, enabled, tooltip);
            vtable.OnFocusVisual = onFocusVisual;
            builder.AddItem(new SyntheticNode(ControlId.Structural(key), vtable));
        }

        /// <summary>THE WINDOW'S OWN CLOSE CONTROL, over the cross the game draws: in the tree only
        /// while the game is drawing it, named by the mod because the icon carries no text of its
        /// own, and arriving on it moves the game's own selection onto it so the window looks where
        /// the cursor is. A screen whose close has a tooltip, an enabled state or a native focus call
        /// passes them.</summary>
        public static void DrawnClose(
            GraphBuilder builder,
            string key,
            Component close,
            Func<bool> isVisible,
            Action activate,
            Func<bool> enabled = null,
            Tooltip tooltip = null,
            Action onFocusVisual = null)
        {
            if (close == null || (isVisible != null && !isVisible()))
            {
                return;
            }

            NodeVtable vtable = Button(() => ModText.Get(ModStrings.Screens.Close), activate, enabled, tooltip);
            vtable.OnFocusVisual = onFocusVisual ?? (() => NativeSelectionUtility.Select(close));
            builder.AddItem(new DrawnNode(ControlId.For(close, key), vtable, close));
        }

        /// <summary>A CLOSE THE MOD OWNS, for a window that draws no cross of its own: the mouse
        /// leaves it by clicking the blocker behind it or by picking something on it, so the way out
        /// the keyboard needs is a node with nothing under it, running the game's own hide. The marker
        /// is the screen's, so the id is that screen's.</summary>
        public static void ModClose(GraphBuilder builder, string key, object marker, Action close)
        {
            builder.AddItem(new SyntheticNode(
                ControlId.For(marker, key),
                Button(() => ModText.Get(ModStrings.Screens.Close), close)));
        }

        /// <summary>A FIGURE THE GAME DREW BESIDE A LINE, as that line's value: the amount at the
        /// right of a troop row, the tier on an owned entity. A line the game wrote no figure on says
        /// nothing beyond its name. The text is read once, here, because it is what the game had
        /// written when the line was built.</summary>
        public static void AddValue(NodeVtable vtable, string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            string text = value;
            vtable.Announcements.Add(ValuePart(() => text, watch: false));
        }

        /// <summary>ONE LINE OF A PANE'S OWN TEXT, over a subject the screen holds because the menu
        /// draws the text into a mesh it rebinds rather than into a row of its own. A line the pane
        /// has written nothing into is not in the tree, so a page that has not filled it in yet
        /// contributes no empty row.</summary>
        public static void TextLine(
            GraphBuilder builder,
            object marker,
            string key,
            Func<string> text,
            Tooltip tooltip = null)
        {
            if (string.IsNullOrWhiteSpace(text()))
            {
                return;
            }

            builder.AddItem(new SyntheticNode(ControlId.For(marker, key), Text(text, null, tooltip)));
        }

        /// <summary>A container the player expands and collapses. Declare it with the builder's
        /// BeginGroup, which stamps the expanded state and parents the children onto it. A group
        /// that is also a button (opening it is what clicking it does) takes an activation too.</summary>
        public static NodeVtable Group(
            Func<string> label,
            Action activate = null,
            Func<bool> enabled = null,
            Tooltip tooltip = null,
            Func<IList<string>> details = null)
        {
            NodeVtable vtable = new NodeVtable
            {
                ControlType = ControlTypes.Group,
                Announcements = Parts(label, enabled),
                Sections = Sections(details, tooltip),
                OnActivate = activate == null ? null : Guarded(activate, enabled),
            };
            Aim(vtable, tooltip);
            return vtable;
        }

        /// <summary>A line the player reads but does not work. No role word: there is no control
        /// here to name.</summary>
        public static NodeVtable Text(
            Func<string> label,
            Func<IList<string>> details = null,
            Tooltip tooltip = null)
        {
            NodeVtable vtable = new NodeVtable
            {
                ControlType = ControlTypes.Text,
                Announcements = new List<NodeAnnouncement> { LabelPart(label) },
                Sections = Sections(details, tooltip),
            };
            Aim(vtable, tooltip);
            return vtable;
        }

        /// <summary>
        /// A body of free text the game may have broken into paragraphs - a story, a tutorial page, a
        /// dialog's message, a card's description.
        ///
        /// One node, one part per paragraph (owner ruling 2026-09-07): spoken they read as the one
        /// body, joined by the announcer's part separator, and in the review buffer they are one line
        /// per paragraph and nothing else. Declaring the same text as a details section as well would
        /// put the joined copy in the buffer on top of the paragraphs, so a screen using this must not.
        ///
        /// The paragraphs are resolved from <paramref name="lines"/> once per NODE and never captured
        /// across builds: the text a screen shows can change under it and the graph is rebuilt every
        /// frame, so the body is read afresh on every frame. Within the one node the part count and
        /// the parts come from the same reading, so they cannot disagree.
        /// </summary>
        /// <param name="live">Whether the paragraphs are WATCHED: a text the game replaces in place under
        /// a still cursor (a dialogue's next line) is then read again by the live watch.</param>
        public static NodeVtable Paragraphs(Func<IList<string>> lines, Tooltip tooltip = null, bool live = false)
        {
            ParagraphBody body = new ParagraphBody(lines);
            NodeVtable vtable = Text(() => body.At(0), tooltip: tooltip);
            if (live && vtable.Announcements.Count > 0)
            {
                vtable.Announcements[0].Live = true;
            }

            AddParagraphs(vtable, body, 1, live);
            return vtable;
        }

        /// <summary>The same body of text where it is something a CONTROL draws beside its name - a
        /// card's description, a summary's blurb - appended to that control's own readout as one part
        /// per paragraph, rather than declared as a node or a section of its own.</summary>
        public static void ParagraphParts(NodeVtable vtable, Func<IList<string>> lines, bool live = false)
        {
            AddParagraphs(vtable, new ParagraphBody(lines), 0, live);
        }

        /// <summary>
        /// Free text the player types into the game's own editor. Activating it is the request for
        /// the keyboard; the handover itself, the words on the way in and out and the echo of what is
        /// typed all belong to <see cref="GameTextEditor"/>.
        ///
        /// <paramref name="value"/> reports null while the game holds the keyboard: the mod is
        /// already speaking the keys as they land, and re-reading the whole field on top of them
        /// buries them. It is NOT watched live for the same reason - the only thing a watch could
        /// ever catch is the field's text reappearing as the edit ends, which the editor has just
        /// said itself ("edited", then the text), or, on a cancel, the text the player already knows
        /// is back (measured on the join-game popup: the watch read "ABCDE" straight after
        /// "Cancelled", 2026-09-06).
        /// </summary>
        public static NodeVtable EditField(
            Func<string> label,
            Func<string> value,
            Action edit,
            Func<bool> enabled = null,
            Tooltip tooltip = null,
            Func<IList<string>> details = null)
        {
            List<NodeAnnouncement> parts = Parts(label, enabled);
            parts.Add(ValuePart(value, watch: false));
            NodeVtable vtable = new NodeVtable
            {
                ControlType = ControlTypes.EditField,
                Announcements = parts,
                Sections = Sections(details, tooltip),
                OnActivate = Guarded(edit, enabled),
            };
            Aim(vtable, tooltip);
            return vtable;
        }

        /// <summary>
        /// A setting the player turns on and off. Its state is both announced live - so a box the game
        /// ticks on the player's behalf says so - and spoken immediately after a toggle, which is what
        /// makes holding the key down readable.
        ///
        /// <paramref name="value"/> is a number the box itself DRAWS beside its tick, and reads before
        /// the state, in the order the box is read on screen.
        ///
        /// A box that is REFUSING says nothing at all: see <see cref="ActedState"/>.
        /// </summary>
        public static NodeVtable Checkbox(
            Func<string> label,
            Func<bool> state,
            Action toggle,
            Func<bool> enabled = null,
            Tooltip tooltip = null,
            Func<IList<string>> details = null,
            Func<string> value = null)
        {
            Func<string> stateText = () => ModText.Get(
                state != null && state() ? ModStrings.UI.StatusChecked : ModStrings.UI.StatusNotChecked);

            List<NodeAnnouncement> parts = Parts(label, enabled);
            if (value != null)
            {
                parts.Add(ValuePart(value));
            }

            parts.Add(ValuePart(stateText));
            NodeVtable vtable = new NodeVtable
            {
                ControlType = ControlTypes.Checkbox,
                Announcements = parts,
                Sections = Sections(details, tooltip),
                StateText = ActedState(stateText, enabled),
                OnActivate = Guarded(toggle, enabled),
            };
            Aim(vtable, tooltip);
            return vtable;
        }

        /// <summary>A value the player moves along a range with Left and Right, and by a coarse step
        /// with the same arrows held with Shift. <paramref name="valueText"/> is already in the form
        /// the player should hear it - a percentage, a count, a number of seconds - because only the
        /// screen knows what the number means.
        ///
        /// <paramref name="activate"/> is what Enter does where the row draws a way to type the
        /// number instead of sliding to it; it takes the same guard as the arrows, so a refusing
        /// slider refuses it too. A slider without one has no activation at all.</summary>
        public static NodeVtable Slider(
            Func<string> label,
            Func<string> valueText,
            Action<int, bool> adjust,
            Func<bool> enabled = null,
            Tooltip tooltip = null,
            Func<IList<string>> details = null,
            Action activate = null)
        {
            List<NodeAnnouncement> parts = Parts(label, enabled);
            parts.Add(ValuePart(valueText));
            NodeVtable vtable = new NodeVtable
            {
                ControlType = ControlTypes.Slider,
                Announcements = parts,
                Sections = Sections(details, tooltip),
                StateText = ActedState(valueText, enabled),
                OnActivate = activate != null ? Guarded(activate, enabled) : null,
                // Declared even while the slider is refusing, so Left and Right stay the slider's keys
                // rather than quietly turning back into navigation on a control that looks exactly like
                // the one beside it.
                OnAdjust = (sign, large) =>
                {
                    if (enabled != null && !enabled())
                    {
                        return;
                    }

                    if (adjust != null)
                    {
                        adjust(sign, large);
                    }
                },
            };
            Aim(vtable, tooltip);
            return vtable;
        }

        /// <summary>
        /// One of a set where exactly one is in force and picking is not yet doing - the game's own
        /// select-then-confirm model.
        ///
        /// Only the chosen one says so, which is the silence a tab bar keeps and is what lets focus
        /// entering the group land on the choice already made rather than at the top of the list.
        /// Activating says "selected" at once, interrupting: unlike a checkbox there is no other
        /// state the keypress could have produced, and the player needs to hear that it took.
        /// </summary>
        public static NodeVtable Radio(
            Func<string> label,
            Func<bool> selected,
            Action choose,
            Func<bool> enabled = null,
            Tooltip tooltip = null,
            Func<IList<string>> details = null)
        {
            Func<string> chosen = () => selected != null && selected() ? ModText.Get(ModStrings.UI.Selected) : null;
            List<NodeAnnouncement> parts = Parts(label, enabled);
            parts.Insert(1, SelectedPart(selected));
            NodeVtable vtable = new NodeVtable
            {
                ControlType = ControlTypes.RadioButton,
                Announcements = parts,
                Sections = Sections(details, tooltip),
                StateText = ActedState(chosen, enabled),
                OnActivate = Guarded(choose, enabled),
            };
            Aim(vtable, tooltip);
            return vtable;
        }

        /// <summary>A setting chosen from a list the control opens. Activating it is the screen's
        /// business - what the list is and how it is navigated belongs to whoever declared it.</summary>
        public static NodeVtable ComboBox(
            Func<string> label,
            Func<string> valueText,
            Action open,
            Func<bool> enabled = null,
            Tooltip tooltip = null,
            Func<IList<string>> details = null)
        {
            List<NodeAnnouncement> parts = Parts(label, enabled);
            parts.Add(ValuePart(valueText));
            NodeVtable vtable = new NodeVtable
            {
                ControlType = ControlTypes.ComboBox,
                Announcements = parts,
                Sections = Sections(details, tooltip),
                StateText = ActedState(valueText, enabled),
                OnActivate = Guarded(open, enabled),
            };
            Aim(vtable, tooltip);
            return vtable;
        }

        /// <summary>One page of a screen. Only the showing tab says it is selected, and saying nothing
        /// is how the rest stay quiet - which is also what lets focus entering the tab bar land on the
        /// page the player is actually looking at rather than on the first tab.
        ///
        /// How a tab is switched to is the screen's business: set <c>OnActivate</c> on the returned
        /// vtable where the game needs a click, leave it unset for a bar that changes page on focus.
        /// </summary>
        public static NodeVtable Tab(
            Func<string> label,
            Func<bool> selected,
            Func<bool> enabled = null,
            Tooltip tooltip = null,
            Func<IList<string>> details = null)
        {
            List<NodeAnnouncement> parts = Parts(label, enabled);
            parts.Add(SelectedPart(selected));
            NodeVtable vtable = new NodeVtable
            {
                ControlType = ControlTypes.Tab,
                Announcements = parts,
                Sections = Sections(details, tooltip),
            };
            Aim(vtable, tooltip);
            return vtable;
        }

        /// <summary>A TMP TEXT BOX THE MOD HANDS THE KEYBOARD TO, as a node over the box itself: mod.io
        /// draws its own TMP fields rather than the game's, and the editing contract is the same one
        /// <see cref="GameTextEditor"/> runs everywhere. A box the panel is not drawing is not in the
        /// tree. The label is whatever the panel writes beside it, usually the box's own placeholder.
        ///
        /// Arriving puts the game's own selection on the box. Measured on the search filter panel:
        /// without it, an activation that follows a row whose focus visual selected one of mod.io's
        /// own controls selects the box but never makes it FOCUSED, and the edit ends in silence.
        /// </summary>
        public static void TmpEditField(
            GraphBuilder builder,
            string key,
            TMPro.TMP_InputField field,
            Func<string> label,
            GameTextEditor editor)
        {
            if (field == null || !field.gameObject.activeInHierarchy)
            {
                return;
            }

            NodeVtable vtable = EditField(
                label,
                () => editor.Editing ? null : field.text,
                () => editor.Request(field),
                () => field.interactable);
            vtable.OnFocusVisual = () => NativeSelectionUtility.Select(field);
            builder.AddItem(new DrawnNode(ControlId.For(field, key), vtable, field));
        }

        /// <summary>A TAB WHOSE FOCUS IS THE SWITCH, which is what a tab bar the game drives by
        /// selection is: walking onto a tab turns its page on. The guard makes re-focusing the showing
        /// tab a no-op, so re-entering the bar does not restart the page or move a native selection
        /// the game has put inside it; pressing it does the same switch.</summary>
        public static NodeVtable SwitchingTab(
            Func<string> label,
            Func<bool> selected,
            Action select,
            Func<bool> enabled = null)
        {
            NodeVtable vtable = Tab(label, selected, enabled);
            vtable.OnFocusVisual = () =>
            {
                if (!selected())
                {
                    select();
                }
            };
            vtable.OnActivate = select;
            return vtable;
        }

        /// <summary>One entry of a list the player has opened to pick from. It carries no role word:
        /// the control that opened the list has just been read as the combo box it is, and repeating
        /// "list item" on every entry of a twenty-line list only slows the reading down. The entry the
        /// list is currently set to says so, which is also how focus lands on it.</summary>
        public static NodeVtable Choice(
            Func<string> label,
            Func<bool> selected,
            Action choose,
            Func<bool> enabled = null,
            Func<IList<string>> details = null,
            Tooltip tooltip = null)
        {
            List<NodeAnnouncement> parts = Parts(label, enabled);
            parts.Insert(1, SelectedPart(selected));
            NodeVtable vtable = new NodeVtable
            {
                Announcements = parts,
                Sections = Sections(details, tooltip),
                OnActivate = Guarded(choose, enabled),
            };
            Aim(vtable, tooltip);
            return vtable;
        }

        /// <summary>
        /// Keep a control's tooltip in the review buffer but stop the game's own tooltip being DRAWN
        /// for it.
        ///
        /// Drawing a tooltip means <c>NativeTooltipUtility.ShowTooltipForComponent</c>, which SELECTS
        /// the component the tooltip hangs on - for a text row, the row's own label - and that
        /// selection takes the keyboard straight back off the field the player just asked to type in.
        /// Measured 2026-09-06 on the lobby's game settings: with the tooltip aimed, the field never
        /// reported focus and the edit ended in silence; with it cleared, the same keys answered
        /// "standing down" and the edit ended properly. Only an EDIT control needs this; nothing else
        /// competes with the game for the keyboard.
        /// </summary>
        public static void DoNotDrawTooltip(NodeVtable vtable)
        {
            if (vtable != null)
            {
                vtable.PointsAt = null;
            }
        }

        /// <summary>
        /// THE RAISING HALF: what the navigator draws the game's own tooltip for when focus lands on
        /// this node. Written down beside the content (<see cref="NodeVtable.PointsAt"/>) rather than
        /// hidden in a closure, so the tooltip actions menu and the dev dump can ask the node which
        /// tooltip it points at. Every factory goes through here.
        /// </summary>
        public static void Aim(NodeVtable vtable, Tooltip tooltip)
        {
            if (vtable == null || tooltip == null)
            {
                return;
            }

            Tooltip it = tooltip;
            vtable.PointsAt = () => it;
        }

        // The other half of the swallow: what the control reports right after the player acted on it,
        // which for a refused action is nothing at all. Re-reading the state after a keypress that
        // changed nothing is heard as the keypress having worked ("not checked" from a box that would
        // not untick), and a refusal word here would be the second "unavailable" in a row - the player
        // heard the first on focus.
        private static Func<string> ActedState(Func<string> state, Func<bool> enabled)
        {
            if (state == null || enabled == null)
            {
                return state;
            }

            return () => enabled() ? state() : null;
        }

        // The swallow every unavailable control shares: it stays focusable and readable, and the
        // action goes nowhere.
        private static Action Guarded(Action action, Func<bool> enabled)
        {
            return () =>
            {
                if (enabled != null && !enabled())
                {
                    return;
                }

                if (action != null)
                {
                    action();
                }
            };
        }

        // One part per paragraph from the given index on, each reading its own paragraph from the body.
        private static void AddParagraphs(NodeVtable vtable, ParagraphBody body, int first, bool live)
        {
            int count = body.Count;
            for (int i = first; i < count; i++)
            {
                int index = i;
                vtable.Announcements.Add(ValuePart(() => body.At(index), watch: live));
            }
        }

        /// <summary>
        /// One resolution of a paragraph body per NODE, shared by the count taken while the node is
        /// declared and by every paragraph part read from it afterwards.
        ///
        /// A node is made by the build and thrown away with it, so a body is still resolved once a
        /// frame and a live paragraph is still re-read on every one of them. What goes away is the
        /// re-resolving WITHIN a frame: a six-paragraph node resolved its lines thirteen times in the
        /// frame it was read - one for the count, six for the focus readout, six for the review
        /// buffer - and six more again when it was watched live.
        /// </summary>
        private sealed class ParagraphBody
        {
            private readonly Func<IList<string>> _lines;
            private IList<string> _list;
            private bool _read;

            public ParagraphBody(Func<IList<string>> lines)
            {
                _lines = lines;
            }

            public int Count
            {
                get
                {
                    IList<string> list = List;
                    return list != null ? list.Count : 0;
                }
            }

            // Paragraph index of the body: null past its end, and an empty body makes an empty label.
            public string At(int index)
            {
                IList<string> list = List;
                return list != null && index < list.Count ? list[index] : null;
            }

            private IList<string> List
            {
                get
                {
                    if (!_read)
                    {
                        _read = true;
                        _list = _lines != null ? _lines() : null;
                    }

                    return _list;
                }
            }
        }

        // The readout every control here is built from: what it is called and whether it is refusing.
        private static List<NodeAnnouncement> Parts(Func<string> label, Func<bool> enabled)
        {
            return new List<NodeAnnouncement> { LabelPart(label), DisabledPart(enabled) };
        }

        private static void Add(ref List<NodeSection> list, NodeSection section)
        {
            if (section == null)
            {
                return;
            }

            if (list == null)
            {
                list = new List<NodeSection>(3);
            }

            list.Add(section);
        }
    }
}
