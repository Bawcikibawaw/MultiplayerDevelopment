using System;
using System.Collections.Generic;
using Epic.OnlineServices.P2P;
using FishNet;
using FishNet.Managing;
using FishNet.Plugins.FishyEOS.Util;
using FishNet.Transporting;
using FishNet.Transporting.FishyEOSPlugin;
using UnityEngine;

public class ConnectionHud : MonoBehaviour
{
    public static readonly List<Func<string>> Panels = new List<Func<string>>();

    private static string _flashText = string.Empty;
    private static float _flashUntil = -1f;

    private NetworkManager _nm;
    private LocalConnectionState _serverState = LocalConnectionState.Stopped;
    private LocalConnectionState _clientState = LocalConnectionState.Stopped;
    private bool _wasGuestConnected;
    private bool _userStoppedClient;

    private string _address = "127.0.0.1";
    private ushort _port = 7770;

    // Homework 3 Step 6 — Three fields for Unity Relay
    private string _joinCode = "";
    private string _relayCode = "";
    private bool _relayBusy;

    // Homework 5 Step 4 (Notes 5.2) — FishyEOS P2P Product User IDs
    private string _myId = "";      // the host shows it
    private string _hostId = "";    // the guest pastes it

    // Homework 5 Step 6 (Notes 6) — Direct or relayed monitoring and Force relay toggle
    private bool _forceRelay;
    private bool _relayWasForced;
    private ulong _peerNotifyId;

    public static void Flash(string message, float duration = 2.5f)
    {
        _flashText = message;
        _flashUntil = Time.unscaledTime + duration;
        Debug.Log($"[HUD Flash] {message}");
    }

    private void Awake()
    {
        Panels.Clear();
        _flashText = string.Empty;
        _flashUntil = -1f;
        _relayCode = "";
        _relayBusy = false;
        _myId = "";
        _hostId = "";
    }

    private void Start()
    {
        _nm = InstanceFinder.NetworkManager;
        if (_nm == null) return;

        _nm.ServerManager.OnServerConnectionState += OnServerState;
        _nm.ClientManager.OnClientConnectionState += OnClientState;
    }

    private void OnDestroy()
    {
        if (_peerNotifyId != 0)
        {
            EOS.GetCachedP2PInterface()?.RemoveNotifyPeerConnectionEstablished(_peerNotifyId);
            _peerNotifyId = 0;
        }

        if (_nm == null) return;

        if (_nm.ServerManager != null)
            _nm.ServerManager.OnServerConnectionState -= OnServerState;
        if (_nm.ClientManager != null)
            _nm.ClientManager.OnClientConnectionState -= OnClientState;
    }

    // Homework 5 Step 4 (Notes 5.2) & Step 6 (Notes 6)
    private void ApplyForceRelay()
    {
        if (_forceRelay)
        {
            var relay = new SetRelayControlOptions { RelayControl = RelayControl.ForceRelays };
            EOS.GetCachedP2PInterface()?.SetRelayControl(ref relay);
            _relayWasForced = true;
        }
        else if (_relayWasForced)
        {
            var relay = new SetRelayControlOptions { RelayControl = RelayControl.AllowRelays };
            EOS.GetCachedP2PInterface()?.SetRelayControl(ref relay);
            _relayWasForced = false;
        }
    }

    private void HostP2P()
    {
        if (_nm == null) _nm = InstanceFinder.NetworkManager;
        if (_nm == null) return;

        ApplyForceRelay();
        _nm.ServerManager.StartConnection(); // logs in, then listens on the socket
        _nm.ClientManager.StartConnection(); // the host's own client. No address
    }

    private void JoinP2P()
    {
        if (_nm == null) _nm = InstanceFinder.NetworkManager;
        if (_nm == null) return;

        ApplyForceRelay();
        FishyEOS eos = _nm.TransportManager.GetTransport<FishyEOS>();
        if (eos != null)
            eos.RemoteProductUserId = _hostId.Trim(); // BEFORE StartConnection
        _nm.ClientManager.StartConnection();
    }

