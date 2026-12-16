using System;
using System.Collections.Generic;
using Lavapotion.Pathfinding;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquest.Client.Gamestate;
using SongsOfConquest.Client.Gamestate.Facade;
using SongsOfConquest.Common;
using SongsOfConquest.Common.Entities;
using SongsOfConquest.Common.Entities.Adventure;
using SongsOfConquest.Common.Gamestate;
using SongsOfConquest.Common.Gamestate.Commander;
using SongsOfConquestAccess.Adapters;
using Unity.Mathematics;
using UnityEngine;

namespace SongsOfConquestAccess.Tests
{
    /// <summary>What is announced with an ally in the game turns on what the player's own side sees,
    /// apart from the fog both share.</summary>
    [TestClass]
    public sealed class AdventureOwnVisionTests
    {
        private const int Own = 0;
        private const int Ally = 1;

        private readonly List<VisionCircle> _trail = new List<VisionCircle>();
        private ICommanderState _ownWielder = Wielder(10, 10, 5);
        private List<IMapEntity> _ownStructures = new List<IMapEntity>();
        private int _structureReads;

        [TestMethod]
        public void OnlyTheTeamsOwnSourcesSee()
        {
            _ownStructures.Add(Structure(40, 10, 3));
            AdventureOwnVision vision = Vision(Own, Ally);

            Assert.IsTrue(vision.Sees(new Vector2Int(13, 14)), "the wielder's circle, on its edge");
            Assert.IsFalse(vision.Sees(new Vector2Int(14, 14)), "past the wielder's circle");
            Assert.IsTrue(vision.Sees(new Vector2Int(43, 10)), "the structure's circle");
            Assert.IsFalse(vision.Sees(new Vector2Int(70, 10)), "where only the ally's wielder stands");
        }

        [TestMethod]
        public void WithoutAnAllyTheFogAloneDecides()
        {
            AdventureOwnVision vision = Vision(Own);

            Assert.IsFalse(vision.IsShared);
            Assert.IsTrue(vision.Sees(new Vector2Int(70, 10)));
            Assert.AreEqual(0, _structureReads);
        }

        [TestMethod]
        public void WhatAWielderWalkedPastIsItsOwnFind()
        {
            AdventureOwnVision vision = Vision(Own, Ally);
            Vector2Int passed = new Vector2Int(30, 10);
            Assert.IsFalse(vision.Uncovers(passed, _trail));

            AdventureOwnVision.AddTrail(_trail, _ownWielder, new[]
            {
                new PathNode { point = new int2(28, 10) },
                new PathNode { point = new int2(10, 10) }
            });

            Assert.IsTrue(vision.Uncovers(passed, _trail));
            Assert.IsFalse(vision.Sees(passed));
        }

        [TestMethod]
        public void ScoutingIsMeasuredFromTheTeamsOwnSideOnly()
        {
            AdventureOwnVision vision = Vision(Own, Ally);

            Assert.AreEqual(ScoutingDetailLevel.Close, vision.ScoutingLevel(new Vector2Int(11, 10)));
            Assert.AreEqual(ScoutingDetailLevel.VeryFar, vision.ScoutingLevel(new Vector2Int(70, 10)), "beside the ally's wielder");
        }

        [TestMethod]
        public void StructuresAreReadAgainOnlyAfterACommand()
        {
            AdventureOwnVision vision = Vision(Own, Ally);
            vision.Refresh(Own);
            Assert.AreEqual(1, _structureReads);

            _ownStructures.Add(Structure(40, 10, 3));
            vision.Invalidate();
            vision.Refresh(Own);

            Assert.AreEqual(2, _structureReads);
            Assert.IsTrue(vision.Sees(new Vector2Int(40, 10)));
        }

        private AdventureOwnVision Vision(params int[] partnership)
        {
            ICommanderState allyWielder = Wielder(70, 10, 5);
            AdventureOwnVision vision = new AdventureOwnVision(new GameFake<IClientAdventureFacade>()
                .With("get_Teams", new GameFake<IClientTeamFacade>()
                    .With("GetPartnershipByTeamId", new GameFake<IPartnershipState>()
                        .With("get_TeamsInPartnership", partnership)
                        .Object)
                    .Object)
                .With("get_Level", new GameFake<IClientLevelFacade>()
                    .With("Distance", args => Math.Abs(((Vector2Int)args[0]).x - ((Vector2Int)args[1]).x))
                    .Object)
                .With("get_Commanders", new GameFake<IClientCommanderFacade>()
                    .With("GetForTeam", args => new[] { (int)args[0] == Own ? _ownWielder : allyWielder })
                    .Object)
                .With("get_MapEntities", new GameFake<IClientMapEntityFacade>()
                    .With("GetAllOwnedEntities", args =>
                    {
                        _structureReads++;
                        return (int)args[0] == Own ? _ownStructures : new List<IMapEntity>();
                    })
                    .Object)
                .Object);
            vision.Refresh(Own);
            return vision;
        }

        private static ICommanderState Wielder(int x, int y, float radius)
        {
            return new GameFake<ICommanderState>()
                .With("get_Position", new Vector2Int(x, y))
                .With("get_Stats", new GameFake<ICommanderStats>()
                    .With("get_ViewRadius", new GameFake<IModifiableStats<float>>().With("GetValue", radius).Object)
                    .Object)
                .Object;
        }

        private static IMapEntity Structure(int x, int y, int radius)
        {
            return new GameFake<IMapEntity>()
                .With("get_Position", new Vector2Int(x, y))
                .WithComponent(new GameFake<IClaimableComponent>().With("get_ViewRadius", radius).Object)
                .Object;
        }
    }
}
