using HalfSeen.Core;
using HalfSeen.Player;
using HalfSeen.Round;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HalfSeen.UI
{
    /// <summary>In-game HUD: role badge, a thin frame in the role colour, and the heist timer.</summary>
    public class HudUI : MonoBehaviour
    {
        private const float FrameWidth = 6f;
        private const float FrameAlpha = 0.45f;

        private RectTransform root;
        private Image badge;
        private TextMeshProUGUI roleName;
        private TextMeshProUGUI timer;
        private Image[] frame;
        private RoleType shownRole = (RoleType)(-1);

        private void Start()
        {
            RectTransform canvas = UiFactory.CreateCanvas("HudCanvas");
            canvas.GetComponent<Canvas>().sortingOrder = 0;
            root = UiFactory.Panel(canvas, "Hud", Color.clear);

            badge = UiFactory.Anchored(root, "RoleBadge", new Vector2(0f, 1f), new Vector2(30f, -30f), new Vector2(260f, 70f), Color.white).GetComponent<Image>();
            roleName = UiFactory.Label(badge.transform, string.Empty, 40f, Vector2.zero, new Vector2(260f, 70f));
            roleName.color = Color.black;
            roleName.fontStyle = FontStyles.Bold;

            timer = UiFactory.Label(root, string.Empty, 46f, Vector2.zero, new Vector2(300f, 70f));
            var timerRect = timer.rectTransform;
            timerRect.anchorMin = timerRect.anchorMax = timerRect.pivot = new Vector2(0.5f, 1f);
            timerRect.anchoredPosition = new Vector2(0f, -30f);

            frame = new[]
            {
                Edge(new Vector2(0f, 1f), new Vector2(1f, 1f)), Edge(new Vector2(0f, 0f), new Vector2(1f, 0f)),
                Edge(new Vector2(0f, 0f), new Vector2(0f, 1f)), Edge(new Vector2(1f, 0f), new Vector2(1f, 1f))
            };
        }

        private Image Edge(Vector2 min, Vector2 max)
        {
            RectTransform edge = UiFactory.Anchored(root, "Frame", min, Vector2.zero, Vector2.zero, Color.clear);
            edge.anchorMin = min;
            edge.anchorMax = max;
            edge.sizeDelta = new Vector2(min.x == max.x ? FrameWidth : 0f, min.y == max.y ? FrameWidth : 0f);
            return edge.GetComponent<Image>();
        }

        private void Update()
        {
            PlayerIdentity me = PlayerIdentity.Local;
            RoundManager round = RoundManager.Instance;
            bool show = me != null && me.Role != RoleType.None && round != null && round.Phase == RoundPhase.Heist;
            root.gameObject.SetActive(show);
            if (!show) return;

            timer.text = UIText.TimeLeft(round.SecondsLeft);
            if (me.Role == shownRole) return;

            shownRole = me.Role;
            Color color = UiFactory.RoleColor(shownRole);
            badge.color = color;
            roleName.text = UIText.RoleName(shownRole);
            foreach (Image edge in frame) edge.color = new Color(color.r, color.g, color.b, FrameAlpha);
        }
    }
}
