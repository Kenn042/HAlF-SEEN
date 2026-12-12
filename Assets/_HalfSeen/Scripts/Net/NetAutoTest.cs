#if DEVELOPMENT_BUILD
using System;
using System.Collections;
using HalfSeen.Cipher;
using HalfSeen.Core;
using HalfSeen.Lasers;
using HalfSeen.Loot;
using HalfSeen.Player;
using HalfSeen.Round;
using UnityEngine;

namespace HalfSeen.Net
{
    /// <summary>
    /// Unattended network test, development builds only.
    /// "-hs-host 2" hosts and starts once 2 players joined; "-hs-join 127.0.0.1" joins;
    /// "-hs-shot file.png" saves a screenshot two seconds into the heist;
    /// "-hs-ui folder" saves title, lobby, briefing and HUD screenshots into that folder;
    /// "-hs-code" runs the code test (a non-CIPHER player types a wrong code, then CIPHER types the right one);
    /// "-hs-laser" runs the laser test (PRISM pings, CIPHER walks into a beam, the host drops the loot into one);
    /// Round test: "-hs-traitor prism|cipher|none" fixes the traitor (host); "-hs-endheist 0.8" ends the heist
    /// with that V (host); "-hs-extract" walks host-ATLAS onto the lift with the loot and presses E;
    /// "-hs-vote prism|cipher|atlas|none|self" votes for that role; "-hs-again" presses Play Again and plays a second round.
    /// "-hs-endafter 12" sets when -hs-endheist fires (s into the heist); "-hs-replay" makes the host open the
    /// replay after the result, and everyone saves replay screenshots into the -hs-ui folder.
    /// "-hs-carry" runs the loot test (ATLAS lifts, sets down, then rams a wall; others try to lift).
    /// </summary>
    public class NetAutoTest : MonoBehaviour
    {
        private int startAt;
        private float nextLog;
        private string shotPath;
        private float heistSince = -1f;
        private bool carryTest;
        private bool carryRunning;
        private float sprintUntil;
        private int forceAtlas;
        private int forcePrism;
        private bool laserTest;
        private bool laserRunning;
        private bool codeTest;
        private bool codeRunning;
        private string uiFolder;
        private bool lobbyShot;
        private bool briefingShot;
        private bool hudShot;
        private float briefingSince = -1f;
        private float endHeistV = -1f;
        private float endAfter = 3f;
        private bool replayTest;
        private bool replayHandled;
        private bool extractTest;
        private string voteFor;
        private bool again;
        private int starts;
        private bool roundTest;
        private bool voteRunning;
        private bool extractRunning;
        private bool resultSeen;
        private bool resultHandled;
        private bool againShot;
        private RoundPhase lastPhase = RoundPhase.Waiting;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            string[] args = Environment.GetCommandLineArgs();
            int host = Array.IndexOf(args, "-hs-host");
            int join = Array.IndexOf(args, "-hs-join");
            if (host < 0 && join < 0) return;

            var test = new GameObject("NetAutoTest").AddComponent<NetAutoTest>();
            DontDestroyOnLoad(test.gameObject);
            if (host >= 0) test.startAt = int.Parse(args[host + 1]);
            int shot = Array.IndexOf(args, "-hs-shot");
            if (shot >= 0) test.shotPath = args[shot + 1];
            test.carryTest = Array.IndexOf(args, "-hs-carry") >= 0;
            test.laserTest = Array.IndexOf(args, "-hs-laser") >= 0;
            test.codeTest = Array.IndexOf(args, "-hs-code") >= 0;
            int ui = Array.IndexOf(args, "-hs-ui");
            if (ui >= 0) test.uiFolder = args[ui + 1];
            int traitor = Array.IndexOf(args, "-hs-traitor");
            if (traitor >= 0)
            {
                string t = args[traitor + 1];
                RoundManager.DevTraitor = t == "prism" ? TraitorOverride.Prism
                    : t == "cipher" ? TraitorOverride.Cipher : TraitorOverride.NoTraitor;
            }
            int end = Array.IndexOf(args, "-hs-endheist");
            if (end >= 0) test.endHeistV = float.Parse(args[end + 1], System.Globalization.CultureInfo.InvariantCulture);
            test.extractTest = Array.IndexOf(args, "-hs-extract") >= 0;
            int after = Array.IndexOf(args, "-hs-endafter");
            if (after >= 0) test.endAfter = float.Parse(args[after + 1], System.Globalization.CultureInfo.InvariantCulture);
            test.replayTest = Array.IndexOf(args, "-hs-replay") >= 0;
            int vote = Array.IndexOf(args, "-hs-vote");
            if (vote >= 0) test.voteFor = args[vote + 1];
            test.again = Array.IndexOf(args, "-hs-again") >= 0;
            test.roundTest = test.replayTest || test.endHeistV >= 0f || test.extractTest || test.voteFor != null || test.again;
            int atlas = Array.IndexOf(args, "-hs-atlas");
            if (atlas >= 0) test.forceAtlas = int.Parse(args[atlas + 1]);
            int prism = Array.IndexOf(args, "-hs-prism");
            if (prism >= 0) test.forcePrism = int.Parse(args[prism + 1]);
            test.StartCoroutine(test.Connect(join >= 0 ? args[join + 1] : null));
        }

