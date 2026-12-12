using System.Text;
using HalfSeen.Core;
using HalfSeen.Net;
using HalfSeen.Player;
using HalfSeen.Round;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HalfSeen.UI
{
    /// <summary>
    /// Hidden demo panel (MASTER_PROMPT Phase 11): F9 on the host, only in demoMode.
    /// Shows FPS, ping, the phase, every player's role and the traitor, so the host can steer a live demo.
    /// </summary>
    public class DemoDebugUI : MonoBehaviour
    {
        private const float FpsSmoothing = 0.1f;

        [SerializeField] private BalanceConfig config;

        private RectTransform root;
        private TextMeshProUGUI text;
        private bool open;
        private float smoothedDelta = 1f / 60f;

        private void Start()
        {
            RectTransform canvas = UiFactory.CreateCanvas(this, "DemoDebugCanvas", 90);
            root = UiFactory.Panel(canvas, "DemoDebug", Color.clear);
            Image card = UiFactory.Card(root, "Card", new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(520f, 420f),
                UiFactory.WithAlpha(UiFactory.Background, 0.9f));
            UiFactory.Caption(card.transform, UIText.DebugTitle, new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(480f, 32f));
            text = UiFactory.Label(card.transform, string.Empty, UiFactory.SmallSize, new Vector2(0f, 1f), new Vector2(24f, -56f),
                new Vector2(472f, 340f), UiFactory.Text, TextAlignmentOptions.TopLeft);
            root.gameObject.SetActive(false);
        }

        private void Update()
        {
            smoothedDelta = Mathf.Lerp(smoothedDelta, Time.unscaledDeltaTime, FpsSmoothing);
            LanLobby lobby = LanLobby.Instance;
            RoundManager round = RoundManager.Instance;
            bool allowed = config != null && config.demoMode && lobby != null && lobby.IsHost && round != null;
            if (allowed && Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame) open = !open;
            root.gameObject.SetActive(allowed && open);
            if (!allowed || !open) return;

            var lines = new StringBuilder();
            lines.AppendLine(UIText.DebugFps(1f / Mathf.Max(0.0001f, smoothedDelta)));
            lines.AppendLine(UIText.DebugPing(round.TimeManager != null ? (long)round.TimeManager.RoundTripTime : 0));
            lines.AppendLine(UIText.DebugPhase(round.Phase.ToString(), round.SecondsLeft));
            foreach (PlayerIdentity player in PlayerIdentity.AllSortedByNumber())
                lines.AppendLine(UIText.DebugPlayer(player.Number, player.Role, player.Number == round.ServerTraitor));
            lines.Append(round.ServerTraitor != 0 ? UIText.DebugTraitor(round.ServerTraitor) : UIText.NoTraitorReveal);
            text.text = lines.ToString();
        }
    }
}
