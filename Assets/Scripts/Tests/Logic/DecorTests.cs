using System;
using System.Collections.Generic;
using CircusGame.Art;
using CircusGame.Decor;
using CircusGame.Economy;
using CircusGame.Lot;
using CircusGame.Night;
using NUnit.Framework;

namespace CircusGame.Tests
{
    /// <summary>Building and decorating the lot (#502): the catalogue, where pieces may stand, materials and money, the decor score and the meshes.</summary>
    public sealed class DecorTests
    {
        static readonly IReadOnlyList<DecorZone> k_Zones = DecorZones.Fixed;

        static DecorLedger Stocked()
        {
            var ledger = new DecorLedger();
            var wallet = new SharedWallet(new WalletBalance(0, 100000));
            for (var i = 0; i < 12; i++)
            {
                Assert.AreEqual(DecorResult.Ok, ledger.TryBuy(DecorMaterial.Wood, wallet));
                Assert.AreEqual(DecorResult.Ok, ledger.TryBuy(DecorMaterial.Fabric, wallet));
                Assert.AreEqual(DecorResult.Ok, ledger.TryBuy(DecorMaterial.Paint, wallet));
            }

            return ledger;
        }

        // ---------------------------------------------------------------- Catalogue

        [Test]
        public void EveryKindHasOneDefinitionInOrderAndCostsSomeOfEachMaterial()
        {
            var kinds = (DecorKind[])Enum.GetValues(typeof(DecorKind));
            Assert.AreEqual(kinds.Length, DecorCatalog.All.Count);
            foreach (var kind in kinds)
            {
                var definition = DecorCatalog.Get(kind);
                Assert.IsNotNull(definition, kind.ToString());
                Assert.AreEqual(kind, definition.Kind);
                Assert.Greater(definition.Cost.Wood, 0, kind.ToString());
                Assert.Greater(definition.Cost.Fabric, 0, kind.ToString());
                Assert.Greater(definition.Cost.Paint, 0, kind.ToString());
                Assert.Greater(definition.Score, 0f);
            }

            Assert.IsNull(DecorCatalog.Get((DecorKind)200));
        }

        [Test]
        public void TheGateIsUniqueAndTheOnlyPieceThatSpansPaths()
        {
            foreach (var definition in DecorCatalog.All)
            {
                Assert.AreEqual(definition.Kind == DecorKind.EntranceGate, definition.SpansPaths, definition.Name);
            }

            Assert.AreEqual(1, DecorCatalog.Get(DecorKind.EntranceGate).MaxCount);
            Assert.AreEqual("Circul Lazar", DecorCatalog.CircusName);
        }

        // ---------------------------------------------------------------- Where a piece may stand

        [Test]
        public void ZonesCoverTheTentTheCaravanAndTheTruckField()
        {
            Assert.AreEqual(DecorResult.InTheWay, DecorRules.CheckSpot(DecorKind.HayBale, 0f, 12f, 0, new DecorPiece[0], 0, k_Zones));
            Assert.AreEqual(DecorResult.InTheWay, DecorRules.CheckSpot(DecorKind.HayBale, -21f, 5f, 0, new DecorPiece[0], 0, k_Zones));
            Assert.AreEqual(DecorResult.InTheWay, DecorRules.CheckSpot(DecorKind.HayBale, -14f, 25f, 0, new DecorPiece[0], 0, k_Zones));
            Assert.AreEqual(DecorResult.InTheWay, DecorRules.CheckSpot(DecorKind.HayBale, 0f, 25f, 0, new DecorPiece[0], 0, k_Zones));
            Assert.AreEqual(DecorResult.Ok, DecorRules.CheckSpot(DecorKind.HayBale, 20f, -15f, 0, new DecorPiece[0], 0, k_Zones));
        }

