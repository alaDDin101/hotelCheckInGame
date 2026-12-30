using CheckoutAtDawn.Core;
using CheckoutAtDawn.Net;
using NUnit.Framework;

namespace CheckoutAtDawn.Tests
{
    public sealed class SteamLifecycleTests
    {
        [TearDown]
        public void TearDown()
        {
            FakeSteam.EndSession();
            GameNetwork.Shutdown();
        }

        [Test]
        public void SteamStaysInitializedAcrossSessionEnd()
        {
            var readyBefore = FakeSteam.TryInit();
            FakeSteam.Shutdown();
            GameNetwork.Shutdown();

            Assert.AreEqual(readyBefore, FakeSteam.Ready);
            if (readyBefore)
            {
                Assert.IsTrue(FakeSteam.TryInit());
                Assert.IsTrue(FakeSteam.Ready);
            }
        }

        [Test]
        public void LobbyLeaveIsRequestedOnSessionEnd()
        {
            FakeSteam.BindLobbyForTest(42);
            Assert.IsFalse(FakeSteam.LeaveRequested);

            FakeSteam.Shutdown();

            Assert.IsTrue(FakeSteam.LeaveRequested);
            Assert.IsFalse(FakeSteam.LobbyReady);
        }

        [Test]
        public void TransportFallbackStatusIsVisible()
        {
            GameNetwork.ApplyTransportStatusForTest(true, false, true, "ABCD");

            Assert.IsTrue(GameNetwork.Status.Contains("127.0.0.1"));
            Assert.IsTrue(GameNetwork.Status.Contains("timed out"));
            Assert.AreEqual(GameNetwork.LoopbackFallbackStatus("ABCD") + GameNetwork.SpacewarStatusSuffix(), GameNetwork.Status);
        }

        [Test]
        public void HostLobbyCreatedAfterSessionEndIsLeft()
        {
            FakeSteam.BindLobbyForTest(0);
            FakeSteam.Shutdown();
            FakeSteam.ApplyStaleHostLobbyForTest(77);

            Assert.IsTrue(FakeSteam.LeaveRequested);
            Assert.IsFalse(FakeSteam.LobbyReady);
        }

        [Test]
        public void SpacewarAppIdLimitationIsVisible()
        {
            Assert.AreEqual(480u, FakeSteam.AppId);
            Assert.IsTrue(FakeSteam.UsingSpacewarAppId);
            Assert.IsTrue(FakeSteam.SpacewarLimitation.Contains("480"));
            Assert.IsTrue(FakeSteam.SpacewarLimitation.Contains("Spacewar"));
            Assert.IsTrue(Loc.Has("lobby.spacewar"));
            Assert.IsTrue(Loc.T("lobby.spacewar").Contains("480"));
            Assert.AreEqual("480", System.IO.File.ReadAllText("steam_appid.txt").Trim());
        }
    }
}
