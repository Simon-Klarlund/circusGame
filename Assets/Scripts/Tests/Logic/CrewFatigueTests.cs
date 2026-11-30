using System;
using CircusGame.Night;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class CrewFatigueTests
    {
        const ulong k_Host = 0;
        const float k_Minute = 60f;

        static CrewMemberState Stefan(BackRoomFactory factory) => factory.Crew[(int)CrewId.Stefan];

        static BackRoomFactory WithStefanOnRollingTable()
        {
            var factory = new BackRoomFactory(0, 0);
            factory.Interact(k_Host, FactoryTarget.CrewStefan);
            factory.Interact(k_Host, FactoryTarget.RollingTable);
            return factory;
        }

        /// <summary>Ticks in one-second steps, like frames, so whole-point changes add up the way they do in play.</summary>
        static void Run(BackRoomFactory factory, float seconds)
        {
            var random = new Random(1);
            for (var t = 0f; t < seconds; t += 1f)
            {
                factory.Tick(1f, random);
            }
        }

        [Test]
        public void AWholeNightAtAPostGivesEighty()
        {
            Assert.AreEqual(80f, CrewFatigue.Step(0f, 20f * k_Minute, true), 0.01f);
        }

        [Test]
        public void ADayOfRestTakesForty()
        {
            Assert.AreEqual(40f, CrewFatigue.Step(80f, 20f * k_Minute, false), 0.01f);
            Assert.AreEqual(0f, CrewFatigue.Step(10f, 20f * k_Minute, false));
        }

        [Test]
        public void TiredCrewWorkSlower()
        {
            Assert.AreEqual(1f, CrewFatigue.Speed(49f));
            Assert.AreEqual(CrewFatigue.TiredSpeed, CrewFatigue.Speed(50f));
        }

        [Test]
        public void StandingAtAPostAtNightTires()
        {
            var factory = WithStefanOnRollingTable();
            Run(factory, 5f * k_Minute);
            Assert.AreEqual(20f, Stefan(factory).FatigueLevel, 0.05f);
        }

        [Test]
        public void TheBunkRests()
        {
            var factory = WithStefanOnRollingTable();
            Run(factory, 10f * k_Minute);
            factory.Interact(k_Host, FactoryTarget.CrewStefan);
            factory.Interact(k_Host, FactoryTarget.CrewStefan);
            Assert.IsFalse(Stefan(factory).IsFollowing);

            Run(factory, 5f * k_Minute);

            Assert.AreEqual(30f, Stefan(factory).FatigueLevel, 0.05f);
        }

        [Test]
        public void ExhaustedCrewFallAsleepAndAPlayerWakesThem()
        {
            var factory = WithStefanOnRollingTable();
            Run(factory, 21f * k_Minute);
            Assert.IsTrue(Stefan(factory).IsAsleep);
            Assert.AreEqual(FactoryAction.WakeCrew, factory.Plan(k_Host, FactoryTarget.CrewStefan));

            factory.Interact(k_Host, FactoryTarget.CrewStefan);

            Assert.IsFalse(Stefan(factory).IsAsleep);
            Assert.AreEqual((int)CrewFatigue.AfterWakeUp, Stefan(factory).Fatigue);
            Assert.AreEqual(FactoryTarget.RollingTable, Stefan(factory).Post, "Waking keeps them at the post");
        }

        [Test]
        public void ASleepingCrewMemberDoesNotWork()
        {
            var factory = new BackRoomFactory(1, 20);
            factory.Interact(k_Host, FactoryTarget.TobaccoShelf);
            factory.Interact(k_Host, FactoryTarget.BlendBowl);
            factory.Interact(k_Host, FactoryTarget.BlendBowl);
            factory.Interact(k_Host, FactoryTarget.RollingTable);
            factory.Interact(k_Host, FactoryTarget.CrewStefan);
            factory.Interact(k_Host, FactoryTarget.RollingTable);

            // Ten cigarettes use the blend up well before she is exhausted; asleep, she stops tiring and working.
            Run(factory, 21f * k_Minute);
            Assert.IsTrue(Stefan(factory).IsAsleep);
            var rolled = factory.CigarettesRolled;
            Run(factory, k_Minute);
            Assert.AreEqual(rolled, factory.CigarettesRolled);
        }

        [Test]
        public void MorningWakesEveryoneAndTheDayRests()
        {
            var factory = WithStefanOnRollingTable();
            Run(factory, 21f * k_Minute);
            factory.SetNight(false);

            Run(factory, 20f * k_Minute);

            Assert.IsFalse(Stefan(factory).IsAsleep);
            Assert.AreEqual(40f, Stefan(factory).FatigueLevel, 0.1f);
        }

        [Test]
        public void CoffeeTakesThirtyOffAndWakes()
        {
            var factory = WithStefanOnRollingTable();
            Run(factory, 21f * k_Minute);

            factory.GiveCoffee(CrewId.Stefan);

            Assert.IsFalse(Stefan(factory).IsAsleep);
            Assert.AreEqual(50f, Stefan(factory).FatigueLevel, 0.1f);
        }

        [Test]
        public void FatigueLoadsIntoAMirror()
        {
            var mirror = new BackRoomFactory(0, 0);
            mirror.LoadCrew(new[] { FactoryTarget.RollingTable, FactoryTarget.None, FactoryTarget.None },
                new[] { CrewMemberState.NoPlayer, CrewMemberState.NoPlayer, CrewMemberState.NoPlayer }, Additive.None, 0,
                new[] { 85, 10, 0 }, new[] { true, false, false });

            Assert.AreEqual(85, mirror.Crew[0].Fatigue);
            Assert.IsTrue(mirror.Crew[0].IsAsleep);
            Assert.AreEqual(FactoryAction.WakeCrew, mirror.Plan(k_Host, FactoryTarget.CrewStefan));
        }
    }
}
