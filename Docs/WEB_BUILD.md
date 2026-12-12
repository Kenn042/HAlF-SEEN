# HALF-SEEN Web deployment

The Unity project targets 6000.7.0f1. The current game uses FishNet 4.7.5 with Tugboat, a Windows LAN host and direct IP joins. The Windows build is available from the existing Unity build menu. Browser multiplayer requires the work below before a Web build can be shared as playable.

## Browser multiplayer requirements

1. Add a FishNet WebSocket transport compatible with the pinned FishNet version, such as [Bayou](https://github.com/FirstGearGames/Bayou). Make the Web client connect to a configured `wss://` endpoint. Keep the Windows LAN setup available for the jam build.
2. Run a native Unity game server behind that endpoint. The current `LanLobby` starts a local client on the server and treats the server machine as the only player who can start a round. In the web setup, assign room leadership to a connected player and validate Start and Play Again requests on the server. Keep role, score and outcome decisions on the authoritative server.
3. In Unity Hub, install Web Build Support for the project's Editor version. In the Editor, create a Web build profile with Title followed by Game. Use Build And Run to test. See [Unity Web build deployment](https://docs.unity.com/en-us/engine/6000.7/manual/platform-specific/webgl/building-distribution/deploying) for compression headers and decompression fallback.
4. Serve the complete Web output over HTTPS with `index.html` and its adjacent build files. GitHub Pages can serve these files. The game server requires its own hosting and a reachable WebSocket endpoint.

## Playtest before publishing

- Launch the Windows build with two players. Walk, sprint, crouch and walk into a wall. Confirm first-person steps follow movement and the other player sees the suit animate without obscuring their own camera.
- Open the hosted build in two separate desktop browser sessions and join the same endpoint. Verify that only the room leader can start, then play through briefing, heist, vote, result, replay and return to lobby.
- Check pointer lock and audio after the first mouse click. Check that both clients can reconnect after leaving. Verify that the source of the WebSocket connection is the HTTPS page being published.
