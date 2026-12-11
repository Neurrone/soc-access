using System;
using System.Collections.Generic;
using SongsOfConquest.Client.Adventure.UI;
using SongsOfConquest.Common;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.UI.Graph;
using DropResult = SongsOfConquestAccess.UI.Graph.DropResult;
using NativeDropResult = SongsOfConquestAccess.Adapters.DropResult;
using SongsOfConquestAccess.Scopes;

namespace SongsOfConquestAccess.UI
{
    /// <summary>
    /// A wielder's artifacts as rows - the equipment stop and the backpack stop every screen that
    /// draws an <c>InventoryHUD</c> puts up, a CONTRIBUTOR rather than a screen, as
    /// <see cref="TroopHudRows"/> is for the army.
    ///
    /// EVERY GESTURE ON AN ARTIFACT IS THE GAME'S OWN CLICK, delivered into the button the game hangs
    /// its handlers on (<c>InventoryArtifactMovable</c>'s <c>UIButton</c>), so the game's own rules
    /// decide what happens. Enter is the left click and Backslash the right one; the Ctrl chords are
    /// further bindings of those same two actions, because the game's handlers read the physical Ctrl
    /// for themselves. WHAT the clicks then do is the screen's business to say, which is why the
    /// hints are the caller's: on the sheet the left click is inert and Ctrl and the right click
    /// destroy, and in the market the left click selects the artifact for sale and Ctrl and the right
    /// click sell it.
    ///
    /// A SLOT IS A BUTTON ONLY WHERE ENTER DOES SOMETHING (owner ruling 2026-09-08): the market's
    /// occupied slots, whose left click the game answers. Every other slot - the sheet's and the
    /// trade's, and an empty one anywhere - is a line, with the same carry, drop and right-click
    /// gestures on it; those never needed the role.
    ///
    /// TWO-HANDERS: when the artifact in the main hand takes both hands, the game draws a ghost of it
    /// in the off hand, and the Main Hand and Off Hand nodes become ONE node carrying the game's own
    /// name for that slot ("Both Hands"). It picks up from the main hand, and a drop on it goes to the
    /// main hand except for an artifact that fits the off hand ALONE, which is the game's own
    /// right-click resolution copied for this one merged node.
    /// </summary>
    public static class ArtifactSlotNodes
    {
        /// <summary>What is carried between artifact slots.</summary>
        public const string ArtifactCargo = "artifact";

        /// <summary>The noise the game itself makes when a drag of an artifact begins
        /// (<c>InventoryArtifactMovable.OnBeginDrag</c>).</summary>
        public const string PickUpSound = "Adventure_InventoryPickupArtifact";

        /// <summary>The sentences a screen says about an occupied slot, in the order they read. The
        /// screen writes them because only it knows what the game's two clicks mean on it.</summary>
        public delegate void SlotHints(NodeVtable vtable, InventorySlotInfo slot);

        /// <summary>
        /// One wielder column's nodes, held between builds by the SCREEN that draws the column - a
        /// page with two wielders on it owns two of these. Adapters may not hold graph concepts, so
        /// this is the screen's field and is passed in.
        ///
        /// A slot's node is a vtable, five closures, a key string and, on an occupied slot, its usage
        /// hints; every one of them reads the game when it is READ, so rebuilding them for a column
        /// whose slots have not moved bought nothing but the allocation. The adapter already answers
        /// with the same list while the game's own inventory is unchanged
        /// (<see cref="SlotSnapshot{T}"/>), so that list's identity is the key - plus, for the equipment,
        /// the two-hander answer, because it decides whether the two hands are one node or two.
        ///
        /// On a hit the contributor re-adds the same declarations: the context, the row and the
        /// positions are the builder's business and still run every frame.
        /// </summary>
        [Scoped(ContextPart.Subject)]
        public sealed class Column
        {
            private object _equipmentSlots;

            private bool _equipmentMerged;

            private List<NodeDeclaration> _equipmentNodes;

            private object _inventorySlots;

            private List<NodeDeclaration> _inventoryNodes;

