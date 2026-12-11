using System.Text;
using HalfSeen.Core;
using HalfSeen.Net;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HalfSeen.UI
{
    /// <summary>Lobby panel: connected players, and Start for the host.</summary>
    public class LobbyUI : MonoBehaviour
    {
        private RectTransform panel;
        private TextMeshProUGUI players;
        private Button startButton;

        public void Build(RectTransform canvas)
        {
            panel = UiFactory.Panel(canvas, "Lobby", Color.clear);
            var button = new Vector2(420f, 80f);
            var wide = new Vector2(1600f, 50f);

            UiFactory.Label(panel, UIText.Lobby, 80f, new Vector2(0f, 360f), new Vector2(1200f, 110f));
            UiFactory.Label(panel, UIText.YourIp(LocalAddress.Describe()), 30f, new Vector2(0f, 270f), wide).color = UiFactory.Accent;
            players = UiFactory.Label(panel, string.Empty, 44f, new Vector2(0f, 80f), new Vector2(1200f, 260f));
            startButton = UiFactory.Button(panel, UIText.Start, new Vector2(0f, -170f), button, () => LanLobby.Instance.StartGame());
            UiFactory.Button(panel, UIText.Leave, new Vector2(0f, -280f), button, () => LanLobby.Instance.Leave());

            LanLobby.Instance.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (LanLobby.Instance != null) LanLobby.Instance.Changed -= Refresh;
        }

        private void Refresh()
        {
            LanLobby lobby = LanLobby.Instance;
            panel.gameObject.SetActive(lobby.InLobby);

            var text = new StringBuilder();
            for (int i = 1; i <= LanLobby.MaxPlayers; i++)
                text.AppendLine(UIText.LobbySlot(i, i <= lobby.PlayerCount, i == lobby.LocalPlayerNumber));
            if (!lobby.IsHost) text.AppendLine(UIText.WaitingForHost);
            players.text = text.ToString();

            startButton.gameObject.SetActive(lobby.IsHost);
            startButton.interactable = lobby.CanStart;
        }
    }
}
