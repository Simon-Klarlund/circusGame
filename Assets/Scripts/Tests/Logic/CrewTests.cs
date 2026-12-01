using System;
using CircusGame.Night;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class CrewTests
    {
        const ulong k_Host = 0;
        const ulong k_Client = 1;

        static CrewMemberState Stefan(BackRoomFactory factory) => factory.Crew[(int)CrewId.Stefan];

        /// <summary>Calls Stefan and puts her on <paramref name="post"/>.</summary>
        static void PutStefanOn(BackRoomFactory factory, FactoryTarget post)
        {
            Assert.AreEqual(FactoryAction.CallCrew, factory.Interact(k_Host, FactoryTarget.CrewStefan));
            Assert.AreEqual(FactoryAction.AssignCrew, factory.Interact(k_Host, post));
        }

        /// <summary>A factory with a plain blend of 10 portions on the rolling table.</summary>
        static BackRoomFactory WithBlendOnRollingTable(int papers = 20)
        {
            var factory = new BackRoomFactory(1, papers);
            factory.Interact(k_Client, FactoryTarget.TobaccoShelf);
            factory.Interact(k_Client, FactoryTarget.BlendBowl);
            factory.Interact(k_Client, FactoryTarget.BlendBowl);
            factory.Interact(k_Client, FactoryTarget.RollingTable);
            Assert.IsFalse(factory.RollingBlend.IsEmpty);
            return factory;
        }

        [Test]
        public void CrewRestUntilCalled()
        {
            var factory = new BackRoomFactory();
            foreach (var crew in factory.Crew)
            {
                Assert.AreEqual(FactoryTarget.None, crew.Post);
                Assert.IsFalse(crew.IsFollowing);
                Assert.AreEqual(0, crew.Fatigue);
            }
        }

        [Test]
        public void CallingMakesTheCrewMemberFollowAndCallingAgainSendsThemToRest()
        {
            var factory = new BackRoomFactory();
            Assert.AreEqual(FactoryAction.CallCrew, factory.Interact(k_Host, FactoryTarget.CrewStefan));
            Assert.AreEqual(k_Host, Stefan(factory).Following);
            Assert.AreSame(Stefan(factory), factory.CrewFollowing(k_Host));

            Assert.AreEqual(FactoryAction.DismissCrew, factory.Interact(k_Host, FactoryTarget.CrewStefan));
            Assert.IsFalse(Stefan(factory).IsFollowing);
        }

        [Test]
        public void APlayerLeadsOneCrewMemberAndCannotTakeAnotherPlayersFollower()
        {
            var factory = new BackRoomFactory();
            factory.Roster.HireAll();
            factory.Interact(k_Host, FactoryTarget.CrewStefan);

            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.CrewMouse));
            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Client, FactoryTarget.CrewStefan));
            Assert.AreEqual(FactoryAction.CallCrew, factory.Plan(k_Client, FactoryTarget.CrewMouse));
        }

        [Test]
        public void EOnAFreePostPutsTheFollowerToWorkThere()
        {
            var factory = new BackRoomFactory();
            PutStefanOn(factory, FactoryTarget.RollingTable);

            Assert.AreEqual(FactoryTarget.RollingTable, Stefan(factory).Post);
            Assert.IsFalse(Stefan(factory).IsFollowing);
            Assert.AreSame(Stefan(factory), factory.CrewAt(FactoryTarget.RollingTable));
        }

        [Test]
        public void OnlyOneCrewMemberPerPost()
        {
            var factory = new BackRoomFactory();
            factory.Roster.HireAll();
            PutStefanOn(factory, FactoryTarget.RollingTable);
            factory.Interact(k_Host, FactoryTarget.CrewMouse);

            Assert.AreNotEqual(FactoryAction.AssignCrew, factory.Plan(k_Host, FactoryTarget.RollingTable));
            Assert.AreEqual(FactoryAction.AssignCrew, factory.Plan(k_Host, FactoryTarget.BlendBowl));
        }

        [Test]
        public void OtherStationsAreNotPosts()
        {
            var factory = new BackRoomFactory();
            factory.Interact(k_Host, FactoryTarget.CrewStefan);
            Assert.AreEqual(FactoryAction.TakeTobacco, factory.Plan(k_Host, FactoryTarget.TobaccoShelf));
        }

        [Test]
        public void CallingACrewMemberAtAPostTakesThemOff()
        {
            var factory = new BackRoomFactory();
            PutStefanOn(factory, FactoryTarget.RollingTable);

            Assert.AreEqual(FactoryAction.CallCrew, factory.Interact(k_Client, FactoryTarget.CrewStefan));
            Assert.AreEqual(FactoryTarget.None, Stefan(factory).Post);
            Assert.AreEqual(k_Client, Stefan(factory).Following);
        }

        [Test]
        public void StefanRollsTopQualityIntoThePackHolderWhenTheJobIsDone()
        {
            var factory = WithBlendOnRollingTable();
            PutStefanOn(factory, FactoryTarget.RollingTable);
            var portions = factory.RollingBlend.Count;
            var random = new Random(1);

            factory.Tick(CrewDefinition.Get(CrewId.Stefan).JobSeconds - 1f, random);
            Assert.AreEqual(0, factory.PackHolder.Count, "Not done yet");

            factory.Tick(1f, random);
            Assert.AreEqual(1, factory.PackHolder.Count);
            Assert.AreEqual(portions - 1, factory.RollingBlend.Count);
            Assert.AreEqual(19, factory.PaperStock);
            Assert.IsTrue(RollQuality.IsTopQuality(factory.PackHolder.QualitySum));
        }

        [Test]
        public void TheMouseLetsAboutHalfFallApart()
        {
            var mouse = CrewDefinition.Get(CrewId.Mouse);
            var random = new Random(7);
            var fellApart = 0;
            for (var i = 0; i < 1000; i++)
            {
                if (RollQuality.FallsApart(mouse.RollCigarette(BackRoomFactory.StartingTobaccoQuality, random)))
                {
                    fellApart++;
                }
            }

            Assert.That(fellApart, Is.InRange(350, 650));
        }

        [Test]
        public void StefanNeverLetsOneFallApart()
        {
            var stefan = CrewDefinition.Get(CrewId.Stefan);
            var random = new Random(3);
            for (var i = 0; i < 200; i++)
            {
                Assert.IsFalse(RollQuality.FallsApart(stefan.RollCigarette(0, random)));
            }
        }

        [Test]
        public void CrewWaitWithoutABlendOrPaper()
        {
            var factory = new BackRoomFactory();
            PutStefanOn(factory, FactoryTarget.RollingTable);

            factory.Tick(60f, new Random(1));

            Assert.AreEqual(0, factory.CigarettesRolled);
            Assert.IsNotEmpty(factory.CrewWaitReason(Stefan(factory)));
        }

        [Test]
        public void CrewAtTheRollingTablePacksAFullPackOntoTheWorkbench()
        {
            var factory = WithBlendOnRollingTable(30);
            factory.Roster.HireAll();
            factory.Interact(k_Host, FactoryTarget.CrewBlindMan);
            factory.Interact(k_Host, FactoryTarget.RollingTable);
            var blindMan = CrewDefinition.Get(CrewId.BlindMan);
            var random = new Random(5);

            // Ten portions fill the pack; the next job would pack it, but the blend is used up.
            for (var i = 0; i < BlendCalculator.PortionsPerBlend; i++)
            {
                factory.Tick(blindMan.JobSeconds, random);
            }

            Assert.IsTrue(factory.RollingBlend.IsEmpty);
            Assert.AreEqual(PackHolder.CigarettesPerPack, factory.PackHolder.Count);
        }

        [Test]
        public void CrewMoveAPartialPackOfAnotherBlendToTheWorkbench()
        {
            var factory = WithBlendOnRollingTable();
            factory.PackHolder.Load(4, Additive.Chili, 200);
            PutStefanOn(factory, FactoryTarget.RollingTable);

            Assert.IsEmpty(factory.CrewWaitReason(Stefan(factory)), "a holder with another blend must not block the crew");
            factory.Tick(CrewDefinition.Get(CrewId.Stefan).JobSeconds, new Random(1));

            Assert.AreEqual(1, factory.PackHolder.Count);
            Assert.AreEqual(factory.RollingBlend.Additive, factory.PackHolder.Additive);
            var bench = factory.Workbench;
            Assert.AreEqual(1, bench.Count);
            Assert.AreEqual(NightItemKind.Pack, bench[0].Kind);
            Assert.AreEqual(Additive.Chili, bench[0].Additive);
            Assert.AreEqual(4, bench[0].Count);
        }

        [Test]
        public void CrewAtTheBowlBlendByTheLastRecipeOntoTheRollingTable()
        {
            var factory = new BackRoomFactory(3, 20);

            // A player makes a cherry blend with two scoops and keeps it.
            factory.Interact(k_Client, FactoryTarget.TobaccoShelf);
            factory.Interact(k_Client, FactoryTarget.BlendBowl);
            factory.Interact(k_Client, FactoryTarget.CherryJar);
            factory.Interact(k_Client, FactoryTarget.CherryJar);
            factory.Interact(k_Client, FactoryTarget.BlendBowl);
            Assert.AreEqual(Additive.Cherry, factory.RecipeAdditive);
            Assert.AreEqual(2, factory.RecipeScoops);

            PutStefanOn(factory, FactoryTarget.BlendBowl);
            factory.Tick(CrewDefinition.Get(CrewId.Stefan).JobSeconds, new Random(1));

            Assert.AreEqual(1, factory.TobaccoStock);
            Assert.AreEqual(Additive.Cherry, factory.RollingBlend.Additive);
            Assert.IsFalse(factory.Bowl.HasTobacco, "The bowl stays free for players");

            // The rolling table is taken now, so the next blend goes on the workbench.
            factory.Tick(CrewDefinition.Get(CrewId.Stefan).JobSeconds, new Random(1));
            Assert.AreEqual(0, factory.TobaccoStock);
            Assert.AreEqual(1, factory.Workbench.Count);
        }

        [Test]
        public void CrewDoNotWorkByDay()
        {
            var factory = WithBlendOnRollingTable();
            PutStefanOn(factory, FactoryTarget.RollingTable);
            factory.SetNight(false);

            factory.Tick(60f, new Random(1));

            Assert.AreEqual(0, factory.CigarettesRolled);
        }

        [Test]
        public void AFollowerGoesToRestWhenTheirPlayerLeaves()
        {
            var factory = new BackRoomFactory();
            factory.Roster.HireAll();
            factory.Interact(k_Client, FactoryTarget.CrewMouse);

            factory.RemovePlayer(k_Client);

            Assert.IsFalse(factory.Crew[(int)CrewId.Mouse].IsFollowing);
        }

        [Test]
        public void ACrewStateLoadsIntoAMirror()
        {
            var mirror = new BackRoomFactory(0, 0);
            mirror.LoadCrew(new[] { FactoryTarget.RollingTable, FactoryTarget.None, FactoryTarget.Workbench },
                new[] { CrewMemberState.NoPlayer, k_Client, CrewMemberState.NoPlayer }, Additive.Chili, 2);

            Assert.AreEqual(FactoryTarget.RollingTable, mirror.Crew[0].Post);
            Assert.AreEqual(k_Client, mirror.Crew[1].Following);
            Assert.AreEqual(FactoryTarget.None, mirror.Crew[2].Post, "Not a post");
            Assert.AreEqual("2 scoops of chili", mirror.RecipeText());
        }
    }
}