            /// <summary>The equipment nodes built for exactly this slot list and this two-hander
            /// answer, or null where either has changed since.</summary>
            public List<NodeDeclaration> EquipmentNodes(IReadOnlyList<InventorySlotInfo> slots, bool merged)
            {
                return _equipmentNodes != null && ReferenceEquals(_equipmentSlots, slots) && _equipmentMerged == merged
                    ? _equipmentNodes
                    : null;
            }

            /// <summary>Hold these equipment nodes for that list and that answer.</summary>
            public void KeepEquipment(IReadOnlyList<InventorySlotInfo> slots, bool merged, List<NodeDeclaration> nodes)
            {
                _equipmentSlots = slots;
                _equipmentMerged = merged;
                _equipmentNodes = nodes;
            }

            /// <summary>The backpack nodes built for exactly this cell list, or null where it has
            /// changed since.</summary>
            public List<NodeDeclaration> InventoryNodes(IReadOnlyList<InventorySlotInfo> cells)
            {
                return _inventoryNodes != null && ReferenceEquals(_inventorySlots, cells)
                    ? _inventoryNodes
                    : null;
            }

            /// <summary>Hold these backpack nodes for that list.</summary>
            public void KeepInventory(IReadOnlyList<InventorySlotInfo> cells, List<NodeDeclaration> nodes)
            {
                _inventorySlots = cells;
                _inventoryNodes = nodes;
            }

            private string _autoArrangeRaw;

            private string _autoArrangeClean;

            /// <summary>The auto-arrange caption as one spoken line: game text written for a
            /// renderer, whose rich-text tags and mouse-button icons are not words. Cleaned once per
            /// wording rather than per build, because it is the same localized line every time and
            /// cleaning it runs three regexes. Per column, so two backpacks on one page cannot take
            /// turns evicting each other's answer.</summary>
            public string OneLine(string raw)
            {
                if (_autoArrangeClean == null || !string.Equals(raw, _autoArrangeRaw, StringComparison.Ordinal))
                {
                    _autoArrangeRaw = raw;
                    _autoArrangeClean = SpokenLines.First(raw);
                }

                return _autoArrangeClean;
            }
        }

        /// <summary>The game's own drag noise, for the keyboard's carry. Called on every build but
        /// made once per load: the delegates are over this assembly and must not outlive it, and
        /// <c>CarrySounds.Reset</c> on Stop is what ends them; the next build after one asks again.
        /// </summary>
        public static void RegisterSounds()
        {
            if (!CarrySounds.Has(ArtifactCargo))
            {
                CarrySounds.Register(ArtifactCargo, () => NativeSoundUtility.PostEvent(PickUpSound), null);
            }
        }

        /// <summary>The equipment column, under the game's own caption or the one the caller composed
        /// (a page with two wielders on it names each column after its owner): one node per drawn
        /// slot, with the two hands merged into one where the main hand holds a two-hander.</summary>
        public static void Equipment(
            GraphBuilder builder,
            IArtifactSlots slots,
            string keyPrefix,
            SlotHints hints,
            Column column,
            string caption = null)
        {
            IReadOnlyList<InventorySlotInfo> drawn = slots == null ? null : slots.GetEquipmentSlots();
            if (builder == null || drawn == null || drawn.Count == 0)
            {
                return;
            }

            bool merged = slots.IsMainHandTwoHanded();
            List<NodeDeclaration> nodes = column == null ? null : column.EquipmentNodes(drawn, merged);
            if (nodes == null)
            {
                nodes = new List<NodeDeclaration>(drawn.Count);
                InventorySlotInfo mainHand = Find(drawn, InventorySlot.MainHand);
                InventorySlotInfo offHand = Find(drawn, InventorySlot.OffHand);
                for (int i = 0; i < drawn.Count; i++)
                {
                    InventorySlotInfo slot = drawn[i];
                    if (merged && slot.Slot == InventorySlot.OffHand)
                    {
                        // The game draws a ghost of the two-hander here; the one node below stands
                        // for both hands.
                        continue;
                    }

                    if (merged && slot.Slot == InventorySlot.MainHand)
                    {
                        AddSlot(nodes, slots, mainHand, keyPrefix + ":equipment/both-hands", slots.BothHandsSlotName, offHand, hints);
                        continue;
                    }

                    AddSlot(nodes, slots, slot, keyPrefix + ":equipment/" + slot.Slot, slot.SlotName, null, hints);
                }

                if (column != null)
                {
                    column.KeepEquipment(drawn, merged, nodes);
                }
            }

            builder.PushContext(caption ?? slots.EquipmentLabel);
            for (int i = 0; i < nodes.Count; i++)
            {
                builder.AddItem(nodes[i]);
            }

            builder.PopContext();
        }