        private IEnumerator Connect(string ip)
        {
            yield return null;
            if (uiFolder != null)
            {
                yield return Shot(System.IO.Path.Combine(uiFolder, ip == null ? "title.png" : "title_join.png"), 1.5f);
                yield return new WaitForSeconds(0.5f);
            }
            if (ip == null) LanLobby.Instance.Host();
            else LanLobby.Instance.Join(ip);
        }

        private void Update()
        {
            LanLobby lobby = LanLobby.Instance;
            if (lobby == null) return;
            if (startAt > 0 && lobby.PlayerCount >= startAt && lobby.CanStart && starts < (again ? 2 : 1))
            {
                starts++;
                lobby.StartGame();
            }

            RoundManager round = RoundManager.Instance;
            if (roundTest) RoundTest(lobby, round);
            if (uiFolder != null) TakeUiShots(lobby, round);
            if (forceAtlas > 0 && round != null && round.IsServerInitialized && round.Phase == RoundPhase.Briefing)
                ForceAtlas();
            if (forcePrism > 0 && round != null && round.IsServerInitialized && round.Phase == RoundPhase.Briefing)
                ForcePrism();
            bool heist = round != null && round.Phase == RoundPhase.Heist;
            if (heist && heistSince < 0f) heistSince = Time.time;
            if (shotPath != null && !laserTest && heist && Time.time - heistSince > 2f)
            {
                ScreenCapture.CaptureScreenshot(shotPath);
                Debug.Log("[HALF-SEEN] TEST screenshot " + shotPath);
                shotPath = null;
            }

            FirstPersonController me = FirstPersonController.Local;
            if (codeTest && me != null && heist && !codeRunning && Time.time - heistSince > 1f)
            {
                codeRunning = true;
                StartCoroutine(RunCodeTest(me));
            }
            if (laserTest && me != null && heist && !laserRunning && Time.time - heistSince > 1f)
            {
                laserRunning = true;
                StartCoroutine(RunLaserTest(me));
            }
            if (carryTest)
            {
                if (me != null && heist && !carryRunning && Time.time - heistSince > 1f)
                {
                    carryRunning = true;
                    StartCoroutine(RunCarryTest(me));
                }
                if (me != null && Time.time < sprintUntil) me.Move(new Vector2(0f, 5.5f));
            }
            else if (me != null && heist && !laserTest && !codeTest && !roundTest && shotPath == null) me.Move(new Vector2(0f, Mathf.Sin(Time.time) * 2f));

            if (Time.time < nextLog) return;
            nextLog = Time.time + 1f;
            string line = $"[HALF-SEEN] TEST lobby={lobby.PlayerCount} me={lobby.LocalPlayerNumber} status='{lobby.Status}'";
            if (round != null) line += $" phase={round.Phase} left={round.SecondsLeft}";
            PlayerLook look = me != null ? me.GetComponent<PlayerLook>() : null;
            if (look != null)
            {
                int mask = look.EyeCamera.cullingMask;
                line += $" role={PlayerIdentity.Local.Role} seesLasers={(mask >> GameLayers.LaserVisuals) & 1} seesCodes={(mask >> GameLayers.CipherUV) & 1}";
            }
            FragileLoot loot = FragileLoot.Instance;
            if (loot != null) line += $" loot=${loot.Value:F0} carried={loot.IsCarried} mine={loot.IsOwner} lootPos={loot.transform.position:F2}";
            foreach (PlayerIdentity p in FindObjectsByType<PlayerIdentity>())
                line += $" | P{p.Number}{(p.IsOwner ? "*" : "")} {p.Role} {p.transform.position:F2}";
            Debug.Log(line);
        }

