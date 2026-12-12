# HALF-SEEN Web multiplayer

The project uses Unity 6000.7.0f1 and FishNet 4.7.5. The Web build connects to a Linux dedicated server over WebSockets. The first connected player leads the room and can start the round, play its replay and return to the lobby. The Windows LAN build still uses Tugboat.

## Build

1. In Unity Hub, install Web Build Support and Linux Dedicated Server Build Support for Unity 6000.7.0f1.
2. Download [Bayou 4.1.5](https://github.com/FirstGearGames/Bayou/releases/tag/4.1.5). Import `Bayou.4.1.5.unitypackage` from **Assets → Import Package → Custom Package**. Keep all components selected. The build copies Bayou into the built Title scene and the checked-in Title scene retains its LAN transport.
3. Activate the **Linux Server** build profile and verify **Title** and **Game** appear in that order in the scene list. Run **Tools → HALF-SEEN → Build Linux Web Server**.
4. Activate the **Web** profile and verify the same scene order. Run **Tools → HALF-SEEN → Build Web Client**. The menu enables decompression fallback for static hosts.

## Launch and publish

- Start the executable in `Builds/HALF-SEEN-Server` on a Linux host with `-batchmode -nographics -logFile -`. It listens on WebSocket port 7770. Run one process per room.
- For a local test, serve `Builds/HALF-SEEN-Web` over HTTP (for example, run `python3 -m http.server 8000` from that directory) and connect the browser client to `ws://localhost:7770`.
- For public play, give the game server a TLS hostname and forward WebSocket traffic on port 443 to the Unity server on port 7770. When the proxy and Unity server run on the same machine, an example Caddy site is:

  ```caddy
  play.example.com {
      reverse_proxy 127.0.0.1:7770
  }
  ```

  Allow public HTTPS traffic to the proxy and restrict direct access to the Unity port. In the browser, enter the endpoint `wss://play.example.com` using your actual game hostname. Bayou expects an endpoint without a URL path.
- Publish the complete contents of `Builds/HALF-SEEN-Web` to your site or GitHub Pages. Keep `index.html` beside the generated build directories. GitHub Pages hosts the client files. Run the Unity server on the Linux host.

## Acceptance checks

- Test the Windows build with two players. Check walking, sprinting, crouching, blocked movement, first-person step audio and the other player's animated suit.
- Connect two browser sessions to the same server. Check that only the room leader starts the round. Play through briefing, heist, voting, results, replay and return to the lobby.
- Disconnect the leader and confirm that the next connected player can control the room. Disconnect all players mid-round and rejoin to check the room resets.
- Check that audio begins after the first interaction and that a click can lock the pointer during gameplay. Repeat over HTTPS with a secure WebSocket before sharing the game.