        /// <summary>The backpack, under the game's own caption or the one the caller composed:
        /// auto-arrange, then one node per drawn cell.</summary>
        public static void Inventory(
            GraphBuilder builder,
            IArtifactSlots slots,
            string keyPrefix,
            SlotHints hints,
            object autoArrangeMarker,
            Column column,
            string caption = null)
        {
            IReadOnlyList<InventorySlotInfo> cells = slots == null ? null : slots.GetBackpackSlots();
            if (builder == null || cells == null)
            {
                return;
            }

            List<NodeDeclaration> nodes = column == null ? null : column.InventoryNodes(cells);
            if (nodes == null)
            {
                nodes = new List<NodeDeclaration>(cells.Count);
                for (int i = 0; i < cells.Count; i++)
                {
                    AddSlot(nodes, slots, cells[i], keyPrefix + ":inventory/" + i, null, null, hints);
                }

                if (column != null)
                {
                    column.KeepInventory(cells, nodes);
                }
            }

            builder.PushContext(caption ?? slots.InventoryLabel);
            AddAutoArrange(builder, slots, keyPrefix, autoArrangeMarker, column);
            for (int i = 0; i < nodes.Count; i++)
            {
                builder.AddItem(nodes[i]);
            }

            builder.PopContext();
        }

        /// <summary>Auto-arrange, the game's own middle click, as a button at the top of the backpack.
        /// It sits in a row of its own that COUNTS NOTHING, so the positions the slots under it say are
        /// the positions of the backpack ("5 of 16") rather than places in a list that has a button at
        /// the top of it.</summary>
        private static void AddAutoArrange(
            GraphBuilder builder,
            IArtifactSlots slots,
            string keyPrefix,
            object marker,
            Column column)
        {
            string label = column != null
                ? column.OneLine(slots.AutoArrangeText)
                : SpokenLines.First(slots.AutoArrangeText);
            if (marker == null || string.IsNullOrWhiteSpace(label))
            {
                return;
            }

            NodeVtable vtable = GraphNodes.Button(() => label, () => slots.AutoArrangeArtifacts());
            builder.StartRow(keyPrefix + ":auto-arrange", positions: false);
            builder.AddItem(new SyntheticNode(ControlId.For(marker, keyPrefix + ":auto-arrange"), vtable));
            builder.EndRow();
        }