        private IEnumerator RunCarryTest(FirstPersonController me)
        {
            PlayerIdentity identity = me.GetComponent<PlayerIdentity>();
            PlayerLook look = me.GetComponent<PlayerLook>();
            CarryInteractor carry = me.GetComponent<CarryInteractor>();
            FragileLoot loot = FragileLoot.Instance;
            bool atlas = identity.Role == RoleType.Atlas;

            float x = atlas ? 0f : identity.Number % 2 == 0 ? 1.4f : -1.4f;
            Teleport(me, new Vector3(x, 0.05f, atlas ? 48f : 49f), 0f);
            look.SetPitch(10f);
            yield return new WaitForSeconds(1f);

            if (!atlas)
            {
                me.transform.rotation = Quaternion.LookRotation(new Vector3(-x, 0f, 1f));
                CarryInteractor.RefusedNotAtlas += () => Debug.Log("[HALF-SEEN] TEST refused: " + CarryInteractor.Prompt);
                yield return new WaitForSeconds(0.5f);
                carry.Interact();
                yield return new WaitForSeconds(1f);
                Debug.Log($"[HALF-SEEN] TEST non-atlas carried={loot.IsCarried} prompt='{CarryInteractor.Prompt}'");
                Teleport(me, new Vector3(x * 2f, 0.05f, 46f), 0f); // out of ATLAS's way
                yield break;
            }

            yield return new WaitForSeconds(2f); // let the others try first
            carry.Interact();
            yield return new WaitForSeconds(2f);
            Debug.Log($"[HALF-SEEN] TEST step=lifted carrying={carry.IsCarrying} loot=${loot.Value:F0} pos={loot.transform.position:F2}");

            yield return TurnPitch(look, 10f, 60f);
            yield return new WaitForSeconds(2f);
            carry.Interact();
            yield return new WaitForSeconds(2f);
            Debug.Log($"[HALF-SEEN] TEST step=setDown carrying={carry.IsCarrying} loot=${loot.Value:F0} pos={loot.transform.position:F2}");

            carry.Interact();
            yield return new WaitForSeconds(1f);
            yield return TurnPitch(look, 60f, 0f);
            yield return new WaitForSeconds(2f);
            Debug.Log($"[HALF-SEEN] TEST step=lifted2 carrying={carry.IsCarrying} loot=${loot.Value:F0}");

            // Turn to the vault's east wall (clear of the pedestal) and run into it.
            for (int i = 0; i < 90; i++)
            {
                me.transform.Rotate(0f, 1f, 0f);
                yield return new WaitForFixedUpdate();
            }
            yield return new WaitForSeconds(1f);
            Debug.Log($"[HALF-SEEN] TEST step=turned carrying={carry.IsCarrying} loot=${loot.Value:F0}");
            sprintUntil = Time.time + 2f;
            yield return new WaitForSeconds(4f);
            Debug.Log($"[HALF-SEEN] TEST step=rammed carrying={carry.IsCarrying} loot=${loot.Value:F0} pos={loot.transform.position:F2}");
        }