    private void WatchConnections()
    {
        P2PInterface p2p = EOS.GetCachedP2PInterface();
        if (p2p == null) return;

        if (_peerNotifyId != 0)
        {
            p2p.RemoveNotifyPeerConnectionEstablished(_peerNotifyId);
            _peerNotifyId = 0;
        }

        var options = new AddNotifyPeerConnectionEstablishedOptions { LocalUserId = EOS.LocalProductUserId };
        _peerNotifyId = p2p.AddNotifyPeerConnectionEstablished(ref options, null, OnPeer);
    }

    private void OnPeer(ref OnPeerConnectionEstablishedInfo info)
    {
        Debug.Log($"[P2P] {info.RemoteUserId}: {info.NetworkType}"); // Direct… or RelayedConnection
    }

    private void OnServerState(ServerConnectionStateArgs args)
    {
        _serverState = args.ConnectionState;
        if (args.ConnectionState == LocalConnectionState.Started)
        {
            FishyEOS eos = _nm.TransportManager.GetTransport<FishyEOS>();
            if (eos != null)
                _myId = eos.LocalProductUserId;
            ApplyForceRelay();
            WatchConnections();
        }
        else if (args.ConnectionState == LocalConnectionState.Stopped)
        {
            _myId = "";
        }
    }

    private void OnClientState(ClientConnectionStateArgs args)
    {
        _clientState = args.ConnectionState;
        bool isHost = _nm != null && _nm.ServerManager.Started;

        if (args.ConnectionState == LocalConnectionState.Started)
        {
            _wasGuestConnected = !isHost;
            _userStoppedClient = false;
        }
        else if (args.ConnectionState == LocalConnectionState.Stopped)
        {
            if (_wasGuestConnected && !_userStoppedClient && !isHost)
            {
                Flash("HOST LEFT");
            }
            _wasGuestConnected = false;
            _userStoppedClient = false;
        }
    }

    // Homework 3 Step 6 — Two async void methods for Unity Relay
    private async void HostViaRelay()
    {
        NetworkManager nm = _nm != null ? _nm : InstanceFinder.NetworkManager;
        if (nm == null || _relayBusy) return;

        _relayBusy = true;
        _relayCode = await RelayLink.StartHostAsync(nm);
        _relayBusy = false;
    }

    private async void JoinViaRelay()
    {
        NetworkManager nm = _nm != null ? _nm : InstanceFinder.NetworkManager;
        if (nm == null || _relayBusy) return;

        _relayBusy = true;
        await RelayLink.StartClientAsync(nm, _joinCode);
        _relayBusy = false;
    }