        [Test]
        public void TheCaravanZoneCoversTheWholeParkedCaravan()
        {
            var zone = default(DecorZone);
            foreach (var candidate in k_Zones)
            {
                if (candidate.Name == "Caravan")
                {
                    zone = candidate;
                }
            }

            foreach (var sx in new[] { -1f, 1f })
            {
                foreach (var sz in new[] { -1f, 1f })
                {
                    CaravanInterior.ToWorld(CaravanInterior.ParkedX, CaravanInterior.ParkedZ, CaravanInterior.ParkedYaw,
                        sx * CaravanMeshes.HalfWidth, sz * CaravanMeshes.HalfLength, out var x, out var z);
                    Assert.LessOrEqual(Math.Abs(x - zone.X), zone.A, "x");
                    Assert.LessOrEqual(Math.Abs(z - zone.Z), zone.B, "z");
                }
            }
        }

        [Test]
        public void OnlyTheGateMayStraddleTheBoothPlaza()
        {
            Assert.AreEqual(DecorResult.Ok, DecorRules.CheckSpot(DecorKind.EntranceGate, 0f, -5f, 0, new DecorPiece[0], 0, k_Zones));
            Assert.AreEqual(DecorResult.InTheWay, DecorRules.CheckSpot(DecorKind.ArrowSign, 0f, -5f, 0, new DecorPiece[0], 0, k_Zones));
            // Even the gate keeps off the tent and the parked caravan.
            Assert.AreEqual(DecorResult.InTheWay, DecorRules.CheckSpot(DecorKind.EntranceGate, 0f, 5f, 0, new DecorPiece[0], 0, k_Zones));
        }

        [Test]
        public void PiecesStayInsideTheLotWhateverWayTheyTurn()
        {
            // A string of lights is 5.2 m across: turned a quarter it needs 2.6 m of room to the fence in z.
            Assert.AreEqual(DecorResult.Ok, DecorRules.CheckSpot(DecorKind.StringLights, 20f, 26f, 0, new DecorPiece[0], 0, k_Zones));
            Assert.AreEqual(DecorResult.OutsideLot, DecorRules.CheckSpot(DecorKind.StringLights, 20f, 26.5f, 6, new DecorPiece[0], 0, k_Zones));
            Assert.AreEqual(DecorResult.OutsideLot, DecorRules.CheckSpot(DecorKind.HayBale, 29f, -20f, 0, new DecorPiece[0], 0, k_Zones));
        }

        [Test]
        public void TurnedFootprintsOverlapByTheirRealShape()
        {
            var a = new DecorFootprint(0f, 0f, 2.6f, 0.3f, 0f);
            Assert.IsTrue(a.Overlaps(new DecorFootprint(2f, 0.5f, 0.7f, 0.5f, 0f)));
            Assert.IsFalse(a.Overlaps(new DecorFootprint(0f, 1.5f, 0.7f, 0.5f, 0f)));
            // Turned a quarter, the same string stands along z and no longer reaches x = 2.
            var turned = new DecorFootprint(0f, 0f, 2.6f, 0.3f, 90f);
            Assert.IsFalse(turned.Overlaps(new DecorFootprint(2f, 0f, 0.7f, 0.5f, 0f)));
            Assert.IsTrue(turned.Overlaps(new DecorFootprint(0f, 2f, 0.7f, 0.5f, 0f)));
        }

        [Test]
        public void AFootprintTouchesADiscOnlyWithinItsRadius()
        {
            var box = new DecorFootprint(0f, 0f, 1f, 1f, 0f);
            Assert.IsTrue(box.OverlapsCircle(2.5f, 0f, 1.6f));
            Assert.IsFalse(box.OverlapsCircle(2.5f, 0f, 1.4f));
            Assert.IsFalse(box.OverlapsCircle(2f, 2f, 1.2f));
        }

        // ---------------------------------------------------------------- Materials, money and the ledger