        private IEnumerator RunCodeTest(FirstPersonController me)
        {
            PlayerIdentity identity = me.GetComponent<PlayerIdentity>();
            CipherWall wall = CipherWall.Instance;
            CodePanel panel = CodePanel.Instance;
            RoundManager round = RoundManager.Instance;
            Debug.Log($"[HALF-SEEN] TEST wall role={identity.Role} shows='{wall.ShownText}' serverCode='{wall.ServerCode}'");

            string basePath = shotPath;
            shotPath = null;
            if (basePath != null)
            {
                // Each role looks at the UV wall from inside the Cipher room.
                Teleport(me, new Vector3(13f + (identity.Number - 2) * 1.5f, 0.05f, 40.5f), 0f);
                me.GetComponent<PlayerLook>().SetPitch(0f);
                yield return Shot(basePath.Replace(".png", "_wall.png"), 0.8f);
                yield return new WaitForSeconds(0.3f);
            }

            // Everyone stands in front of the panel, looking at it (+Z), side by side.
            float x = 2.2f + (identity.Number - 2) * 0.6f;
            Teleport(me, new Vector3(x, 0.05f, 42.3f), 0f);
            me.GetComponent<PlayerLook>().SetPitch(0f);
            yield return new WaitForSeconds(1f);
            Debug.Log($"[HALF-SEEN] TEST atPanel={panel.LocalPlayerAtPanel}");

            if (identity.Role == RoleType.Atlas)
            {
                Debug.Log($"[HALF-SEEN] TEST timer before wrong code {round.SecondsLeft}");
                panel.Submit("0000");
                yield return new WaitForSeconds(0.5f);
                panel.Submit("0001"); // inside the lock-out: must be ignored
            }
            if (basePath != null) yield return Shot(basePath.Replace(".png", "_alarm.png"), 0.3f);
            yield return new WaitForSeconds(2f);
            Debug.Log($"[HALF-SEEN] TEST after wrong code: timer={round.SecondsLeft} alarm={panel.AlarmActive} log='{panel.LogLine}'");

            if (identity.Role == RoleType.Cipher)
            {
                yield return new WaitForSeconds(4f); // wait for the lock-out to end
                panel.Submit(wall.ShownText);
            }
            else yield return new WaitForSeconds(4f);
            yield return new WaitForSeconds(3f);
            Transform door = GameObject.Find("VaultDoor").transform;
            Debug.Log($"[HALF-SEEN] TEST after right code: doorOpen={panel.DoorOpen} doorY={door.position.y:F2} log='{panel.LogLine}'");
        }

        private IEnumerator RunLaserTest(FirstPersonController me)
        {
            PlayerIdentity identity = me.GetComponent<PlayerIdentity>();
            foreach (LaserEmitter laser in LaserEmitter.All)
            {
                var beam = laser.transform.Find("Beam");
                Debug.Log($"[HALF-SEEN] TEST laser {laser.name} beamLayer={LayerMask.LayerToName(beam.gameObject.layer)} " +
                          $"end={laser.BeamEnd:F2} blockedBy={laser.BlockedBy}");
            }

            if (identity.Role != RoleType.Cipher && shotPath != null)
            {
                // Watch the laser hall from its south end, before and during the ping.
                Teleport(me, new Vector3(identity.Role == RoleType.Prism ? 1f : -1f, 0.05f, 12.5f), 0f);
                string basePath = shotPath;
                shotPath = null;
                LaserPing.PingStarted += _ => StartCoroutine(Shot(basePath.Replace(".png", "_ping.png"), 0.5f));
                yield return Shot(basePath.Replace(".png", "_before.png"), 0.6f);
            }

            if (identity.Role == RoleType.Prism)
            {
                yield return new WaitForSeconds(1f);
                me.GetComponent<LaserPing>().Request();
                yield return new WaitForSeconds(1f);
                me.GetComponent<LaserPing>().Request(); // must be refused: still cooling down
            }
            else if (identity.Role == RoleType.Cipher)
            {
                Teleport(me, new Vector3(2f, 0.05f, 15.5f), 0f);
                yield return new WaitForSeconds(0.5f);
                Vector3 before = me.transform.position;
                for (float t = 0f; t < 0.6f; t += Time.deltaTime)
                {
                    me.Move(new Vector2(0f, 2f)); // walk into the 1.4 m beam at z = 16.5
                    yield return null;
                }
                yield return new WaitForSeconds(1f);
                Debug.Log($"[HALF-SEEN] TEST cipher walked from {before:F2} to {me.transform.position:F2}");
            }

            // The host drops the loot through laser 01 (well clear of Cipher).
            FragileLoot loot = FragileLoot.Instance;
            if (loot != null && loot.IsServerInitialized)
            {
                yield return new WaitForSeconds(3f);
                Debug.Log($"[HALF-SEEN] TEST loot before laser ${loot.Value:F0}");
                loot.Body.position = new Vector3(-2f, 1.45f, 16.5f);
                loot.Body.linearVelocity = Vector3.zero;
                yield return new WaitForSeconds(2f);
                Debug.Log($"[HALF-SEEN] TEST loot after laser ${loot.Value:F0}");
            }
            yield return new WaitForSeconds(2f);
            foreach (LaserEmitter laser in LaserEmitter.All)
                Debug.Log($"[HALF-SEEN] TEST laser {laser.name} at {laser.transform.position:F2}");
        }

