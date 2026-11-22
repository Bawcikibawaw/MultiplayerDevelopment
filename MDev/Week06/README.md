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