        [Test]
        public void BuyingMaterialsTakesCleanMoneyAndNeverDirty()
        {
            var ledger = new DecorLedger();
            var broke = new SharedWallet(new WalletBalance(10000, 10));
            Assert.AreEqual(DecorResult.NotEnoughMoney, ledger.TryBuy(DecorMaterial.Wood, broke));
            Assert.AreEqual(10, broke.Clean);
            Assert.AreEqual(10000, broke.Dirty);

            var rich = new SharedWallet(new WalletBalance(0, 1000));
            Assert.AreEqual(DecorResult.Ok, ledger.TryBuy(DecorMaterial.Wood, rich));
            Assert.AreEqual(1000 - DecorTuning.BundleUnits * DecorTuning.WoodPriceLei, rich.Clean);
            Assert.AreEqual(DecorTuning.BundleUnits, ledger.Stock.Wood);
            Assert.AreEqual(DecorResult.NotAvailable, ledger.TryBuy(DecorMaterial.Paint, null));
        }

        [Test]
        public void TheStockHasACap()
        {
            var ledger = new DecorLedger();
            var wallet = new SharedWallet(new WalletBalance(0, 100000));
            var bought = 0;
            while (ledger.TryBuy(DecorMaterial.Paint, wallet) == DecorResult.Ok)
            {
                bought++;
            }

            Assert.AreEqual(DecorTuning.MaxStock / DecorTuning.BundleUnits, bought);
            Assert.AreEqual(DecorResult.StockFull, ledger.TryBuy(DecorMaterial.Paint, wallet));
        }

        [Test]
        public void PlacingNeedsMaterialsAndUsesThem()
        {
            var ledger = new DecorLedger();
            Assert.AreEqual(DecorResult.NeedMaterials, ledger.TryPlace(DecorKind.HayBale, 20f, -15f, 0, k_Zones, out _));
            var stocked = Stocked();
            var before = stocked.Stock;
            Assert.AreEqual(DecorResult.Ok, stocked.TryPlace(DecorKind.HayBale, 20.2f, -15.1f, 3, k_Zones, out var id));
            Assert.AreEqual(1, stocked.Pieces.Count);
            Assert.IsTrue(stocked.TryGet(id, out var piece));
            Assert.AreEqual(20f, piece.X, 1e-4);
            Assert.AreEqual(-15f, piece.Z, 1e-4);
            Assert.AreEqual(before.Minus(DecorCatalog.Get(DecorKind.HayBale).Cost), stocked.Stock);
        }

        [Test]
        public void AFailedPlacementCostsNothing()
        {
            var ledger = Stocked();
            var before = ledger.Stock;
            Assert.AreEqual(DecorResult.InTheWay, ledger.TryPlace(DecorKind.Cage, 0f, 12f, 0, k_Zones, out _));
            Assert.AreEqual(DecorResult.OutsideLot, ledger.TryPlace(DecorKind.Cage, 40f, 0f, 0, k_Zones, out _));
            Assert.AreEqual(before, ledger.Stock);
            Assert.AreEqual(0, ledger.Pieces.Count);
        }

        [Test]
        public void OnePieceCannotStandOnAnother()
        {
            var ledger = Stocked();
            Assert.AreEqual(DecorResult.Ok, ledger.TryPlace(DecorKind.Cage, 20f, -15f, 0, k_Zones, out _));
            Assert.AreEqual(DecorResult.TouchesAnother, ledger.TryPlace(DecorKind.HayBale, 20.5f, -15f, 0, k_Zones, out _));
            Assert.AreEqual(DecorResult.Ok, ledger.TryPlace(DecorKind.HayBale, 20f, -12f, 0, k_Zones, out _));
        }

        [Test]
        public void OnlyOneEntranceGate()
        {
            var ledger = Stocked();
            Assert.AreEqual(DecorResult.Ok, ledger.TryPlace(DecorKind.EntranceGate, 0f, -5f, 0, k_Zones, out _));
            Assert.AreEqual(DecorResult.TooManyOfKind, ledger.TryPlace(DecorKind.EntranceGate, 20f, -15f, 0, k_Zones, out _));
        }

