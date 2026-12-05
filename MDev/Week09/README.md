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
