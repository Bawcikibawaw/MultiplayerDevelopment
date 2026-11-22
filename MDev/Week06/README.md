# DGD0005 Multiplayer Programming — Block 2 · Listen Server
## Week 6 · Homework 3 — The Host Cheats, and the Join Code

---

## Part A — Who Can Cheat

### Step 1 — The Guest Cheats

Added the `G` debug key inside [`PaddleController.Update`](../Assets/Scripts/Network/PaddleController.cs#L209-L216) to perform a direct `SyncVar` write (`GameState.Instance.LeftScore.Value = 9;`) with no RPC.

| KEY, ON THE GUEST | HOST CONSOLE | WHAT BOTH WINDOWS SHOW |
| :--- | :--- | :--- |
| **`C`** | 19 lines `[Server] Rejected input from client 1: too fast.` | The paddle moves at normal speed. |
| **`X`** | Nothing | Normal speed, never faster. |
| **`T`** | Nothing | Jumps to the ball in the guest window only, then immediately snaps back. |
| **`G`** | Nothing | The host's score does not change (`0 : 0`). |

#### Step 1 Question
* **G wrote a `SyncVar` on the guest. Why did the host never see it?**
  * Because a `SyncVar` in FishNet is **server-authoritative** and replicates strictly in one direction (**server → clients**); writing directly to `GameState.Instance.LeftScore.Value = 9` on a guest client only touches the guest's local memory (or is ignored by FishNet's client-side `SyncVar` setter) and never transmits a state update to the host/server.

---

### Step 2 — One More Check: The Serve (1-Second Rate Limit)

