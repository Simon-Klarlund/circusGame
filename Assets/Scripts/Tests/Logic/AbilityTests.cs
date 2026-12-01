using System;
using System.Linq;
using CircusGame.Abilities;
using CircusGame.Night;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class AbilityTests
    {
        static AbilityDefinition Get(string id)
        {
            Assert.IsTrue(AbilityCatalog.TryGet(id, out var ability));
            return ability;
        }

        [Test]
        public void PoolHasTwelveAbilitiesWithUniqueIdsAndEnglishTexts()
        {
            // 9 from #72 plus 3 pranks from #73, plus Braila's town-unique charm from #74.
            Assert.AreEqual(13, AbilityCatalog.All.Count);
            Assert.AreEqual(13, AbilityCatalog.All.Select(a => a.Id).Distinct().Count());
            Assert.AreEqual(6, AbilityCatalog.PoolOf(AbilityRarity.Common).Count());
            Assert.AreEqual(4, AbilityCatalog.PoolOf(AbilityRarity.Rare).Count());
            Assert.AreEqual(2, AbilityCatalog.PoolOf(AbilityRarity.Legendary).Count());
            Assert.AreEqual(5, AbilityCatalog.OfRarity(AbilityRarity.Rare).Count(), "OfRarity still lists the town-unique one");
            foreach (var ability in AbilityCatalog.All)
            {
                Assert.IsNotEmpty(ability.Name);
                Assert.IsNotEmpty(ability.Description);
                Assert.Greater(ability.CooldownSeconds, 0f);
                Assert.AreEqual(ability.Id, AbilityCatalog.ByIndex(AbilityCatalog.IndexOf(ability.Id)).Id);
            }
        }

        [Test]
        public void SourcesPickTheRarityFromQ40()
        {
            Assert.AreEqual(AbilityRarity.Common, AbilitySourceRules.RarityFor(AbilitySource.NpcTalk));
            Assert.AreEqual(AbilityRarity.Rare, AbilitySourceRules.RarityFor(AbilitySource.Delivery));
            Assert.AreEqual(AbilityRarity.Legendary, AbilitySourceRules.RarityFor(AbilitySource.EasterEgg));
            Assert.AreEqual(AbilityRarity.Legendary, AbilitySourceRules.RarityFor(AbilitySource.Jail));
        }

        [Test]
        public void GrantAbilityGivesTheRarityOfTheSource()
        {
            var inventories = new AbilityInventories(new Random(1));
            foreach (AbilitySource source in Enum.GetValues(typeof(AbilitySource)))
            {
                var outcome = inventories.GrantAbility(7, source);
                Assert.IsTrue(outcome.Granted);
                Assert.AreEqual(AbilitySourceRules.RarityFor(source), outcome.Ability.Rarity);
            }
        }

        [Test]
        public void GrantPrefersAbilitiesThePlayerLacks()
        {
            var inventories = new AbilityInventories(new Random(2));
            var seen = new System.Collections.Generic.HashSet<string>();
            for (var i = 0; i < 2; i++)
            {
                seen.Add(inventories.GrantAbility(1, AbilitySource.EasterEgg).Ability.Id);
            }

            Assert.AreEqual(2, seen.Count, "Both legendaries before any repeat.");
            Assert.AreEqual(2, inventories.Get(1).Count);
        }

        [Test]
        public void InventoriesArePerPlayer()
        {
            var inventories = new AbilityInventories(new Random(3));
            inventories.GrantAbility(1, AbilitySource.NpcTalk);

            Assert.AreEqual(1, inventories.Get(1).Count);
            Assert.AreEqual(0, inventories.Get(2).Count);
        }

        [Test]
        public void InventoryHasTwelveSlots()
        {
            var inventory = new AbilityInventory();
            Assert.AreEqual(12, inventory.SlotCount);
            for (var i = 0; i < 12; i++)
            {
                Assert.AreEqual(AbilityAddResult.Added, inventory.Add(Get(AbilityCatalog.Juggling)));
            }

            Assert.IsTrue(inventory.IsFull);
        }

        [Test]
        public void FullInventoryKeepsOneOfferAndLosesTheNext()
        {
            var inventory = new AbilityInventory(2);
            inventory.Add(Get(AbilityCatalog.Juggling));
            inventory.Add(Get(AbilityCatalog.SmokeRing));

            Assert.AreEqual(AbilityAddResult.Full, inventory.Add(Get(AbilityCatalog.BellyFlop)));
            Assert.AreEqual(AbilityCatalog.BellyFlop, inventory.Pending.Id);
            Assert.AreEqual(AbilityAddResult.OfferBusy, inventory.Add(Get(AbilityCatalog.Handstand)));
            Assert.AreEqual(AbilityCatalog.BellyFlop, inventory.Pending.Id);
        }

        [Test]
        public void PendingOfferSwapsIntoASlot()
        {
            var inventory = new AbilityInventory(2);
            inventory.Add(Get(AbilityCatalog.Juggling));
            inventory.Add(Get(AbilityCatalog.SmokeRing));
            inventory.Add(Get(AbilityCatalog.BellyFlop));

            Assert.IsTrue(inventory.ResolvePending(1));

            Assert.IsNull(inventory.Pending);
            Assert.AreEqual(AbilityCatalog.BellyFlop, inventory.Get(1).Id);
            Assert.AreEqual(AbilityCatalog.Juggling, inventory.Get(0).Id);
        }

        [Test]
        public void ARareOfferCannotReplaceALegendary()
        {
            var inventory = new AbilityInventory(1);
            inventory.Add(Get(AbilityCatalog.GrandFinale));
            inventory.Add(Get(AbilityCatalog.Handstand));

            Assert.IsFalse(inventory.CanReplace(0, inventory.Pending));
            Assert.IsFalse(inventory.ResolvePending(0));
            Assert.AreEqual(AbilityCatalog.GrandFinale, inventory.Get(0).Id);
            Assert.IsTrue(inventory.DeclinePending());
            Assert.IsNull(inventory.Pending);
        }

        [Test]
        public void ALegendaryOfferMayReplaceAnything()
        {
            var inventory = new AbilityInventory(1);
            inventory.Add(Get(AbilityCatalog.SmokeRing));
            inventory.Add(Get(AbilityCatalog.SmokeVanish));

            Assert.IsTrue(inventory.ResolvePending(0));
            Assert.AreEqual(AbilityCatalog.SmokeVanish, inventory.Get(0).Id);
        }

        [Test]
        public void UsingStartsTheCooldown()
        {
            var inventory = new AbilityInventory();
            var juggling = Get(AbilityCatalog.Juggling);
            inventory.Add(juggling);

            Assert.AreEqual(AbilityUseResult.Used, inventory.Use(0, 100, out var used));
            Assert.AreEqual(juggling, used);
            Assert.AreEqual(AbilityUseResult.OnCooldown, inventory.Use(0, 101, out _));
            Assert.AreEqual(juggling.CooldownSeconds - 1f, inventory.CooldownLeft(0, 101), 0.001f);
            Assert.AreEqual(AbilityUseResult.Used, inventory.Use(0, 100 + juggling.CooldownSeconds, out _));
        }

        [Test]
        public void UsingAnEmptyOrInvalidSlotDoesNothing()
        {
            var inventory = new AbilityInventory();

            Assert.AreEqual(AbilityUseResult.EmptySlot, inventory.Use(0, 0, out _));
            Assert.AreEqual(AbilityUseResult.EmptySlot, inventory.Use(99, 0, out _));
            Assert.AreEqual(AbilityUseResult.EmptySlot, inventory.Use(-1, 0, out _));
        }

        [Test]
        public void LoadMirrorsWhatTheServerSent()
        {
            var server = new AbilityInventory();
            server.Add(Get(AbilityCatalog.Juggling));
            server.Use(0, 10, out _);

            var client = new AbilityInventory();
            var ids = new string[12];
            ids[0] = AbilityCatalog.Juggling;
            var left = new float[12];
            left[0] = server.CooldownLeft(0, 12);
            client.Load(ids, left, AbilityCatalog.SmokeRing, 500);

            Assert.AreEqual(AbilityCatalog.Juggling, client.Get(0).Id);
            Assert.AreEqual(left[0], client.CooldownLeft(0, 500), 0.001f);
            Assert.AreEqual(AbilityCatalog.SmokeRing, client.Pending.Id);
        }

        [Test]
        public void EffectsRunForTheirDurationAndRefresh()
        {
            var effects = new AbilityEffects();
            var handstand = Get(AbilityCatalog.Handstand);

            effects.Activate(3, handstand, 10);

            Assert.AreEqual(handstand.Magnitude, effects.Magnitude(3, AbilityEffectKind.ShowBonus, 20), 0.0001f);
            Assert.IsFalse(effects.IsActive(4, AbilityEffectKind.ShowBonus, 20));
            Assert.IsFalse(effects.IsActive(3, AbilityEffectKind.ShowBonus, 10 + handstand.DurationSeconds));

            effects.Activate(3, handstand, 100);
            Assert.IsTrue(effects.IsActive(3, AbilityEffectKind.ShowBonus, 100 + handstand.DurationSeconds - 1));
        }

        [Test]
        public void InstantAndVisualAbilitiesStartNoTimedEffect()
        {
            var effects = new AbilityEffects();
            effects.Activate(1, Get(AbilityCatalog.SmokeRing), 0);
            effects.Activate(1, Get(AbilityCatalog.LoudWhistle), 0);

            foreach (AbilityEffectKind kind in Enum.GetValues(typeof(AbilityEffectKind)))
            {
                Assert.IsFalse(effects.IsActive(1, kind, 1));
            }
        }

        [Test]
        public void DeliveryGrantChanceIsASmallChance()
        {
            var inventories = new AbilityInventories(new Random(4));
            var hits = 0;
            for (var i = 0; i < 2000; i++)
            {
                if (inventories.RollDeliveryGrant())
                {
                    hits++;
                }
            }

            Assert.Greater(hits, 0);
            Assert.Less(hits, 2000 * 0.4);
        }

        [Test]
        public void WhistleWakesEverySleepingCrewMember()
        {
            var factory = new BackRoomFactory(0, 0);
            factory.Interact(0, FactoryTarget.CrewStefan);
            factory.Interact(0, FactoryTarget.RollingTable);
            var random = new Random(1);
            for (var t = 0f; t < 21f * 60f; t += 1f)
            {
                factory.Tick(1f, random);
            }

            var stefan = factory.Crew[(int)CrewId.Stefan];
            Assert.IsTrue(stefan.IsAsleep);

            Assert.AreEqual(1, factory.WakeAllCrew());

            Assert.IsFalse(stefan.IsAsleep);
            Assert.AreEqual((int)CrewFatigue.AfterWakeUp, stefan.Fatigue);
            Assert.AreEqual(0, factory.WakeAllCrew());
        }

        [Test]
        public void EffectsSnapshotLoadsIntoAnotherCopyWithTimeLeft()
        {
            var host = new AbilityEffects();
            var ability = AbilityCatalog.All.First(a => a.Effect != AbilityEffectKind.None && a.DurationSeconds > 0f);
            host.Activate(7, ability, 100.0);

            var snapshot = host.Snapshot(100.0 + ability.DurationSeconds - 2.0);
            Assert.AreEqual(1, snapshot.Count);
            Assert.AreEqual(2f, snapshot[0].SecondsLeft, 0.01f);

            var late = new AbilityEffects();
            Assert.IsTrue(late.Load(snapshot[0].ClientId, snapshot[0].Kind, snapshot[0].SecondsLeft, snapshot[0].Magnitude, 5.0));
            Assert.AreEqual(ability.Magnitude, late.Magnitude(7, ability.Effect, 6.0));
            Assert.AreEqual(0f, late.Magnitude(7, ability.Effect, 7.5));
            Assert.AreEqual(0, host.Snapshot(100.0 + ability.DurationSeconds + 1.0).Count);
        }

        [Test]
        public void EffectsLoadRejectsBadValues()
        {
            var effects = new AbilityEffects();
            Assert.IsFalse(effects.Load(1, AbilityEffectKind.None, 5f, 0.1f, 0.0));
            Assert.IsFalse(effects.Load(1, (AbilityEffectKind)99, 5f, 0.1f, 0.0));
            Assert.IsFalse(effects.Load(1, AbilityEffectKind.ShowBonus, -1f, 0.1f, 0.0));
            Assert.IsFalse(effects.Load(1, AbilityEffectKind.ShowBonus, float.NaN, 0.1f, 0.0));
            Assert.IsFalse(effects.Load(1, AbilityEffectKind.ShowBonus, float.PositiveInfinity, 0.1f, 0.0));
            Assert.IsFalse(effects.Load(1, AbilityEffectKind.ShowBonus, 5f, float.NaN, 0.0));
            Assert.IsFalse(effects.IsActive(1, AbilityEffectKind.ShowBonus, 1.0));
        }
    }
}