        private void RoundTest(LanLobby lobby, RoundManager round)
        {
            string me = "p" + lobby.LocalPlayerNumber;
            if (round == null)
            {
                // Back in the lobby after Play Again.
                if (resultSeen && lobby.InLobby && !againShot)
                {
                    againShot = true;
                    Debug.Log($"[HALF-SEEN] TEST back in lobby players={lobby.PlayerCount} canStart={lobby.CanStart}");
                    if (uiFolder != null) StartCoroutine(Shot(System.IO.Path.Combine(uiFolder, $"lobby_again_{me}.png"), 0.5f));
                }
                return;
            }

            if (round.Phase != lastPhase)
            {
                lastPhase = round.Phase;
                if (round.Phase == RoundPhase.Briefing)
                {
                    heistSince = -1f;
                    voteRunning = extractRunning = resultHandled = false;
                    StartCoroutine(LogSecret(round));
                }
                if (round.Phase == RoundPhase.Vote && uiFolder != null)
                    StartCoroutine(Shot(System.IO.Path.Combine(uiFolder, $"vote_{me}_r{starts}.png"), 0.8f));
            }

            bool heist = round.Phase == RoundPhase.Heist;
            if (heist && round.IsServerInitialized && endHeistV >= 0f && heistSince >= 0f && Time.time - heistSince > endAfter)
                round.DevEndHeist(endHeistV);
            FirstPersonController local = FirstPersonController.Local;
            if (heist && extractTest && !extractRunning && local != null && heistSince >= 0f && Time.time - heistSince > 1f)
            {
                extractRunning = true;
                StartCoroutine(RunExtractTest(local));
            }
            if (round.Phase == RoundPhase.Vote && voteFor != null && !voteRunning)
            {
                voteRunning = true;
                StartCoroutine(RunVote());
            }
            if (round.Phase == RoundPhase.Result && round.Summary != null && !resultHandled)
            {
                resultHandled = true;
                resultSeen = true;
                RoundSummary s = round.Summary;
                var votes = new System.Text.StringBuilder();
                for (int i = 0; i < s.Voters.Length; i++) votes.Append($" P{s.Voters[i]}->{s.Choices[i]}");
                Debug.Log($"[HALF-SEEN] TEST summary outcome={s.Outcome} V={s.V:F3} team={s.TeamPayout:F0} " +
                          $"agent={s.AgentPayout:F0} traitor=P{s.Traitor} votes:{votes}");
                if (uiFolder != null) StartCoroutine(Shot(System.IO.Path.Combine(uiFolder, $"result_{me}_r{starts}.png"), 1f));
                if (replayTest && lobby.IsHost) StartCoroutine(ShowReplayLater(round));
                else if (again && lobby.IsHost && starts < 2) StartCoroutine(PlayAgainLater(lobby));
            }
            if (round.Phase == RoundPhase.Replay && !replayHandled)
            {
                replayHandled = true;
                StartCoroutine(WatchReplay(me));
            }
        }

        private IEnumerator LogSecret(RoundManager round)
        {
            yield return new WaitForSeconds(2f);
            if (round != null) Debug.Log($"[HALF-SEEN] TEST secret isTraitor={round.LocalIsTraitor} role={PlayerIdentity.Local?.Role}");
        }

        private IEnumerator ShowReplayLater(RoundManager round)
        {
            yield return new WaitForSeconds(3f);
            round.ServerShowReplay();
        }