        [Test]
        public void MovingIsFreeAndMayOverlapItsOwnOldSpot()
        {
            var ledger = Stocked();
            ledger.TryPlace(DecorKind.Cage, 20f, -15f, 0, k_Zones, out var id);
            var stock = ledger.Stock;
            Assert.AreEqual(DecorResult.Ok, ledger.TryMove(id, 20.5f, -15f, 6, k_Zones));
            ledger.TryGet(id, out var piece);
            Assert.AreEqual(20.5f, piece.X, 1e-4);
            Assert.AreEqual(6, piece.YawStep);
            Assert.AreEqual(stock, ledger.Stock);
            Assert.AreEqual(DecorResult.InTheWay, ledger.TryMove(id, 0f, 12f, 0, k_Zones));
            Assert.AreEqual(DecorResult.NotAvailable, ledger.TryMove(999, 20f, 0f, 0, k_Zones));
        }

        [Test]
        public void TakingDownGivesBackHalfTheMaterials()
        {
            var ledger = Stocked();
            ledger.TryPlace(DecorKind.GlassCabinet, 20f, -15f, 0, k_Zones, out var id);
            var after = ledger.Stock;
            Assert.AreEqual(DecorResult.Ok, ledger.TryRemove(id));
            Assert.AreEqual(after.Plus(new DecorCost(3, 1, 1)), ledger.Stock);
            Assert.AreEqual(0, ledger.Pieces.Count);
            Assert.AreEqual(DecorResult.NotAvailable, ledger.TryRemove(id));
        }

        [Test]
        public void NewIdsAreNeverReused()
        {
            var ledger = Stocked();
            ledger.TryPlace(DecorKind.HayBale, 20f, -15f, 0, k_Zones, out var first);
            ledger.TryRemove(first);
            ledger.TryPlace(DecorKind.HayBale, 20f, -15f, 0, k_Zones, out var second);
            Assert.AreNotEqual(first, second);
        }

        [Test]
        public void ThePieceCountHasACap()
        {
            var ledger = Stocked();
            var wallet = new SharedWallet(new WalletBalance(0, 1000000));
            var placed = 0;
            for (var x = -27; x <= 27 && placed < DecorTuning.MaxPieces; x += 2)
            {
                for (var z = -27; z <= 27 && placed < DecorTuning.MaxPieces; z += 2)
                {
                    ledger.TryBuy(DecorMaterial.Wood, wallet);
                    ledger.TryBuy(DecorMaterial.Fabric, wallet);
                    ledger.TryBuy(DecorMaterial.Paint, wallet);
                    if (ledger.TryPlace(DecorKind.Torch, x, z, 0, k_Zones, out _) == DecorResult.Ok)
                    {
                        placed++;
                    }
                }
            }

            Assert.AreEqual(DecorTuning.MaxPieces, ledger.Pieces.Count);
            Assert.AreEqual(DecorResult.TooMany, ledger.TryPlace(DecorKind.Torch, 27f, 27f, 0, k_Zones, out _));
        }

        [Test]
        public void ALateJoinerCopiesTheHostsState()
        {
            var host = Stocked();
            host.TryPlace(DecorKind.Torch, 20f, -15f, 5, k_Zones, out _);
            host.TryPlace(DecorKind.HayBale, 20f, -12f, 0, k_Zones, out _);
            var client = new DecorLedger();
            client.SetState(host.Stock, host.NextId, host.Pieces);
            Assert.AreEqual(host.Stock, client.Stock);
            Assert.AreEqual(host.NextId, client.NextId);
            Assert.AreEqual(2, client.Pieces.Count);
            Assert.AreEqual(host.Score, client.Score, 1e-9);
            client.Clear();
            Assert.AreEqual(0, client.Pieces.Count);
            Assert.AreEqual(0, client.Stock.Wood);
        }

        // ---------------------------------------------------------------- The decor score

        static List<DecorPiece> Many(DecorKind kind, int count)
        {
            var list = new List<DecorPiece>();
            for (var i = 0; i < count; i++)
            {
                list.Add(new DecorPiece(i + 1, kind, 0f, 0f, 0));
            }

            return list;
        }

        [Test]
        public void NothingBuiltScoresNothing()
        {
            Assert.AreEqual(0.0, DecorScore.Of(new DecorPiece[0]), 1e-9);
            Assert.AreEqual(0.0, DecorScore.FillBonus(0.0), 1e-9);
            Assert.AreEqual(0f, DecorScore.StartHype(0.0), 1e-6);
        }