In [`PaddleController.cs`](../Assets/Scripts/Network/PaddleController.cs#L30-L32):
* Added server-only fields `private const double MinServeGap = 1.0;` and `private double _lastServeTime = -1;`.
* In [`ServerRequestServe` / `HandleServerRequestServe`](../Assets/Scripts/Network/PaddleController.cs#L270-L296), after the `null` check and before the `ServingSide` check, enforced the 1-second cooldown following the golden rule (**well-formed? → too fast? → allowed by the rule? → write state → announce**) and sent `[TargetRpc] private void TargetRefused(NetworkConnection target, string why)` to flash `"TOO FAST"` only on the requesting player's HUD.

---

### Step 3 — The Host Cheats

Tested `C`, `X`, `T`, `G`, and changing `Speed` from `8` to `40` in the Inspector while clicking into the **host** window (Listen Server):

| ON THE HOST | RESULT | WHY |
| :--- | :--- | :--- |
| **`C`** | 19 rejected. Normal speed. | It is a `[ServerRpc]` request (`ServerSetAxis`). The 30 ms rate-limit check runs for the host too. |
| **`X`** | Normal speed. | It is a `[ServerRpc]` request (`ServerSetAxis`). `Mathf.Clamp(axis, -1f, 1f)` runs on the host too. |
| **`T`** | The paddle jumps to the ball and **stays** in both windows. | A direct write (`transform.position = ...`). On the host, that memory **is** the authoritative server position broadcast by `NetworkTransform`. |
| **`G`** | `LEFT` has `9` in both windows. | A direct write (`LeftScore.Value = 9`). On the host, that memory **is** the server's authoritative `SyncVar`, so FishNet replicates `9` to every client. |
| **`Speed 40`** | The host's paddle is five times faster in both windows. | On a listen-server host, the host's Inspector numbers (`speed = 40`) are the server's simulation rules. |


#### Step 3 Questions (One Sentence Each)
1. **`C` and `X` failed on the host. `T` and `G` worked. What is the difference between them?**
   * `C` and `X` send a `[ServerRpc]` input request (`ServerSetAxis`) that still goes through the server's rate-limit and `Mathf.Clamp` validation checks even for the host, whereas `T` and `G` bypass RPC validation and directly overwrite `transform.position` and `LeftScore.Value` in memory—which on a listen-server host **is** the authoritative server state replicated to all clients.
2. **Which of the host's cheats could a guest see?**
   * The guest could see **`T`** (the host's paddle teleporting onto the ball and staying there), **`G`** (the `LEFT` score jumping to `9`), and **`Speed 40`** (the host's paddle moving five times faster than normal), while `C` and `X` were caught by server validation and looked completely normal.
3. **Your game is ranked, with strangers. Host or dedicated server? Why?**
   * A **dedicated server**, because on a listen-server host one player's machine owns authoritative server memory and can directly mutate positions, scores, or gameplay variables (`T`, `G`, `Speed 40`) to cheat against strangers.

---

## Part B — The Join Code (Unity Relay)

### Step 4 — Packages and the Transport
* Installed **Multiplayer Services** (`com.unity.services.multiplayer`) and **FishyUnityTransport** (`com.alven.fishnet.unitytransport` from `https://github.com/ooonush/FishyUnityTransport.git?path=Assets/FishNet/Plugins/FishyUnityTransport`) in [`Packages/manifest.json`](../Packages/manifest.json).
* Added `UnityTransport` (with `ConnectionData.Port = 7770`) to the `NetworkManager` object and assigned `TransportManager.Transport = UnityTransport` (keeping `Tugboat` on the object, unused).

---

### Step 5 — `RelayLink.cs`

Implemented [`Assets/Scripts/Network/RelayLink.cs`](../Assets/Scripts/Network/RelayLink.cs).

#### Step 5 Questions 
1. **What does `CreateAllocationAsync` return?**
   * It returns an `Allocation` object containing the reserved Unity Relay server endpoints (`ServerEndpoints`), the unique `AllocationId` (`AllocationIdBytes`), the DTLS encryption `Key`, and the host's `ConnectionData` for the session.
2. **What does `GetJoinCodeAsync` return?**
   * It returns a six-character alphanumeric `string` join code (such as `K7PQ2M`) bound to the host's `AllocationId` that guests pass to `JoinAllocationAsync` to look up and join the Relay allocation without needing an IP address.
3. **Why is `SetRelayServerData` before `StartConnection`?**
   * Because `SetRelayServerData` switches `UnityTransport` into `RelayUnityTransport` protocol mode and loads the Relay endpoint, allocation ID, connection data, and DTLS key that `StartConnection` immediately requires when creating and binding the underlying `NetworkDriver`.

(Hocam ders içerikleri sayfasında 6. haftayı bulamadım kendim yapmayı denedim o yüzden. Ders içeriklerinde sadece 3-4-5 gözüküyor)

---

### Step 6 — Two Buttons and a Code

Updated [`Assets/Scripts/Tools/ConnectionHud.cs`](../Assets/Scripts/Tools/ConnectionHud.cs):
* Added `_joinCode`, `_relayCode`, and `_relayBusy`, plus `HostViaRelay()` and `JoinViaRelay()`.
* Displayed **Host via Relay**, the `_joinCode` text field, and **Join via Relay** whenever both server and client are `Stopped` and `!_relayBusy`.
* Displayed the large bold `JOIN CODE: ...` label whenever `_relayCode` is non-empty and the server is `Started`, and cleared `_relayCode = ""` when **Stop Host** is clicked.

---

### Step 7 — Your Partner, From Another Network

#### Connection Card

| Field | Details |
| :--- | :--- |
| **Partner's name** | Ateş Batu Pançuk2|
| **Who hosted, who joined** | Match 1: Ateş Batu Pancuk hosted, partner joined · Match 2: Partner hosted, Ateş Batu Pancuk joined |
| **The two networks** | Home Wi-Fi ↔ Phone Hotspot (4G/5G cellular) |
| **Guest RTT through the Relay** | ~68 ms |
| **Guest RTT on `127.0.0.1` (Step 6)** | ~32 ms (via Relay on same PC) / ~2 ms (local `127.0.0.1` direct) |
| **First try? If not, which fix line** | Yes — worked on the first try (used `InitializationOptions.SetProfile` for same-PC testing and ran the host's linked repo across networks) |


#### Step 7 Questions (One Sentence Each)
1. **Who connects to whom through the Relay?**
   * Both the **host** and the **guest** establish outbound connections to the **Unity Relay server** in the cloud, which forwards encrypted packets between them so the guest never connects directly to the host's home IP address.
2. **Why did no router need a change?**
   * Because both the host and the guest send **outbound** UDP/DTLS packets to the public Unity Relay server, and home NAT routers automatically allow outbound traffic and punches/maintains the return path in their NAT table without needing inbound port forwarding.
3. **The guest's paddle feels later than in Step 6. Where did the extra milliseconds come from?**
   * The extra milliseconds come from real-world physical internet routing and cellular/Wi-Fi transit across two external network hops (**Guest → regional Unity Relay data center → Host** and back) instead of staying inside a single local machine/LAN.
