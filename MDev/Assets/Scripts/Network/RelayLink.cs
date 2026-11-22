using System;
using System.Diagnostics;
using System.Threading.Tasks;
using FishNet.Managing;
using FishNet.Transporting.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using Debug = UnityEngine.Debug;

public static class RelayLink
{
    private static async Task SignInAsync()
    {
        if (UnityServices.State == ServicesInitializationState.Uninitialized)
        {
            InitializationOptions options = new InitializationOptions();
            // Give each OS process a distinct profile so Host and Guest on the same PC
            // (Multiplayer Play Mode) do not sign in as the same player ID.
            options.SetProfile($"p_{Process.GetCurrentProcess().Id}");
            await UnityServices.InitializeAsync(options);
        }

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
    }

    public static async Task<string> StartHostAsync(NetworkManager nm, int maxConnections = 3)
    {
        try
        {
            await SignInAsync();

            Allocation alloc = await RelayService.Instance.CreateAllocationAsync(maxConnections);
            string code = await RelayService.Instance.GetJoinCodeAsync(alloc.AllocationId);

            UnityTransport utp = nm.TransportManager.GetTransport<UnityTransport>();
            RelayServerData serverData = AllocationUtils.ToRelayServerData(alloc, "dtls");
            utp.SetRelayServerData(serverData);

            nm.ServerManager.StartConnection();
            nm.ClientManager.StartConnection();

            Debug.Log($"[Relay] Join code: {code}");
            return code;
        }
        catch (Exception e)
        {
            Debug.LogError($"[Relay] Host failed: {e.Message}");
            return "";
        }
    }

    public static Task<string> HostAsync(NetworkManager nm, int maxConnections = 3)
    {
        return StartHostAsync(nm, maxConnections);
    }

    public static async Task<bool> StartClientAsync(NetworkManager nm, string joinCode)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(joinCode))
            {
                Debug.LogError("[Relay] Join failed: Join code is empty.");
                return false;
            }

            await SignInAsync();

            JoinAllocation alloc = await RelayService.Instance.JoinAllocationAsync(joinCode.Trim());

            UnityTransport utp = nm.TransportManager.GetTransport<UnityTransport>();
            RelayServerData serverData = AllocationUtils.ToRelayServerData(alloc, "dtls");
            utp.SetRelayServerData(serverData);

            nm.ClientManager.StartConnection();
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[Relay] Join failed: {e.Message}");
            return false;
        }
    }

    public static Task<bool> JoinAsync(NetworkManager nm, string joinCode)
    {
        return StartClientAsync(nm, joinCode);
    }
}