    private void OnGUI()
    {
        NetworkManager nm = _nm != null ? _nm : InstanceFinder.NetworkManager;
        if (nm == null)
        {
            GUI.Box(new Rect(10, 10, 280, 40), "NetworkManager not found in scene.");
            return;
        }

        GUILayout.BeginArea(new Rect(10, 10, 380, Screen.height - 20));
        GUILayout.BeginVertical("box");

        bool serverStarted = nm.ServerManager.Started;
        bool clientStarted = nm.ClientManager.Started;
        bool nothingRunning = _serverState == LocalConnectionState.Stopped
            && _clientState == LocalConnectionState.Stopped
            && !serverStarted
            && !clientStarted;
        string role = (serverStarted && clientStarted) ? "[Host]" : serverStarted ? "[Server]" : clientStarted ? "[Client]" : "[Offline]";

        GUILayout.Label($"<b>FishNet Pong HUD</b> {role} (Port {_port})");

        GUILayout.BeginHorizontal();
        GUILayout.Label("IP:", GUILayout.Width(28));
        _address = GUILayout.TextField(_address, GUILayout.Width(135));
        string portStr = GUILayout.TextField(_port.ToString(), GUILayout.Width(55));
        ushort.TryParse(portStr, out _port);
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        if (!serverStarted)
        {
            if (GUILayout.Button("Start Server"))
            {
                nm.TransportManager.Transport.SetPort(_port);
                nm.ServerManager.StartConnection();
            }
        }
        else
        {
            if (GUILayout.Button("Stop Server"))
            {
                _relayCode = "";
                _myId = "";
                nm.ServerManager.StopConnection(true);
            }
        }

        if (!clientStarted)
        {
            if (GUILayout.Button("Start Client"))
            {
                nm.TransportManager.Transport.SetClientAddress(_address);
                nm.TransportManager.Transport.SetPort(_port);
                nm.ClientManager.StartConnection();
            }
        }
        else
        {
            if (GUILayout.Button("Stop Client"))
            {
                _userStoppedClient = true;
                nm.ClientManager.StopConnection();
            }
        }
        GUILayout.EndHorizontal();

        // Week 5 & Week 6 — Start Host and Stop Host buttons
        if (nothingRunning)
        {
            if (GUILayout.Button("Start Host"))
            {
                nm.TransportManager.Transport.SetPort(_port);
                nm.TransportManager.Transport.SetClientAddress(_address);
                nm.ServerManager.StartConnection();
                nm.ClientManager.StartConnection();
            }
        }
        else if (serverStarted && clientStarted)
        {
            if (GUILayout.Button("Stop Host"))
            {
                _relayCode = "";
                _myId = "";
                nm.ClientManager.StopConnection();
                nm.ServerManager.StopConnection(true);
            }
        }

        // Homework 5 Step 4 (Notes 5.2) & Step 6 (Notes 6) — FishyEOS P2P buttons when nothing is running
        if (nothingRunning)
        {
            _forceRelay = GUILayout.Toggle(_forceRelay, "Force relay");

            if (GUILayout.Button("Host P2P"))
            {
                HostP2P();
            }

            GUILayout.BeginHorizontal();
            _hostId = GUILayout.TextField(_hostId, GUILayout.Width(250));
            if (GUILayout.Button("Join P2P"))
            {
                JoinP2P();
            }
            GUILayout.EndHorizontal();
        }

        // Homework 5 Step 4 — Show MY ID and Copy button when server is Started
        if (serverStarted && !string.IsNullOrEmpty(_myId))
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"MY ID: {_myId}");
            if (GUILayout.Button("Copy", GUILayout.Width(60)))
            {
                GUIUtility.systemCopyBuffer = _myId;
            }
            GUILayout.EndHorizontal();
        }

        // Homework 3 Step 6 — Relay buttons when server and client are Stopped and _relayBusy is false
        if (nothingRunning && !_relayBusy)
        {
            if (GUILayout.Button("Host via Relay"))
            {
                HostViaRelay();
            }

            GUILayout.BeginHorizontal();
            _joinCode = GUILayout.TextField(_joinCode, GUILayout.Width(120));
            if (GUILayout.Button("Join via Relay"))
            {
                JoinViaRelay();
            }
            GUILayout.EndHorizontal();
        }
        else if (_relayBusy)
        {
            GUILayout.Label("Connecting to Relay...");
        }

        // Homework 3 Step 6 — When _relayCode is not empty and the server is Started: a big label JOIN CODE: ...
        if (!string.IsNullOrEmpty(_relayCode) && serverStarted)
        {
            GUIStyle codeStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                fontStyle = FontStyle.Bold
            };
            codeStyle.normal.textColor = Color.cyan;
            GUILayout.Label($"JOIN CODE: {_relayCode}", codeStyle);
        }

        long rtt = nm.TimeManager != null ? nm.TimeManager.RoundTripTime : 0;
        uint tick = nm.TimeManager != null ? nm.TimeManager.Tick : 0;
        ushort tickRate = nm.TimeManager != null ? nm.TimeManager.TickRate : (ushort)0;

        GUILayout.Label($"Server: {(serverStarted ? "Started" : "Stopped")} | Client: {(clientStarted ? "Started" : "Stopped")}");
        GUILayout.Label($"RTT: {rtt} ms | Tick: {tick} ({tickRate} Hz)");
        GUILayout.Label("Keys: W/S or Up/Down | Space: Serve | C/X/T/G: Cheats");
        GUILayout.EndVertical();

        for (int i = 0; i < Panels.Count; i++)
        {
            if (Panels[i] == null) continue;
            string content = Panels[i].Invoke();
            if (!string.IsNullOrEmpty(content))
            {
                GUILayout.BeginVertical("box");
                GUILayout.Label(content);
                GUILayout.EndVertical();
            }
        }

        GUILayout.EndArea();

        if (Time.unscaledTime < _flashUntil && !string.IsNullOrEmpty(_flashText))
        {
            GUIStyle flashStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 26,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            flashStyle.normal.textColor = Color.yellow;
            Rect flashRect = new Rect((Screen.width - 420f) * 0.5f, 30f, 420f, 56f);
            GUI.Box(flashRect, _flashText, flashStyle);
        }
    }
}
