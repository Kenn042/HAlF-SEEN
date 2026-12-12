using System.Collections.Generic;
using HalfSeen.Core;
using HalfSeen.Net;
using HalfSeen.Replay;
using HalfSeen.Round;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HalfSeen.UI
{
    /// <summary>
    /// Overlay for the split-screen replay: a label on each view (and a red DOUBLE AGENT tag on the traitor's),
    /// a timeline with event markers, and Play/Pause, Restart and Skip.
    /// </summary>
    public class ReplayUI : MonoBehaviour
    {
        private const float TimelineWidth = 1100f;
        private const float EventShowSeconds = 1.5f;

        private readonly List<GameObject> built = new List<GameObject>();
        private RectTransform root;
        private RectTransform viewLabels;
        private RectTransform timeline;
        private Image playhead;
        private TextMeshProUGUI time;
        private TextMeshProUGUI eventText;
        private TextMeshProUGUI lootText;
        private TextMeshProUGUI pauseLabel;
        private Image waiting;
        private TextMeshProUGUI waitingText;
        private ReplayData shown;

        private void Start()
        {
            RectTransform canvas = UiFactory.CreateCanvas(this, "ReplayCanvas", 40);
            root = UiFactory.Panel(canvas, "Replay", Color.clear);
            viewLabels = UiFactory.Panel(root, "ViewLabels", Color.clear);

            var bottom = new Vector2(0.5f, 0f);
            var left = new Vector2(0f, 0.5f);
            var right = new Vector2(1f, 0.5f);
            Image bar = UiFactory.Card(root, "Bar", bottom, new Vector2(0f, 24f), new Vector2(1860f, 150f), UiFactory.Surface);
            Transform b = bar.transform;
            UiFactory.Caption(b, UIText.ReplayTitle, new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(1200f, 30f));

            Button pause = UiFactory.Button(b, UIText.Pause, left, new Vector2(24f, -10f), new Vector2(170f, 64f),
                () => ReplayPlayer.Instance.TogglePause(), true);
            pauseLabel = pause.GetComponentInChildren<TextMeshProUGUI>();
            UiFactory.Button(b, UIText.Restart, left, new Vector2(206f, -10f), new Vector2(190f, 64f),
                () => ReplayPlayer.Instance.Restart(), false);

            timeline = UiFactory.Panel(b, "Timeline", Color.clear);
            UiFactory.Place(timeline, new Vector2(0.5f, 0.5f), new Vector2(40f, 0f), new Vector2(TimelineWidth, 16f));
            UiFactory.Bar(timeline, "Track", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(TimelineWidth, 8f), UiFactory.Line);
            playhead = UiFactory.Rect(timeline, "Playhead", new Vector2(0f, 0.5f), Vector2.zero, new Vector2(4f, 40f), UiFactory.Text);
            time = UiFactory.Label(b, string.Empty, UiFactory.SmallSize, new Vector2(0.5f, 0f), new Vector2(40f, 12f),
                new Vector2(TimelineWidth, 34f), UiFactory.TextMuted, TextAlignmentOptions.MidlineRight);
            eventText = UiFactory.Label(b, string.Empty, UiFactory.SmallSize, new Vector2(0.5f, 0f), new Vector2(40f, 12f),
                new Vector2(TimelineWidth, 34f), UiFactory.Danger, TextAlignmentOptions.MidlineLeft);
            eventText.fontStyle = FontStyles.Bold;
            lootText = UiFactory.Label(b, string.Empty, UiFactory.SmallSize, new Vector2(0.5f, 1f), new Vector2(40f, -12f),
                new Vector2(TimelineWidth, 30f), UiFactory.Accent, TextAlignmentOptions.MidlineRight);

            UiFactory.Button(b, UIText.Skip, right, new Vector2(-24f, -10f), new Vector2(170f, 64f), OnSkip, false);

            waiting = UiFactory.Card(root, "Waiting", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 140f), UiFactory.Surface);
            waitingText = UiFactory.Label(waiting.transform, string.Empty, UiFactory.BodySize, Vector2.zero, new Vector2(860f, 120f));
        }

        private static void OnSkip()
        {
            // The host takes everyone back to the lobby; a client just leaves the replay.
            if (LanLobby.Instance != null && LanLobby.Instance.IsRoomLeader) LanLobby.Instance.ReturnToLobby();
            else ReplayPlayer.Instance.Skip();
        }

        private void Update()
        {
            RoundManager round = RoundManager.Instance;
            ReplayPlayer player = ReplayPlayer.Instance;
            bool show = round != null && player != null && round.Phase == RoundPhase.Replay;
            root.gameObject.SetActive(show);
            if (!show) return;

            bool active = player.Active;
            waiting.gameObject.SetActive(!active);
            waitingText.text = player.Skipped ? UIText.WaitingForHostNext : UIText.ReplayLoading;
            viewLabels.gameObject.SetActive(active);
            timeline.parent.gameObject.SetActive(active);
            if (!active) return;

            if (shown != player.Data) Build(player, round);
            float duration = Mathf.Max(0.01f, player.Duration);
            playhead.rectTransform.anchoredPosition = new Vector2(player.Time / duration * TimelineWidth, 0f);
            time.text = UIText.ReplayTime(player.Time, player.Duration);
            pauseLabel.text = player.Paused ? UIText.PlayButton : UIText.Pause;
            lootText.text = UIText.Loot + "  " + UIText.Dollars(player.LootValue);
            eventText.text = RecentEvent(player);
        }

        private static string RecentEvent(ReplayPlayer player)
        {
            ReplayBuffer buffer = player.Data.Buffer;
            for (int i = buffer.EventCount - 1; i >= 0; i--)
            {
                ReplayEvent e = buffer.GetEvent(i);
                if (e.Time <= player.Time && player.Time - e.Time < EventShowSeconds)
                    return UIText.ReplayEventName((int)e.Type, e.Player);
            }
            return string.Empty;
        }

        private void Build(ReplayPlayer player, RoundManager round)
        {
            shown = player.Data;
            foreach (GameObject g in built) Destroy(g);
            built.Clear();

            int traitor = round.Summary != null ? round.Summary.Traitor : 0;
            int count = player.Panels.Count;
            for (int i = 0; i < count; i++)
            {
                ReplayPlayer.Panel panel = player.Panels[i];
                float centre = (i + 0.5f) / count;
                Color color = UiFactory.RoleColor(panel.Role);
                Image tag = UiFactory.Card(viewLabels, "View " + i, new Vector2(centre, 1f), new Vector2(0f, -24f),
                    new Vector2(380f, 64f), UiFactory.Surface);
                built.Add(tag.gameObject);
                TextMeshProUGUI label = UiFactory.Label(tag.transform, UIText.RoleName(panel.Role) + "   " + UIText.PlayerName(panel.Number),
                    28f, Vector2.zero, new Vector2(360f, 64f));
                label.color = color;
                label.fontStyle = FontStyles.Bold;
                UiFactory.Rect(tag.transform, "Underline", new Vector2(0.5f, 0f), Vector2.zero, new Vector2(380f, 4f), color);

                if (panel.Number == traitor)
                {
                    Image agent = UiFactory.Card(viewLabels, "Agent " + i, new Vector2(centre, 1f), new Vector2(0f, -100f),
                        new Vector2(300f, 52f), UiFactory.Danger);
                    built.Add(agent.gameObject);
                    TextMeshProUGUI text = UiFactory.Label(agent.transform, UIText.DoubleAgent, 26f, Vector2.zero, new Vector2(300f, 52f));
                    text.color = UiFactory.TextDark;
                    text.fontStyle = FontStyles.Bold;
                    text.characterSpacing = 8f;
                }
                if (i > 0)
                {
                    Image divider = UiFactory.Rect(viewLabels, "Divider " + i, new Vector2(i / (float)count, 0.5f), Vector2.zero,
                        new Vector2(4f, 4000f), UiFactory.Background);
                    built.Add(divider.gameObject);
                }
            }

            ReplayBuffer buffer = player.Data.Buffer;
            float duration = Mathf.Max(0.01f, buffer.Duration);
            for (int i = 0; i < buffer.EventCount; i++)
            {
                ReplayEvent e = buffer.GetEvent(i);
                Image marker = UiFactory.Dot(timeline, "Event " + i, new Vector2(0f, 0.5f),
                    new Vector2(Mathf.Clamp01(e.Time / duration) * TimelineWidth, 0f), 18f, EventColor(e.Type));
                built.Add(marker.gameObject);
            }
            playhead.transform.SetAsLastSibling();
        }

        private static Color EventColor(ReplayEventType type)
        {
            switch (type)
            {
                case ReplayEventType.LaserHit: return UiFactory.Danger;
                case ReplayEventType.LootDamage: return UiFactory.Warning;
                case ReplayEventType.WrongCode: return UiFactory.Danger;
                case ReplayEventType.Ping: return UiFactory.Info;
                default: return UiFactory.Accent;
            }
        }
    }
}