        /// <summary>
        /// One slot: what is in it, where it is, and every gesture the game gives the artifact there.
        ///
        /// The name is what the slot HOLDS, watched live: both of the things that change it - a right
        /// click that equips it away, a drop that fills it - happen under a cursor standing right
        /// here. <paramref name="slotName"/> is the game's own name for an equipment slot, and null in
        /// the backpack, where the position the graph speaks is the whole of where the slot is.
        ///
        /// <paramref name="dropInstead"/> is the off hand of a merged two-hander node: the one slot
        /// whose drop may land somewhere other than the node the player is standing on.
        ///
        /// THE NODE IS BUILT ONCE PER SLOT LIST, not once per frame (<see cref="Column"/>), so this
        /// runs exactly once for each node the player then walks over and over. Everything it writes
        /// must therefore be either a closure that reads the game when it is read - which the label,
        /// the two clicks, the drop and the pick-up all are - or a fact that cannot change while the
        /// slot list does not. The usage hints are the second kind, and they are also the reason a
        /// cached vtable must never be passed through here twice: <c>NodeHints.Add</c> APPENDS, so a
        /// second pass would say every gesture twice.
        /// </summary>
        private static void AddSlot(
            List<NodeDeclaration> into,
            IArtifactSlots slots,
            InventorySlotInfo slot,
            string key,
            string slotName,
            InventorySlotInfo dropInstead,
            SlotHints hints)
        {
            if (slot == null)
            {
                return;
            }

            InventorySlotInfo it = slot;
            InventorySlotInfo alternative = dropInstead;
            NodeVtable vtable = slots.AnswersLeftClick(it)
                ? GraphNodes.Button(() => SlotName(it), () => slots.LeftClickArtifact(it), null, it.Tooltip)
                : GraphNodes.Text(() => SlotName(it), null, it.Tooltip);
            vtable.Announcements[0].Live = true;
            if (!string.IsNullOrWhiteSpace(slotName))
            {
                string name = slotName;
                vtable.Announcements.Add(GraphNodes.ValuePart(() => name, watch: false));
            }

            vtable.DropKind = ArtifactCargo;
            vtable.OnDrop = held => Drop(slots, held, Target(slots, it, alternative, held));
            vtable.DropAccepts = held => slots.CanRearrangeArtifactTo(Movable(held), Target(slots, it, alternative, held));
            vtable.OnPickUp = () => PickUp(it);
            // Selecting the game's own cell is what makes it draw the artifact's tooltip, and what
            // scrolls a backpack cell below the fold into view.
            vtable.OnFocusVisual = it.FocusNative;

            if (it.CanDrag)
            {
                vtable.OnContextual = () => slots.RightClickArtifact(it);
                if (hints != null)
                {
                    hints(vtable, it);
                }
            }

            object drawnBy = it.Movable != null ? (object)it.Movable : it.NativeSlot;
            ControlId id = ControlId.Structural(key);
            into.Add(drawnBy == null
                ? (NodeDeclaration)new SyntheticNode(id, vtable)
                : new DrawnNode(id, vtable, drawnBy));
        }

        /// <summary>What a slot is called: the artifact in it, or the mod's word for an empty one.
        /// </summary>
        public static string SlotName(InventorySlotInfo slot)
        {
            return slot == null || string.IsNullOrWhiteSpace(slot.ArtifactName)
                ? ModText.Get(ModStrings.Screens.Empty)
                : slot.ArtifactName;
        }

        private static InventorySlotInfo Find(IReadOnlyList<InventorySlotInfo> slots, InventorySlot slot)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].Slot == slot)
                {
                    return slots[i];
                }
            }

            return null;
        }

        private static CarryItem PickUp(InventorySlotInfo slot)
        {
            return slot.Movable == null
                ? null
                : new CarryItem(slot.Movable, SlotName(slot), ArtifactCargo);
        }

        /// <summary>Where a drop on this node really goes. Every slot but one is itself; the merged
        /// two-hander node sends an artifact that fits the off hand ALONE to the off hand, which is
        /// what the game's own right click does with it.</summary>
        private static InventorySlotInfo Target(
            IArtifactSlots slots,
            InventorySlotInfo slot,
            InventorySlotInfo offHand,
            CarryItem held)
        {
            return offHand != null && slots.IsOffHandOnlyArtifact(Movable(held)) ? offHand : slot;
        }

        private static InventoryArtifactMovable Movable(CarryItem held)
        {
            return held == null ? null : held.Cargo as InventoryArtifactMovable;
        }

        /// <summary>The drop, through the game's own check and its own move. A refusal it has words
        /// for is spoken in them; one it has none for falls back to the engine's sentence, and the
        /// player keeps carrying either way.</summary>
        private static DropResult Drop(IArtifactSlots slots, CarryItem held, InventorySlotInfo target)
        {
            NativeDropResult result = slots.DropArtifact(Movable(held), target);
            switch (result)
            {
                case NativeDropResult.Dropped:
                    return DropResult.Done();
                case NativeDropResult.DeniedWithFeedback:
                    return DropResult.Refused(slots.RearrangeRefusalText);
                default:
                    return DropResult.Refused();
            }
        }

    }
}