        [Test]
        public void EachFurtherPieceOfAKindIsWorthLess()
        {
            var one = DecorScore.Of(Many(DecorKind.Torch, 1));
            var two = DecorScore.Of(Many(DecorKind.Torch, 2));
            var three = DecorScore.Of(Many(DecorKind.Torch, 3));
            Assert.Greater(two - one, three - two);
            Assert.AreEqual(one * (1 + DecorTuning.DiminishingShare), two, 1e-9);
            // A second kind starts at full value again.
            var mixed = new List<DecorPiece>(Many(DecorKind.Torch, 1)) { new DecorPiece(9, DecorKind.HayBale, 0f, 0f, 0) };
            Assert.AreEqual(one + DecorCatalog.Get(DecorKind.HayBale).Score, DecorScore.Of(mixed), 1e-9);
        }

        [Test]
        public void TheScoreAndItsBonusesAreCapped()
        {
            var everything = new List<DecorPiece>();
            foreach (var definition in DecorCatalog.All)
            {
                everything.AddRange(Many(definition.Kind, 20));
            }

            var score = DecorScore.Of(everything);
            Assert.AreEqual(DecorTuning.MaxScore, score, 1e-9);
            Assert.AreEqual(DecorTuning.MaxFillBonus, DecorScore.FillBonus(score), 1e-9);
            Assert.AreEqual(DecorTuning.MaxStartHype, DecorScore.StartHype(score), 1e-6);
            Assert.AreEqual(DecorTuning.MaxFillBonus, DecorScore.FillBonus(score * 5.0), 1e-9);
        }

        [Test]
        public void OnePieceOfEachKindIsAHalfwayDecoratedLot()
        {
            var one = new List<DecorPiece>();
            foreach (var definition in DecorCatalog.All)
            {
                one.AddRange(Many(definition.Kind, 1));
            }

            var score = DecorScore.Of(one);
            Assert.Greater(score, DecorTuning.MaxScore * 0.4);
            Assert.Less(score, DecorTuning.MaxScore);
        }

        [Test]
        public void TheBoardLineSaysWhatDecorAdded()
        {
            StringAssert.Contains("+20% seats filled", DecorTexts.BoardLine(DecorTuning.MaxScore));
            StringAssert.Contains("+0% seats filled", DecorTexts.BoardLine(0.0));
        }

        // ---------------------------------------------------------------- Meshes

        [Test]
        public void EveryPieceHasAMeshThatFitsItsFootprint()
        {
            foreach (var definition in DecorCatalog.All)
            {
                var parts = DecorMeshes.Build(definition.Kind);
                var name = definition.Name;
                Assert.Greater(parts.Body.TriangleCount, 10, name);
                Assert.Less(parts.TriangleCount, 2500, name);
                Assert.AreEqual(definition.Glows, parts.Glow.TriangleCount > 0, name);
                foreach (var mesh in new[] { parts.Body, parts.Glow })
                {
                    for (var i = 0; i < mesh.VertexCount; i++)
                    {
                        Assert.LessOrEqual(Math.Abs(mesh.X(i)), definition.HalfWidth + 0.05f, name + " x");
                        Assert.LessOrEqual(Math.Abs(mesh.Z(i)), definition.HalfDepth + 0.05f, name + " z");
                        Assert.GreaterOrEqual(mesh.Y(i), -0.001f, name + " y");
                    }
                }
            }
        }

        [Test]
        public void SolidPiecesHaveAColliderHeight()
        {
            foreach (var definition in DecorCatalog.All)
            {
                Assert.AreEqual(definition.Solid, DecorMeshes.ColliderHeight(definition.Kind) > 0f, definition.Name);
            }
        }

        [Test]
        public void TheGateIsLetteredOnBothSidesAndIsTheBiggestMesh()
        {
            var gate = DecorMeshes.Build(DecorKind.EntranceGate).Body.TriangleCount;
            var column = DecorMeshes.Build(DecorKind.PosterColumn).Body.TriangleCount;
            Assert.Greater(gate, column);
            Assert.Greater(gate, 300);
        }
    }
}