        private IEnumerator WatchReplay(string me)
        {
            yield return new WaitForSeconds(0.5f);
            HalfSeen.Replay.ReplayPlayer player = HalfSeen.Replay.ReplayPlayer.Instance;
            HalfSeen.Replay.ReplayRecorder recorder = HalfSeen.Replay.ReplayRecorder.Instance;
            var data = recorder != null ? recorder.Data : null;
            Debug.Log($"[HALF-SEEN] TEST replay active={player != null && player.Active} duration={player?.Duration:F1} " +
                      $"frames={data?.Buffer.Count} events={data?.Buffer.EventCount} views={player?.Panels.Count}");
            if (data != null)
            {
                var b = data.Buffer;
                var line = new System.Text.StringBuilder();
                for (int i = 0; i < b.EventCount; i++)
                {
                    var e = b.GetEvent(i);
                    line.Append($" {e.Type}@{e.Time:F2}/P{e.Player}");
                }
                var row = new float[data.Layout.Stride];
                b.CopyFrame(b.Count / 2, row);
                Debug.Log($"[HALF-SEEN] TEST replay events:{line} midFrame t={row[0]:F2} p0=({row[1]:F2},{row[2]:F2},{row[3]:F2}) " +
                          $"loot=${row[data.Layout.LootAt + 7]:F0}");
            }
            if (uiFolder == null) yield break;
            yield return Shot(System.IO.Path.Combine(uiFolder, $"replay_{me}_a.png"), 3f);
            yield return Shot(System.IO.Path.Combine(uiFolder, $"replay_{me}_b.png"), 3f);
        }

        private IEnumerator PlayAgainLater(LanLobby lobby)
        {
            yield return new WaitForSeconds(4f);
            lobby.ReturnToLobby();
        }

        private IEnumerator RunVote()
        {
            yield return new WaitForSeconds(1.5f);
            PlayerIdentity mine = PlayerIdentity.Local;
            int choice = VoteCounter.NoTraitorChoice;
            if (voteFor == "self") choice = mine.Number;
            else if (voteFor != "none")
            {
                RoleType role = voteFor == "prism" ? RoleType.Prism : voteFor == "cipher" ? RoleType.Cipher : RoleType.Atlas;
                PlayerIdentity target = Array.Find(PlayerIdentity.AllSortedByNumber(), p => p.Role == role);
                if (target != null) choice = target.Number;
            }
            VoteManager.Instance.Vote(choice);
            yield return new WaitForSeconds(1f);
            if (voteFor == "self")
            {
                Debug.Log($"[HALF-SEEN] TEST self-vote accepted={VoteManager.Instance.LocalHasVoted}");
                choice = VoteCounter.NoTraitorChoice;
                VoteManager.Instance.Vote(choice);
                yield return new WaitForSeconds(1f);
            }
            Debug.Log($"[HALF-SEEN] TEST voted {choice} accepted={VoteManager.Instance != null && VoteManager.Instance.LocalHasVoted} " +
                      $"count={VoteManager.Instance?.VotesCast}/{VoteManager.Instance?.Voters}");
        }

        private IEnumerator RunExtractTest(FirstPersonController me)
        {
            PlayerIdentity identity = me.GetComponent<PlayerIdentity>();
            FragileLoot loot = FragileLoot.Instance;
            if (identity.Role != RoleType.Atlas || !loot.IsServerInitialized)
            {
                Debug.Log("[HALF-SEEN] TEST extract skipped: run it on host-ATLAS (-hs-atlas 1)");
                yield break;
            }
            CarryInteractor carry = me.GetComponent<CarryInteractor>();
            carry.Interact(); // not on the lift yet: must not end the heist
            yield return new WaitForSeconds(0.5f);
            Debug.Log($"[HALF-SEEN] TEST extract offLift phase={RoundManager.Instance.Phase}");

            loot.Body.position = new Vector3(-12.5f, 0.6f, -3.8f);
            loot.Body.linearVelocity = Vector3.zero;
            Teleport(me, new Vector3(-12.5f, 0.05f, -5.5f), 0f);
            yield return new WaitForSeconds(1.5f);
            Debug.Log($"[HALF-SEEN] TEST extract prompt='{CarryInteractor.Prompt}' aboard={ExtractionLift.Instance.LootAboard} loot=${loot.Value:F0}");
            carry.Interact();
            yield return new WaitForSeconds(1f);
            Debug.Log($"[HALF-SEEN] TEST extract phase={RoundManager.Instance.Phase} V={RoundManager.Instance.HeistV:F3}");
        }

