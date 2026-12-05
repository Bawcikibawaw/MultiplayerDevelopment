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
