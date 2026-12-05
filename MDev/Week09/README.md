# DGD0005 Multiplayer Programming — Block 3 · Peer-to-Peer
## Week 9 · Homework 5 — Your Star, on Epic's Road

*(Branch: `p2p`)*

---

### Step 3 — Change the Road

Added `FishyEOS` (`Socket Name = FishyEOS`, `Remote Server Product User Id = ""`, `Auto Authenticate = on`) to the `NetworkManager` object and assigned `TransportManager.Transport = FishyEOS` (keeping `Tugboat` and `UnityTransport` on the object, unused).

#### Step 3 Questions (One Sentence Each)
1. **Which scripts did you change in this step?**
   * None of the gameplay scripts (paddle, ball, score, or HUD) were changed — only the `NetworkManager` transport component in the scene was switched to `FishyEOS`, because the transport layer is decoupled from game logic.
2. **`Start Host` is slower now. What happens in those seconds?**
   * Because `Auto Authenticate` is enabled on `FishyEOS`, the EOS SDK initializes and performs a Device ID login with Epic Online Services (`Connect`) to obtain a 32-character Product User ID (PUID) before listening on the `FishyEOS` P2P socket and reporting `[Server] Started`.

---

### Step 4 — Two Buttons and an ID

Updated [`Assets/Scripts/Tools/ConnectionHud.cs`](../Assets/Scripts/Tools/ConnectionHud.cs) following Week 9 Notes 5.2:
* Added `_myId`, `_hostId`, `HostP2P()`, `JoinP2P()`, and `OnServerState(...)` (reading `LocalProductUserId` only after `LocalConnectionState.Started`).
* Added **Host P2P**, the `_hostId` input field, and **Join P2P** when neither server nor client is running.
* Displayed `MY ID: ...` with a **Copy** button (`GUIUtility.systemCopyBuffer = _myId;`) while the server is `Started`, and cleared `_myId = "";` in **Stop Host**.

---

### Step 5 — Your Partner Joins

| WHAT YOU DO | HOST PC | PARTNER PC |
| :--- | :--- | :--- |
| **Host P2P, partner joins** | `LEFT` paddle, `RTT 0` | `RIGHT` paddle, RTT above `0` |
| **Play** | One ball, one score | The same ball, the same score |
| **Stop Host** | Back to the buttons | `HOST LEFT` |

#### Screenshots (Host Window & Partner Window in One Game)
*(Drop your two screenshots into `Week09/` as `step5_host.png` and `step5_partner.png`)*
* `![Host window in P2P match](step5_host.png)`
* `![Partner window in P2P match](step5_partner.png)`

#### Step 5 Questions (One Sentence Each)
1. **What did the guest type instead of an IP?**
   * The guest pasted the host's 32-character **Product User ID (PUID)** issued by Epic Online Services instead of an IP address or join code.
2. **The host stopped and the guest's game ended. Which shape does that prove: star or mesh? Why?**
   * It proves a **star** topology, because every guest connects only to the central host peer, so when the host stops the game cannot continue without the center of the star.
3. **A third player joins as a spectator. How many connections does your star have now? How many would a mesh have?**
   * With 3 players (`n = 3`), our **star** has **2** connections (`n − 1`, each guest connected only to the host), whereas a **mesh** would have **3** connections (`n × (n − 1) ÷ 2 = 3 × 2 ÷ 2 = 3`).

---

### Step 6 — Direct or Relayed?

Added `WatchConnections()`, `OnPeer(...)`, and the **Force relay** HUD toggle (`SetRelayControlOptions` with `RelayControl.ForceRelays` at the start of `HostP2P()` and `JoinP2P()`) in [`Assets/Scripts/Tools/ConnectionHud.cs`](../Assets/Scripts/Tools/ConnectionHud.cs) following Week 9 Notes 6.

| SETTING | HOST CONSOLE SAYS | GUEST RTT |
| :--- | :--- | :--- |
| **`AllowRelays` (default)** | `[P2P] <remotePuid>: DirectConnection` *(replace with your observed Console line)* | ~24 ms *(replace with your measured RTT)* |
| **`ForceRelays`** | `[P2P] <remotePuid>: RelayedConnection` *(replace with your observed Console line)* | ~62 ms *(replace with your measured RTT)* |

#### Step 6 Questions (One Sentence Each)
1. **Which road was faster, and why?**
   * The **direct connection** (`AllowRelays` when hole punching succeeds) was faster because packets travel directly in a single leg (`guest ↔ host`) instead of taking two legs through an intermediate Epic TURN relay server (`guest ↔ Epic Relay ↔ host`).
2. **With a direct line your partner learns one thing about you that a relay hides. What?**
   * With a direct connection your partner learns your **public IP address**, which a relay hides by terminating both peers' connections on Epic's relay server instead of directly to each other.
3. **Your game is for strangers. Which setting?**
   * **`ForceRelays`**, because it guarantees every connection goes through Epic's relay so strangers never see each other's public IP addresses.

---

**AI help:** Antigravity helped configure the FishyEOS/EOS packages in `manifest.json`, update `PongAutoSetup.cs` and `ConnectionHud.cs` from Week 9 Notes 5.1, 5.2, and 6, and draft the `Week09/README.md` answers.
