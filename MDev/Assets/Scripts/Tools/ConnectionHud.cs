using System;
using System.Collections.Generic;
using FishNet;
using FishNet.Managing;
using UnityEngine;

public class ConnectionHud : MonoBehaviour
{
    public static readonly List<Func<string>> Panels = new List<Func<string>>();

    private static string _flashText = string.Empty;
    private static float _flashUntil = -1f;

    private string _address = "127.0.0.1";
    private ushort _port = 7770;

    // Homework 3 Step 6 — Three fields for Unity Relay
    private string _joinCode = "";
    private string _relayCode = "";
    private bool _relayBusy;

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
    }

    // Homework 3 Step 6 — Two async void methods for Unity Relay
    private async void HostViaRelay()
    {
        NetworkManager nm = InstanceFinder.NetworkManager;
        if (nm == null || _relayBusy) return;

        _relayBusy = true;
        _relayCode = await RelayLink.StartHostAsync(nm);
        _relayBusy = false;
    }

    private async void JoinViaRelay()
    {
        NetworkManager nm = InstanceFinder.NetworkManager;
        if (nm == null || _relayBusy) return;

        _relayBusy = true;
        await RelayLink.StartClientAsync(nm, _joinCode);
        _relayBusy = false;
    }

    private void OnGUI()
    {
        NetworkManager nm = InstanceFinder.NetworkManager;
        if (nm == null)
        {
            GUI.Box(new Rect(10, 10, 280, 40), "NetworkManager not found in scene.");
            return;
        }

        GUILayout.BeginArea(new Rect(10, 10, 340, Screen.height - 20));
        GUILayout.BeginVertical("box");

        bool serverStarted = nm.ServerManager.Started;
        bool clientStarted = nm.ClientManager.Started;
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
                nm.ClientManager.StopConnection();
            }
        }
        GUILayout.EndHorizontal();

        // Week 5 & Week 6 — Start Host and Stop Host buttons
        if (!serverStarted && !clientStarted)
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
                nm.ClientManager.StopConnection();
                nm.ServerManager.StopConnection(true);
            }
        }

        // Homework 3 Step 6 — Relay buttons when server and client are Stopped and _relayBusy is false
        if (!serverStarted && !clientStarted && !_relayBusy)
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