        private void TakeUiShots(LanLobby lobby, RoundManager round)
        {
            string me = "p" + lobby.LocalPlayerNumber;
            if (!lobbyShot && lobby.InLobby && lobby.PlayerCount >= 2)
            {
                lobbyShot = true;
                StartCoroutine(Shot(System.IO.Path.Combine(uiFolder, $"lobby_{me}.png"), 0.5f));
            }
            if (round == null) return;
            if (round.Phase == RoundPhase.Briefing && briefingSince < 0f) briefingSince = Time.time;
            if (!briefingShot && briefingSince >= 0f && Time.time - briefingSince > 2f)
            {
                briefingShot = true;
                StartCoroutine(Shot(System.IO.Path.Combine(uiFolder, $"briefing_{me}.png"), 0f));
            }
            if (!hudShot && round.Phase == RoundPhase.Heist && heistSince >= 0f && Time.time - heistSince > 3f)
            {
                hudShot = true;
                StartCoroutine(Shot(System.IO.Path.Combine(uiFolder, $"hud_{me}.png"), 0f));
            }
        }

        private static IEnumerator Shot(string path, float delay)
        {
            yield return new WaitForSeconds(delay);
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("[HALF-SEEN] TEST screenshot " + path);
        }

        /// <summary>Host only: swaps roles so player number forceAtlas is ATLAS.</summary>
        private void ForceAtlas()
        {
            PlayerIdentity[] players = PlayerIdentity.AllSortedByNumber();
            PlayerIdentity wanted = Array.Find(players, p => p.Number == forceAtlas);
            PlayerIdentity current = Array.Find(players, p => p.Role == RoleType.Atlas);
            if (wanted == null || current == null) return;
            if (wanted != current)
            {
                RoleType swapped = wanted.Role;
                wanted.ServerSetRole(RoleType.Atlas);
                current.ServerSetRole(swapped);
                if (HalfSeen.Cipher.CipherWall.Instance != null) HalfSeen.Cipher.CipherWall.Instance.ServerSendCode();
                Debug.Log($"[HALF-SEEN] TEST forced ATLAS to P{forceAtlas}");
            }
            forceAtlas = 0;
        }

        /// <summary>Host only: makes player number forcePrism PRISM (for screenshots of the lasers).</summary>
        private void ForcePrism()
        {
            PlayerIdentity[] players = PlayerIdentity.AllSortedByNumber();
            PlayerIdentity wanted = Array.Find(players, p => p.Number == forcePrism);
            if (wanted == null) return;
            if (wanted.Role != RoleType.Prism)
            {
                RoleType old = wanted.Role;
                PlayerIdentity current = Array.Find(players, p => p.Role == RoleType.Prism);
                PlayerIdentity other = current ?? Array.Find(players, p => p != wanted);
                wanted.ServerSetRole(RoleType.Prism);
                if (other != null && (current != null || old == RoleType.Atlas)) other.ServerSetRole(old);
                if (HalfSeen.Cipher.CipherWall.Instance != null) HalfSeen.Cipher.CipherWall.Instance.ServerSendCode();
                Debug.Log($"[HALF-SEEN] TEST forced PRISM to P{forcePrism}");
            }
            forcePrism = 0;
        }

        /// <summary>Tilts the view at a mouse-like 40 degrees per second.</summary>
        private static IEnumerator TurnPitch(PlayerLook look, float from, float to)
        {
            const float DegreesPerSecond = 40f;
            for (float t = 0f; t < 1f; t += Time.deltaTime * DegreesPerSecond / Mathf.Abs(to - from))
            {
                look.SetPitch(Mathf.Lerp(from, to, t));
                yield return null;
            }
            look.SetPitch(to);
        }

        private static void Teleport(FirstPersonController me, Vector3 position, float yaw)
        {
            var controller = me.GetComponent<CharacterController>();
            controller.enabled = false;
            me.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            controller.enabled = true;
        }
    }
}
#endif
