using HalfSeen.Cipher;
using HalfSeen.Core;
using HalfSeen.Lasers;
using HalfSeen.Loot;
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
        private const float FlashSeconds = 0.5f;
        private const float HintSeconds = 2f;

        [SerializeField] private BalanceConfig config;

        private RectTransform root;
        private Image badge;
        private TextMeshProUGUI roleName;
        private TextMeshProUGUI timer;
        private TextMeshProUGUI lootValue;
        private TextMeshProUGUI prompt;
        private TextMeshProUGUI hint;
        private TextMeshProUGUI ability;
        private TextMeshProUGUI banner;
        private float bannerUntil;
        private TextMeshProUGUI panelLog;
        private TextMeshProUGUI alarmText;
        private FragileLoot watchedLoot;
        private float flashUntil;
        private float hintUntil;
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

            lootValue = UiFactory.Label(root, string.Empty, 34f, Vector2.zero, new Vector2(700f, 50f));
            Pin(lootValue.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -95f));
            prompt = UiFactory.Label(root, string.Empty, 30f, Vector2.zero, new Vector2(1200f, 50f));
            Pin(prompt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 160f));
            hint = UiFactory.Label(root, string.Empty, 36f, Vector2.zero, new Vector2(1200f, 60f));
            hint.color = new Color(1f, 0.85f, 0.3f);
            Pin(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 220f));
            CarryInteractor.RefusedNotAtlas += ShowNotAtlasHint;
            ability = UiFactory.Label(root, string.Empty, 30f, Vector2.zero, new Vector2(500f, 50f));
            ability.alignment = TextAlignmentOptions.Left;
            Pin(ability.rectTransform, new Vector2(0f, 0f), new Vector2(30f, 30f));
            banner = UiFactory.Label(root, string.Empty, 34f, Vector2.zero, new Vector2(1400f, 50f));
            banner.color = new Color(0.4f, 1f, 1f);
            Pin(banner.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -150f));
            LaserPing.PingStarted += ShowPingBanner;
            panelLog = UiFactory.Label(root, string.Empty, 28f, Vector2.zero, new Vector2(1200f, 44f));
            panelLog.color = new Color(1f, 0.9f, 0.6f);
            Pin(panelLog.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -195f));
            alarmText = UiFactory.Label(root, string.Empty, 52f, Vector2.zero, new Vector2(1400f, 80f));
            alarmText.color = new Color(1f, 0.15f, 0.1f);
            alarmText.fontStyle = FontStyles.Bold;
            Pin(alarmText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 180f));

            frame = new[]
            {
                Edge(new Vector2(0f, 1f), new Vector2(1f, 1f)), Edge(new Vector2(0f, 0f), new Vector2(1f, 0f)),
                Edge(new Vector2(0f, 0f), new Vector2(0f, 1f)), Edge(new Vector2(1f, 0f), new Vector2(1f, 1f))
            };
        }

        private void OnDestroy()
        {
            CarryInteractor.RefusedNotAtlas -= ShowNotAtlasHint;
            LaserPing.PingStarted -= ShowPingBanner;
            if (watchedLoot != null) watchedLoot.ValueChanged -= OnLootValueChanged;
        }

        private static void Pin(RectTransform rect, Vector2 anchor, Vector2 position)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
        }

        private void ShowNotAtlasHint()
        {
            hint.text = UIText.OnlyAtlasCanCarry;
            hintUntil = Time.time + HintSeconds;
        }

        private void ShowPingBanner(int player)
        {
            banner.text = UIText.PingBy(player);
            bannerUntil = Time.time + config.pingDuration;
        }

        private void OnLootValueChanged(float previous, float next)
        {
            if (next < previous) flashUntil = Time.time + FlashSeconds;
        }

        private void UpdateLoot()
        {
            FragileLoot loot = FragileLoot.Instance;
            if (loot != watchedLoot)
            {
                if (watchedLoot != null) watchedLoot.ValueChanged -= OnLootValueChanged;
                watchedLoot = loot;
                if (loot != null) loot.ValueChanged += OnLootValueChanged;
            }

            lootValue.gameObject.SetActive(loot != null);
            if (loot != null)
            {
                lootValue.text = loot.IsShattered ? UIText.LootShattered : UIText.LootValue(loot.Value, loot.Fraction);
                float flash = Mathf.Clamp01((flashUntil - Time.time) / FlashSeconds);
                lootValue.color = Color.Lerp(Color.white, new Color(1f, 0.2f, 0.2f), loot.IsShattered ? 1f : flash);
            }
            CodePanel panel = CodePanel.Instance;
            prompt.text = panel != null && panel.LocalPlayerAtPanel ? UIText.PanelPrompt : CarryInteractor.Prompt;
            panelLog.text = panel != null ? panel.LogLine : string.Empty;
            bool alarmOn = panel != null && panel.AlarmActive;
            alarmText.gameObject.SetActive(alarmOn);
            if (alarmOn) alarmText.text = UIText.Alarm(config.alarmPenaltySeconds);
            banner.gameObject.SetActive(Time.time < bannerUntil);
            PlayerIdentity me = PlayerIdentity.Local;
            bool prism = me != null && me.Role == RoleType.Prism;
            ability.gameObject.SetActive(prism);
            if (prism)
                ability.text = LaserPing.LocalCooldownLeft > 0f ? UIText.PingCooldown(LaserPing.LocalCooldownLeft) : UIText.PingReady;
            hint.gameObject.SetActive(Time.time < hintUntil);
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
            UpdateLoot();
            if (me.Role == shownRole) return;

            shownRole = me.Role;
            Color color = UiFactory.RoleColor(shownRole);
            badge.color = color;
            roleName.text = UIText.RoleName(shownRole);
            foreach (Image edge in frame) edge.color = new Color(color.r, color.g, color.b, FrameAlpha);
        }
    }
}
