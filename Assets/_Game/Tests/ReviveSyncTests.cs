using System.Reflection;
using CheckoutAtDawn.Core;
using CheckoutAtDawn.Player;
using NUnit.Framework;
using UnityEngine;

namespace CheckoutAtDawn.Tests
{
    public sealed class ReviveSyncTests
    {
        GameObject localObject;
        GameObject remoteObject;
        GameObject sessionObject;
        SessionMode previousMode;
        bool hadSession;

        [SetUp]
        public void SetUp()
        {
            PlayerAvatar.CreatingRemote = false;
            PlayerAvatar.All.Clear();
            hadSession = RunSession.Instance != null;
            previousMode = hadSession ? RunSession.Instance.Mode : SessionMode.Solo;
        }

        [TearDown]
        public void TearDown()
        {
            if (localObject != null)
            {
                Object.DestroyImmediate(localObject);
            }

            if (remoteObject != null)
            {
                Object.DestroyImmediate(remoteObject);
            }

            if (sessionObject != null)
            {
                if (RunSession.Instance != null && RunSession.Instance.gameObject == sessionObject)
                {
                    typeof(RunSession).GetProperty("Instance").SetValue(null, null);
                }

                Object.DestroyImmediate(sessionObject);
            }

            PlayerAvatar.CreatingRemote = false;
            PlayerAvatar.All.Clear();
            if (hadSession && RunSession.Instance != null)
            {
                RunSession.Instance.Mode = previousMode;
            }
        }

        [Test]
        public void RemoteReviveClearsDownedWhenOnlyRemoteDownedIsSet()
        {
            var remote = MakeRemote();
            remote.RemoteDowned = true;
            Assert.IsTrue(remote.Downed);

            remote.Revive();

            Assert.IsFalse(remote.Downed);
            Assert.IsFalse(remote.RemoteDowned);
        }

        [Test]
        public void TickRemoteDownDoesNotRespawnBeforeTheTimerStarts()
        {
            var remote = MakeRemote();
            remote.RemoteDowned = true;

            remote.TickRemoteDown();

            Assert.IsTrue(remote.Downed);
            Assert.Greater(remote.DownRemaining, 0f);
        }

        [Test]
        public void ReviveRestoresSpectateCamera()
        {
            Camera camera;
            var local = MakeLocal(out camera);
            local.ApplyNetworkDown(true);
            camera.transform.position = new Vector3(9f, 3f, 4f);
            camera.transform.rotation = Quaternion.Euler(12f, 80f, 0f);

            local.Revive();

            Assert.IsFalse(local.Downed);
            Assert.AreSame(local.Motor.cameraPivot, camera.transform.parent);
            Assert.AreEqual(0f, camera.transform.localPosition.sqrMagnitude, 0.0001f);
            Assert.Less(Quaternion.Angle(camera.transform.localRotation, Quaternion.identity), 0.1f);
        }

        [Test]
        public void ReviveReparentsTheSpectateCameraToTheLocalPivot()
        {
            Camera camera;
            var local = MakeLocal(out camera);
            var teammate = MakeRemote();
            teammate.transform.position = new Vector3(6f, 0.1f, 2f);
            local.ApplyNetworkDown(true);

            var spectate = typeof(PlayerAvatar).GetMethod("SpectateTeammate", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(spectate);
            spectate.Invoke(local, null);

            Assert.AreSame(teammate.transform, camera.transform.parent);

            local.Revive();

            Assert.IsFalse(local.Downed);
            Assert.AreSame(local.Motor.cameraPivot, camera.transform.parent);
            Assert.AreEqual(0f, camera.transform.localPosition.sqrMagnitude, 0.0001f);
            Assert.Less(Quaternion.Angle(camera.transform.localRotation, Quaternion.identity), 0.1f);
        }

        [Test]
        public void ClientTimeoutDoesNotSelfRespawn()
        {
            var session = RunSession.Instance;
            if (session == null)
            {
                sessionObject = new GameObject("RunSession");
                session = sessionObject.AddComponent<RunSession>();
                typeof(RunSession).GetProperty("Instance").SetValue(null, session);
            }

            session.Mode = SessionMode.Client;

            Camera camera;
            var local = MakeLocal(out camera);
            var start = new Vector3(3f, 0.1f, 4f);
            local.transform.position = start;
            local.ApplyNetworkDown(true);
            SetDownTimer(local, 0f);

            InvokeTickDowned(local);

            Assert.IsTrue(local.Downed);
            Assert.AreEqual(start.x, local.transform.position.x, 0.001f);
            Assert.AreEqual(start.z, local.transform.position.z, 0.001f);
        }

        [Test]
        public void SoloTimeoutStillRespawnsAndRestoresCamera()
        {
            if (RunSession.Instance != null)
            {
                RunSession.Instance.Mode = SessionMode.Solo;
            }

            Camera camera;
            var local = MakeLocal(out camera);
            local.transform.position = new Vector3(3f, 0.1f, 4f);
            local.ApplyNetworkDown(true);
            camera.transform.position = new Vector3(9f, 3f, 4f);
            SetDownTimer(local, 0f);

            InvokeTickDowned(local);

            var spawn = HotelLayout.SpawnPoint(GameConfig.Current.hotel.floorGap) + Vector3.up * 0.1f;
            Assert.IsFalse(local.Downed);
            Assert.AreEqual(spawn.x, local.transform.position.x, 0.001f);
            Assert.AreEqual(spawn.z, local.transform.position.z, 0.001f);
            Assert.AreEqual(0f, camera.transform.localPosition.sqrMagnitude, 0.0001f);
        }

        PlayerAvatar MakeLocal(out Camera camera)
        {
            localObject = new GameObject("Player");
            localObject.AddComponent<CharacterController>();
            var pivot = new GameObject("CameraPivot");
            pivot.transform.SetParent(localObject.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var cameraObject = new GameObject("PlayerCamera");
            cameraObject.transform.SetParent(pivot.transform, false);
            camera = cameraObject.AddComponent<Camera>();
            var motor = localObject.AddComponent<FirstPersonController>();
            motor.cameraPivot = pivot.transform;
            var avatar = localObject.AddComponent<PlayerAvatar>();
            avatar.viewCamera = camera;
            InvokeAwake(avatar);
            return avatar;
        }

        PlayerAvatar MakeRemote()
        {
            remoteObject = new GameObject("Remote_1");
            remoteObject.AddComponent<CharacterController>();
            PlayerAvatar.CreatingRemote = true;
            var avatar = remoteObject.AddComponent<PlayerAvatar>();
            InvokeAwake(avatar);
            PlayerAvatar.CreatingRemote = false;
            avatar.RemoteControlled = true;
            return avatar;
        }

        static void InvokeAwake(MonoBehaviour behaviour)
        {
            var method = behaviour.GetType().GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(method);
            method.Invoke(behaviour, null);
        }

        static void SetDownTimer(PlayerAvatar player, float value)
        {
            var field = typeof(PlayerAvatar).GetField("downTimer", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(field);
            field.SetValue(player, value);
        }

        static void InvokeTickDowned(PlayerAvatar player)
        {
            var method = typeof(PlayerAvatar).GetMethod("TickDowned", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(method);
            method.Invoke(player, null);
        }
    }
}
