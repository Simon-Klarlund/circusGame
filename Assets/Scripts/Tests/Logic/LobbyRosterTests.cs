using CircusGame.Lobby;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class LobbyRosterTests
    {
        const ulong k_Host = 0;

        [Test]
        public void HostAloneIsEveryoneReady()
        {
            var lobby = new LobbyRoster();
            lobby.Add(k_Host);
            Assert.IsTrue(lobby.EveryoneReady(k_Host));
            Assert.IsFalse(lobby.Started);
        }

        [Test]
        public void FriendMustPressReady()
        {
            var lobby = new LobbyRoster();
            lobby.Add(k_Host);
            lobby.Add(1);
            Assert.IsFalse(lobby.EveryoneReady(k_Host));
            Assert.IsTrue(lobby.SetReady(1, true));
            Assert.IsTrue(lobby.EveryoneReady(k_Host));
            Assert.AreEqual(1, lobby.ReadyCount);
            Assert.IsTrue(lobby.SetReady(1, false));
            Assert.IsFalse(lobby.EveryoneReady(k_Host));
        }

        [Test]
        public void OnlyHostCanStartAndOnlyOnce()
        {
            var lobby = new LobbyRoster();
            lobby.Add(k_Host);
            lobby.Add(1);
            Assert.IsFalse(lobby.TryStart(1, k_Host));
            Assert.IsTrue(lobby.TryStart(k_Host, k_Host), "the host may start before everyone is ready");
            Assert.IsTrue(lobby.Started);
            Assert.IsFalse(lobby.TryStart(k_Host, k_Host));
            Assert.IsFalse(lobby.SetReady(1, true), "ready means nothing after the start");
        }

        [Test]
        public void LeavingDropsReadyFlag()
        {
            var lobby = new LobbyRoster();
            lobby.Add(k_Host);
            lobby.Add(2);
            lobby.SetReady(2, true);
            Assert.IsTrue(lobby.Remove(2));
            Assert.IsFalse(lobby.IsReady(2));
            Assert.AreEqual(1, lobby.Players.Count);
            Assert.IsFalse(lobby.Add(k_Host));
        }

        [Test]
        public void UnknownPlayerCannotBeReady()
        {
            var lobby = new LobbyRoster();
            Assert.IsFalse(lobby.SetReady(5, true));
        }

        [Test]
        public void SetStateMirrorsServerAndIgnoresStrangers()
        {
            var lobby = new LobbyRoster();
            lobby.SetState(false, new ulong[] { 0, 1, 3 }, new ulong[] { 1, 9 });
            Assert.AreEqual(3, lobby.Players.Count);
            Assert.IsTrue(lobby.IsReady(1));
            Assert.IsFalse(lobby.IsReady(9));
            lobby.SetState(true, new ulong[] { 0 }, null);
            Assert.IsTrue(lobby.Started);
            Assert.AreEqual(1, lobby.Players.Count);
        }

        [Test]
        public void ResetEmptiesTheLobby()
        {
            var lobby = new LobbyRoster();
            lobby.Add(k_Host);
            lobby.TryStart(k_Host, k_Host);
            lobby.Reset();
            Assert.IsFalse(lobby.Started);
            Assert.AreEqual(0, lobby.Players.Count);
        }
    }
}
