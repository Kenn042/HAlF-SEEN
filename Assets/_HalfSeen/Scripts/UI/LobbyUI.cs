using HalfSeen.Core;
using HalfSeen.Net;
using HalfSeen.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HalfSeen.UI
{
    /// <summary>Lobby card: the host's IP, the three player slots, and Start for the host.</summary>
    public class LobbyUI : MonoBehaviour
    {
        private const float SlotHeight = 84f;

        private RectTransform panel;
        private readonly TextMeshProUGUI[] slotNames = new TextMeshProUGUI[LanLobby.MaxPlayers];
        private readonly TextMeshProUGUI[] slotTags = new TextMeshProUGUI[LanLobby.MaxPlayers];
        private readonly Image[] slotDots = new Image[LanLobby.MaxPlayers];
        private readonly Image[] slotCards = new Image[LanLobby.MaxPlayers];
        private TextMeshProUGUI footer;
        private Button startButton;
        private Button leaveButton;

        public void Build(RectTransform canvas)
        {
            panel = UiFactory.Panel(canvas, "Lobby", Color.clear);
            var centre = new Vector2(0.5f, 0.5f);
            var top = new Vector2(0.5f, 1f);
            Image card = UiFactory.Card(panel, "LobbyCard", centre, Vector2.zero, new Vector2(760f, 760f), UiFactory.Surface);
            Transform c = card.transform;

            TextMeshProUGUI title = UiFactory.Label(c, UIText.Lobby, UiFactory.HeadingSize, top, new Vector2(0f, -50f),
                new Vector2(660f, 70f), UiFactory.Text);
            title.fontStyle = FontStyles.Bold;
            title.characterSpacing = UiFactory.HeadingSpacing;

            if (!LanLobby.BrowserClient) BuildLanInfo(c, top);

            for (int i = 0; i < LanLobby.MaxPlayers; i++)
            {
                float firstSlot = LanLobby.BrowserClient ? 165f : 280f;
                Image slot = UiFactory.Card(c, "Slot" + (i + 1), top, new Vector2(0f, -firstSlot - i * (SlotHeight + 14f)),
                    new Vector2(660f, SlotHeight), UiFactory.SurfaceRaised);
                slotCards[i] = slot;
                var left = new Vector2(0f, 0.5f);
                slotDots[i] = UiFactory.Dot(slot.transform, "Dot", left, new Vector2(28f, 0f), 30f, PlayerIdentity.ColorFor(i + 1));
                slotNames[i] = UiFactory.Label(slot.transform, UIText.PlayerName(i + 1), UiFactory.BodySize, left,
                    new Vector2(80f, 0f), new Vector2(360f, 60f), UiFactory.Text, TextAlignmentOptions.MidlineLeft);
                slotTags[i] = UiFactory.Label(slot.transform, string.Empty, UiFactory.SmallSize, new Vector2(1f, 0.5f),
                    new Vector2(-28f, 0f), new Vector2(260f, 60f), UiFactory.TextMuted, TextAlignmentOptions.MidlineRight);
                slotTags[i].fontStyle = FontStyles.Bold | FontStyles.UpperCase;
                slotTags[i].characterSpacing = 6f;
            }

            footer = UiFactory.Label(c, string.Empty, UiFactory.SmallSize, new Vector2(0.5f, 0f), new Vector2(0f, 150f),
                new Vector2(660f, 40f), UiFactory.TextMuted);
            var bottom = new Vector2(0.5f, 0f);
            startButton = UiFactory.Button(c, UIText.Start, bottom, new Vector2(-170f, 50f), new Vector2(320f, 76f),
                () => LanLobby.Instance.StartGame(), true);
            leaveButton = UiFactory.Button(c, UIText.Leave, bottom, new Vector2(170f, 50f), new Vector2(320f, 76f),
                () => LanLobby.Instance.Leave(), false);

            LanLobby.Instance.Changed += Refresh;
            Refresh();
        }

        private static void BuildLanInfo(Transform card, Vector2 top)
        {
            Image ipBox = UiFactory.Card(card, "IpBox", top, new Vector2(0f, -136f), new Vector2(660f, 116f), UiFactory.SurfaceRaised);
            UiFactory.Caption(ipBox.transform, UIText.HostIpHint, top, new Vector2(0f, -14f), new Vector2(620f, 30f));
            TextMeshProUGUI ip = UiFactory.Label(ipBox.transform, LocalAddress.Describe(), 38f, new Vector2(0.5f, 0f),
                new Vector2(0f, 14f), new Vector2(620f, 50f), UiFactory.Accent);
            ip.fontStyle = FontStyles.Bold;
        }

        private void OnDestroy()
        {
            if (LanLobby.Instance != null) LanLobby.Instance.Changed -= Refresh;
        }

        private void Refresh()
        {
            LanLobby lobby = LanLobby.Instance;
            panel.gameObject.SetActive(lobby.InLobby);

            for (int i = 0; i < LanLobby.MaxPlayers; i++)
            {
                int number = i + 1;
                bool taken = number <= lobby.PlayerCount;
                bool you = number == lobby.LocalPlayerNumber;
                slotDots[i].color = taken ? PlayerIdentity.ColorFor(number) : UiFactory.Disabled;
                slotNames[i].color = taken ? UiFactory.Text : UiFactory.TextMuted;
                slotTags[i].text = !taken ? UIText.SlotWaiting : you ? UIText.SlotYou : number == 1 ? UIText.SlotHost : UIText.SlotReady;
                slotTags[i].color = you ? UiFactory.Accent : UiFactory.TextMuted;
                slotCards[i].color = you ? UiFactory.SurfaceHover : UiFactory.SurfaceRaised;
            }

            startButton.gameObject.SetActive(lobby.IsRoomLeader);
            ((RectTransform)leaveButton.transform).anchoredPosition = new Vector2(lobby.IsRoomLeader ? 170f : 0f, 50f);
            startButton.interactable = lobby.CanStart;
            footer.text = lobby.IsRoomLeader
                ? (lobby.CanStart ? string.Empty : UIText.NeedPlayers(lobby.PlayerCount, lobby.MinPlayersToStart))
                : UIText.WaitingForHost;
        }
    }
}
