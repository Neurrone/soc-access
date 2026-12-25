using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Lavapotion.Cartography;
using Lavapotion.Pathfinding;
using SongsOfConquest.Client;
using SongsOfConquest.Client.Adventure;
using SongsOfConquest.Client.Adventure.Map;
using SongsOfConquest.Client.Adventure.Menu;
using SongsOfConquest.Client.Adventure.View;
using SongsOfConquest.Client.Gamestate;
using SongsOfConquest.Client.Gamestate.Facade;
using SongsOfConquest.Client.Grid;
using SongsOfConquest.Client.InputManagement;
using SongsOfConquest.Client.Menu.Loading;
using SongsOfConquest.Client.Menu.Tooltip;
using SongsOfConquest.Client.UI;
using SongsOfConquest.Common.Details;
using SongsOfConquest.Common.Entities;
using SongsOfConquest.Common.Entities.Adventure;
using SongsOfConquest.Common.Gamestate;
using SongsOfConquest.Common.Gamestate.Commander;
using SongsOfConquest.Common.Localization;
using SongsOfConquest.Common.Map;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.Bookmarks;
using SongsOfConquestAccess.Events;
using SongsOfConquestAccess.Scanner;
using SongsOfConquestAccess.Speech;
using SongsOfConquestAccess.Speech.Spatial;
using SongsOfConquestAccess.UI;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>
    /// NATIVE INPUT: the map's primary and secondary actions, and the next-wielder and next-town
    /// selections, each invoked through the game's own input path rather than reimplemented
    /// (AGENTS.md, "Native Input Equivalence").
    ///
    /// Split out of AdventureMapAdapter.cs as a pure move; nothing here changed with the split.
    /// </summary>
    public sealed partial class AdventureMapAdapter
    {
        public bool HandlePrimaryAction(Vector2Int position)
        {
            Vector2Int tilePosition = ClampToMap(position);

            try
            {
                TryInvokeNativeMapInput(
                    tilePosition,
                    "primary",
                    ModText.Get(ModStrings.Events.MapInputNotReady),
                    ModText.Get(ModStrings.Events.MapTileNotTargetable),
                    delegate(object inputModule, ScreenInputOverride screenInputOverride)
                    {
                        InvokeNativeInputModuleAction(inputModule, "HandlePrimaryInputStart");
                        InvokeNativeInputModuleAction(inputModule, "HandlePrimaryInputClick");
                    });
                return true;
            }
            catch (Exception exception)
            {
                SocAccessMod.Instance?.LogWarning("AdventureMapAdapter primary action failed: " + exception);
                PublishDenied(tilePosition, ModText.Get(ModStrings.Events.MapPrimaryActionFailed));
                return true;
            }
        }

        public bool HandleSecondaryAction(Vector2Int position)
        {
            Vector2Int tilePosition = ClampToMap(position);

            try
            {
                TryInvokeNativeMapInput(
                    tilePosition,
                    "secondary",
                    ModText.Get(ModStrings.Events.MapInteractionNotReady),
                    ModText.Get(ModStrings.Events.MapTileNotTargetable),
                    delegate(object inputModule, ScreenInputOverride screenInputOverride)
                    {
                        InvokeNativeInputModuleAction(inputModule, "HandleSecondaryInputStart");
                        InvokeNativeInputModuleAction(inputModule, "HandleSecondaryInputEnded");
                    });
                return true;
            }
            catch (Exception exception)
            {
                SocAccessMod.Instance?.LogWarning("AdventureMapAdapter secondary action failed: " + exception);
                PublishDenied(tilePosition, ModText.Get(ModStrings.Events.MapSecondaryActionFailed));
                return true;
            }
        }

        public bool TrySelectNextWielder()
        {
            if (_humanAdventureController == null)
            {
                SocAccessMod.Instance?.LogWarning("AdventureMapAdapter could not select next wielder: controller is not available.");
                return true;
            }

            try
            {
                _humanAdventureController.TrySelectNextIdleCommander();
                return true;
            }
            catch (Exception exception)
            {
                SocAccessMod.Instance?.LogWarning("AdventureMapAdapter next wielder action failed: " + exception);
                return true;
            }
        }

        public bool TrySelectNextSettlement()
        {
            if (_humanAdventureController == null)
            {
                SocAccessMod.Instance?.LogWarning("AdventureMapAdapter could not select next settlement: controller is not available.");
                return true;
            }

            try
            {
                _humanAdventureController.TrySelectNextTown();
                return true;
            }
            catch (Exception exception)
            {
                SocAccessMod.Instance?.LogWarning("AdventureMapAdapter next settlement action failed: " + exception);
                return true;
            }
        }

        private bool TryInvokeNativeMapInput(
            Vector2Int tilePosition,
            string inputName,
            string unavailableMessage,
            string targetFailureMessage,
            Action<object, ScreenInputOverride> invoke)
        {
            if (_humanAdventureControllerFacade == null)
            {
                PublishDenied(tilePosition, unavailableMessage);
                return false;
            }

            object inputModule = GetCurrentInputModule();
            if (inputModule == null)
            {
                SocAccessMod.Instance?.LogWarning("AdventureMapAdapter could not invoke native " + inputName + " action because current input module was null");
                PublishDenied(tilePosition, unavailableMessage);
                return false;
            }

            ScreenInputOverride screenInputOverride;
            if (!TryBeginScreenInputOverride(inputModule, tilePosition, out screenInputOverride))
            {
                PublishDenied(tilePosition, targetFailureMessage);
                return false;
            }

            try
            {
                InvokeNativeInputModuleAction(inputModule, "UpdateCurrentTile");
                invoke?.Invoke(inputModule, screenInputOverride);
            }
            finally
            {
                screenInputOverride.Restore();
            }

            return true;
        }

        private bool TryBeginScreenInputOverride(object inputModule, Vector2Int tilePosition, out ScreenInputOverride screenInputOverride)
        {
            screenInputOverride = null;
            if (_inputManager == null || _inputManager.Screen == null || _inputManager.Screen.Primary == null)
            {
                SocAccessMod.Instance?.LogWarning("AdventureMapAdapter could not override native screen input because primary screen input was unavailable");
                return false;
            }

            if (_cameraController == null || _cameraController.Camera == null)
            {
                SocAccessMod.Instance?.LogWarning("AdventureMapAdapter could not override native screen input because the adventure camera was unavailable");
                return false;
            }

            object response = ScreenInputOverride.ResolveWritableResponse(_inputManager.Screen.Primary);
            if (response == null)
            {
                SocAccessMod.Instance?.LogWarning("AdventureMapAdapter could not override native screen input because no writable ScreenInputResponse could be resolved from " + _inputManager.Screen.Primary.GetType().FullName);
                return false;
            }

            Vector3 center = GetWorldCenter(tilePosition);
            Vector2 screenPosition;
            if (!TryGetOnScreenPoint(center, out screenPosition))
            {
                SocAccessMod.Instance?.LogWarning("AdventureMapAdapter could not target tile " + FormatTile(tilePosition) + " because its screen position is outside the current view: " + screenPosition);
                return false;
            }

            // The mouse module's own answer to which tile the pointer is on. The gamepad module aims
            // with the screen centre instead and has no such method; its click goes to the centre.
            MethodInfo tileAtPointer = AccessTools.Method(inputModule.GetType(), "GetTileAtMousePos");
            if (tileAtPointer != null)
            {
                Vector2? offset = TileClickPoints.Find(candidate =>
                    ClickLandsOnTile(inputModule, tileAtPointer, response, center + new Vector3(candidate.x, 0f, candidate.y), tilePosition));
                if (!offset.HasValue)
                {
                    SocAccessMod.Instance?.LogWarning("AdventureMapAdapter could not target tile " + FormatTile(tilePosition) + " because something in front of it covers it");
                    return false;
                }

                TryGetOnScreenPoint(center + new Vector3(offset.Value.x, 0f, offset.Value.y), out screenPosition);
            }

            // A still mouse over the world at a screen point of the tile, put back in the finally that
            // ends TryInvokeNativeMapInput. The same five properties the game's own mouse writes, so
            // the native handler sees exactly what a click there would have left it (AGENTS.md,
            // "Native Input Equivalence").
            screenInputOverride = ScreenInputOverride.ApplyMouseClick(response, screenPosition, "AdventureMapAdapter");
            return screenInputOverride != null;
        }

        private bool TryGetOnScreenPoint(Vector3 worldPosition, out Vector2 screenPosition)
        {
            Vector3 point = _cameraController.Camera.WorldToScreenPoint(worldPosition);
            screenPosition = new Vector2(point.x, point.y);
            return point.z >= 0f
                && point.x >= 0f
                && point.y >= 0f
                && point.x <= Screen.width
                && point.y <= Screen.height;
        }

        /// <summary>Whether the game would give a click at a world point to the tile: to the tile
        /// itself, or to another tile of the map object on it.</summary>
        private bool ClickLandsOnTile(object inputModule, MethodInfo tileAtPointer, object response, Vector3 worldPosition, Vector2Int tilePosition)
        {
            Vector2 screenPosition;
            if (!TryGetOnScreenPoint(worldPosition, out screenPosition))
            {
                return false;
            }

            Vector2Int hit;
            using (ScreenInputOverride pointer = ScreenInputOverride.ApplyPosition(response, screenPosition, "AdventureMapAdapter"))
            {
                if (pointer == null)
                {
                    return false;
                }

                hit = (Vector2Int)tileAtPointer.Invoke(inputModule, null);
            }

            if (hit == tilePosition)
            {
                return true;
            }

            // The game answers a click on an object of several tiles with one of them. A wielder
            // standing on either tile is a target of its own.
            IMapEntity entity = _facade.MapEntities.GetAt(hit);
            int team = GetLocalTeamId();
            return entity != null
                && entity == _facade.MapEntities.GetAt(tilePosition)
                && _facade.Commanders.GetAtPoint(team, hit) == null
                && _facade.Commanders.GetAtPoint(team, tilePosition) == null;
        }

        private object GetCurrentInputModule()
        {
            if (_humanAdventureController == null || _currentInputModuleField == null)
            {
                return null;
            }

            return _currentInputModuleField.GetValue(_humanAdventureController);
        }

        private void InvokeNativeInputModuleAction(object inputModule, string methodName)
        {
            MethodInfo method = inputModule != null ? AccessTools.Method(inputModule.GetType(), methodName) : null;
            if (method == null)
            {
                throw new MissingMethodException(inputModule != null ? inputModule.GetType().FullName : "<null>", methodName);
            }

            method.Invoke(inputModule, null);
        }

        private void PublishDenied(Vector2Int tilePosition, string message)
        {
            AccessibilityEventBus.Publish(new MapActionFailedEvent(tilePosition, message));
        }
    }
}
