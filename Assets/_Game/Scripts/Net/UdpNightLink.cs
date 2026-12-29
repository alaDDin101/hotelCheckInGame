using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using CheckoutAtDawn.Core;
using CheckoutAtDawn.Economy;
using UnityEngine;

namespace CheckoutAtDawn.Net
{
    public sealed class UdpNightLink : MonoBehaviour
    {
        UdpClient socket;
        IPEndPoint hostEnd;
        float sendTimer;

        void Start()
        {
            enabled = false;
            return;
        }

        void StartLegacy()
        {
            var session = RunSession.Ensure();
            var code = session.Mode == SessionMode.Client ? session.JoinCode : session.LobbyCode;
            if (string.IsNullOrEmpty(code) || session.Mode == SessionMode.Solo)
            {
                enabled = false;
                return;
            }

            var port = PortFor(code);
            try
            {
                if (session.Mode == SessionMode.Host)
                {
                    socket = new UdpClient(port);
                    socket.Client.ReceiveTimeout = 1;
                }
                else
                {
                    socket = new UdpClient(0);
                    hostEnd = new IPEndPoint(IPAddress.Loopback, port);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("Night link failed: " + e.Message);
                enabled = false;
            }
        }

        void Update()
        {
            FakeSteam.Tick();
            var session = RunSession.Instance;
            var night = NightDirector.Instance;
            if (socket == null || session == null || night == null)
            {
                return;
            }

            if (session.Mode == SessionMode.Host)
            {
                ReceiveInputs();
                sendTimer -= Time.deltaTime;
                if (sendTimer <= 0f && night.Clock != null && night.Wallet != null)
                {
                    sendTimer = 1f / 30f;
                    var snap = NightSync.Capture(night);
                    var payload = Encoding.UTF8.GetBytes(snap.Elapsed.ToString("0.00") + "|" + snap.Wallet + "|" + snap.GuestCount + "|" + snap.GuestSummary);
                    if (hostEnd != null)
                    {
                        socket.Send(payload, payload.Length, hostEnd);
                    }
                }
            }
            else
            {
                SendInput();
                ReceiveSnapshot(night);
            }
        }

        void OnDestroy()
        {
            if (socket != null)
            {
                socket.Close();
            }
        }

        void ReceiveInputs()
        {
            try
            {
                while (socket.Available > 0)
                {
                    IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                    socket.Receive(ref remote);
                    hostEnd = remote;
                    var session = RunSession.Ensure();
                    if (session.PlayerCount < 4)
                    {
                        session.PlayerCount = 2;
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        void SendInput()
        {
            var player = CheckoutAtDawn.Player.PlayerAvatar.Local;
            if (player == null)
            {
                return;
            }

            var p = player.transform.position;
            var payload = Encoding.UTF8.GetBytes("P|" + p.x.ToString("0.00") + "|" + p.y.ToString("0.00") + "|" + p.z.ToString("0.00"));
            socket.Send(payload, payload.Length, hostEnd);
        }

        void ReceiveSnapshot(NightDirector night)
        {
            try
            {
                while (socket.Available > 0)
                {
                    IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                    var data = socket.Receive(ref remote);
                    var text = Encoding.UTF8.GetString(data);
                    var parts = text.Split('|');
                    if (parts.Length < 3 || night.Clock == null || night.Wallet == null)
                    {
                        continue;
                    }

                    night.Clock.SetElapsed(float.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture));
                    var wallet = int.Parse(parts[1]);
                    var delta = wallet - night.Wallet.Coins;
                    if (delta > 0) night.Wallet.Add(delta);
                    else if (delta < 0) night.Wallet.SpendAvailable(-delta);
                }
            }
            catch (Exception)
            {
            }
        }

        public static int PortFor(string code)
        {
            var hash = 0;
            for (var i = 0; i < code.Length; i++)
            {
                hash = hash * 33 + code[i];
            }

            return 20000 + Math.Abs(hash % 10000);
        }
    }
}
