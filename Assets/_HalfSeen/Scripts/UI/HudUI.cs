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
    /// <summary>
    /// In-game HUD. Top: role badge, timer, loot card, ping banner, panel log. Centre: crosshair
    /// and alarm. Bottom: interaction prompt, hints, PRISM's ping ability. Edge: role-colour frame.
    /// </summary>
    public class HudUI : MonoBehaviour
    {
        private const float Margin = 40f;
        private const float FrameWidth = 4f;
        private const float FrameAlpha = 0.35f;
        private const float AlarmFrameWidth = 18f;
        private const float FlashSeconds = 0.6f;
        private const float HintSeconds = 2f;
        private const int TimerWarningSeconds = 30;
        private const float CrackedFrom = 0.70f;
        private const float GlowFrom = 0.35f;

        [SerializeField] private BalanceConfig config;

        private RectTransform root;
        private Image badge;
        private TextMeshProUGUI roleName;
        private TextMeshProUGUI agentTag;
        private TextMeshProUGUI timer;
        private Image lootCard;
        private TextMeshProUGUI lootValue;
        private TextMeshProUGUI lootPercent;
        private Image lootBar;
        private Image banner;
        private TextMeshProUGUI bannerText;
        private Image logCard;
        private TextMeshProUGUI logText;
        private Image promptCard;
        private TextMeshProUGUI promptKey;
        private TextMeshProUGUI promptText;
        private Image hintCard;
        private TextMeshProUGUI hintText;
        private Image abilityCard;
        private TextMeshProUGUI abilityStatus;
        private Image abilityBar;
        private Image alarmCard;
        private TextMeshProUGUI alarmText;
        private Image[] frame;
        private Image[] alarmFrame;

        private FragileLoot watchedLoot;
        private float flashUntil;
        private float hintUntil;
        private float bannerUntil;
        private RoleType shownRole = (RoleType)(-1);

        private void Start()
        {
            RectTransform canvas = UiFactory.CreateCanvas(this, "HudCanvas");
            root = UiFactory.Panel(canvas, "Hud", Color.clear);
            frame = Frame("RoleFrame", FrameWidth);
            alarmFrame = Frame("AlarmFrame", AlarmFrameWidth);
            BuildTop();
            BuildCentre();
            BuildBottom();
            CarryInteractor.RefusedNotAtlas += ShowNotAtlasHint;
            LaserPing.PingStarted += ShowPingBanner;
        }

        private void BuildTop()
        {
            var topLeft = new Vector2(0f, 1f);
            var top = new Vector2(0.5f, 1f);
            var topRight = new Vector2(1f, 1f);

            badge = UiFactory.Card(root, "RoleBadge", topLeft, new Vector2(Margin, -Margin), new Vector2(250f, 64f), Color.white);
            roleName = UiFactory.Label(badge.transform, string.Empty, 34f, Vector2.zero, new Vector2(250f, 64f));
            roleName.color = UiFactory.TextDark;
            roleName.fontStyle = FontStyles.Bold;
            roleName.characterSpacing = 10f;

            // Only the traitor's own machine ever shows this.
            agentTag = UiFactory.Label(root, UIText.DoubleAgent, UiFactory.SmallSize, topLeft, new Vector2(Margin + 4f, -Margin - 70f),
                new Vector2(300f, 34f), UiFactory.Danger, TextAlignmentOptions.MidlineLeft);
            agentTag.fontStyle = FontStyles.Bold;
            agentTag.characterSpacing = UiFactory.HeadingSpacing;

            Image timerCard = UiFactory.Card(root, "Timer", top, new Vector2(0f, -30f), new Vector2(210f, 78f), UiFactory.Surface);
            timer = UiFactory.Label(timerCard.transform, string.Empty, 50f, Vector2.zero, new Vector2(210f, 78f));
            timer.fontStyle = FontStyles.Bold;

            lootCard = UiFactory.Card(root, "Loot", topRight, new Vector2(-Margin, -Margin), new Vector2(400f, 118f), UiFactory.Surface);
            Transform l = lootCard.transform;
            UiFactory.Caption(l, UIText.Loot, topLeft, new Vector2(24f, -14f), new Vector2(200f, 30f), TextAlignmentOptions.MidlineLeft);
            lootValue = UiFactory.Label(l, string.Empty, 42f, topLeft, new Vector2(24f, -40f), new Vector2(260f, 50f),
                UiFactory.Text, TextAlignmentOptions.MidlineLeft);
            lootValue.fontStyle = FontStyles.Bold;
            lootPercent = UiFactory.Label(l, string.Empty, 30f, topRight, new Vector2(-24f, -44f), new Vector2(140f, 44f),
                UiFactory.TextMuted, TextAlignmentOptions.MidlineRight);
            lootBar = UiFactory.Bar(l, "Condition", new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(352f, 10f), UiFactory.Accent);

            banner = UiFactory.Card(root, "PingBanner", top, new Vector2(0f, -124f), new Vector2(860f, 54f),
                UiFactory.WithAlpha(UiFactory.Info, 0.16f));
            bannerText = UiFactory.Label(banner.transform, string.Empty, 28f, Vector2.zero, new Vector2(840f, 54f));
            bannerText.color = UiFactory.Info;
            bannerText.fontStyle = FontStyles.Bold;

            logCard = UiFactory.Card(root, "PanelLog", top, new Vector2(0f, -188f), new Vector2(860f, 50f), UiFactory.Surface);
            logText = UiFactory.Label(logCard.transform, string.Empty, 26f, Vector2.zero, new Vector2(840f, 50f));
            logText.color = UiFactory.Accent;
        }

        private void BuildCentre()
        {
            var centre = new Vector2(0.5f, 0.5f);
            UiFactory.Dot(root, "CrosshairShadow", centre, Vector2.zero, 10f, new Color(0f, 0f, 0f, 0.5f));
            UiFactory.Dot(root, "Crosshair", centre, Vector2.zero, 6f, new Color(1f, 1f, 1f, 0.9f));

            alarmCard = UiFactory.Card(root, "Alarm", centre, new Vector2(0f, 200f), new Vector2(900f, 96f), UiFactory.Danger);
            alarmText = UiFactory.Label(alarmCard.transform, string.Empty, 46f, Vector2.zero, new Vector2(880f, 96f));
            alarmText.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            alarmText.characterSpacing = 6f;
        }

        private void BuildBottom()
        {
            var bottom = new Vector2(0.5f, 0f);
            promptCard = UiFactory.Card(root, "Prompt", bottom, new Vector2(0f, 120f), new Vector2(900f, 68f), UiFactory.Surface);
            promptKey = UiFactory.KeyCap(promptCard.transform, "E", new Vector2(0f, 0.5f), new Vector2(14f, 0f), 44f);
            promptText = UiFactory.Label(promptCard.transform, string.Empty, 28f, new Vector2(0f, 0.5f), new Vector2(72f, 0f),
                new Vector2(810f, 60f), UiFactory.Text, TextAlignmentOptions.MidlineLeft);

            hintCard = UiFactory.Card(root, "Hint", bottom, new Vector2(0f, 200f), new Vector2(640f, 58f),
                UiFactory.WithAlpha(UiFactory.Warning, 0.9f));
            hintText = UiFactory.Label(hintCard.transform, string.Empty, 28f, Vector2.zero, new Vector2(620f, 58f));
            hintText.color = UiFactory.TextDark;
            hintText.fontStyle = FontStyles.Bold;

            abilityCard = UiFactory.Card(root, "Ability", Vector2.zero, new Vector2(Margin, Margin), new Vector2(380f, 100f), UiFactory.Surface);
            Transform a = abilityCard.transform;
            UiFactory.KeyCap(a, "Q", new Vector2(0f, 0.5f), new Vector2(20f, 8f), 56f);
            UiFactory.Caption(a, UIText.LaserPing, new Vector2(0f, 1f), new Vector2(96f, -16f), new Vector2(260f, 30f),
                TextAlignmentOptions.MidlineLeft);
            abilityStatus = UiFactory.Label(a, string.Empty, 28f, new Vector2(0f, 1f), new Vector2(96f, -42f), new Vector2(260f, 34f),
                UiFactory.Text, TextAlignmentOptions.MidlineLeft);
            abilityStatus.fontStyle = FontStyles.Bold;
            abilityBar = UiFactory.Bar(a, "Cooldown", new Vector2(0f, 0f), new Vector2(96f, 14f), new Vector2(260f, 8f),
                UiFactory.RoleColor(RoleType.Prism));
        }

        private Image[] Frame(string name, float width)
        {
            var edges = new Image[4];
            Vector2[,] anchors =
            {
                { new Vector2(0f, 1f), new Vector2(1f, 1f) }, { new Vector2(0f, 0f), new Vector2(1f, 0f) },
                { new Vector2(0f, 0f), new Vector2(0f, 1f) }, { new Vector2(1f, 0f), new Vector2(1f, 1f) }
            };
            for (int i = 0; i < 4; i++)
            {
                Image edge = UiFactory.Rect(root, name, anchors[i, 0], Vector2.zero, Vector2.zero, Color.clear);
                RectTransform rect = edge.rectTransform;
                rect.anchorMin = anchors[i, 0];
                rect.anchorMax = anchors[i, 1];
                rect.pivot = anchors[i, 0];
                rect.sizeDelta = new Vector2(i >= 2 ? width : 0f, i < 2 ? width : 0f);
                edges[i] = edge;
            }
            return edges;
        }

        private void OnDestroy()
        {
            CarryInteractor.RefusedNotAtlas -= ShowNotAtlasHint;
            LaserPing.PingStarted -= ShowPingBanner;
            if (watchedLoot != null) watchedLoot.ValueChanged -= OnLootValueChanged;
        }

        private void ShowNotAtlasHint()
        {
            hintText.text = UIText.OnlyAtlasCanCarry;
            hintUntil = Time.time + HintSeconds;
        }

        private void ShowPingBanner(int player)
        {
            bannerText.text = UIText.PingBy(player);
            bannerUntil = Time.time + config.pingDuration;
        }

        private void OnLootValueChanged(float previous, float next)
        {
            if (next < previous) flashUntil = Time.time + FlashSeconds;
        }

        private void Update()
        {
            PlayerIdentity me = PlayerIdentity.Local;
            RoundManager round = RoundManager.Instance;
            bool show = me != null && me.Role != RoleType.None && round != null && round.Phase == RoundPhase.Heist;
            root.gameObject.SetActive(show);
            if (!show) return;

            UpdateRole(me.Role);
            agentTag.gameObject.SetActive(round.LocalIsTraitor);
            timer.text = UIText.TimeLeft(round.SecondsLeft);
            timer.color = round.SecondsLeft <= TimerWarningSeconds ? UiFactory.Danger : UiFactory.Text;
            UpdateLoot();
            UpdatePanel();
            UpdatePrompt();
            UpdateAbility(me.Role);
            banner.gameObject.SetActive(Time.time < bannerUntil);
            hintCard.gameObject.SetActive(Time.time < hintUntil);
        }

        private void UpdateRole(RoleType role)
        {
            if (role == shownRole) return;
            shownRole = role;
            Color color = UiFactory.RoleColor(role);
            badge.color = color;
            roleName.text = UIText.RoleName(role);
            foreach (Image edge in frame) edge.color = UiFactory.WithAlpha(color, FrameAlpha);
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
            lootCard.gameObject.SetActive(loot != null);
            if (loot == null) return;

            float fraction = loot.Fraction;
            Color condition = fraction >= CrackedFrom ? UiFactory.Accent : fraction >= GlowFrom ? UiFactory.Warning : UiFactory.Danger;
            lootValue.text = loot.IsShattered ? UIText.LootShattered : UIText.Dollars(loot.Value);
            lootPercent.text = UIText.Percent(fraction);
            lootBar.color = condition;
            UiFactory.SetBar(lootBar, fraction);

            float flash = loot.IsShattered ? 1f : Mathf.Clamp01((flashUntil - Time.time) / FlashSeconds);
            lootCard.color = Color.Lerp(UiFactory.Surface, UiFactory.WithAlpha(UiFactory.Danger, 0.85f), flash);
            lootValue.color = Color.Lerp(UiFactory.Text, Color.white, flash);
        }

        private void UpdatePanel()
        {
            CodePanel panel = CodePanel.Instance;
            string log = panel != null ? panel.LogLine : string.Empty;
            logCard.gameObject.SetActive(log.Length > 0);
            logText.text = log;

            bool alarmOn = panel != null && panel.AlarmActive;
            alarmCard.gameObject.SetActive(alarmOn);
            float pulse = Mathf.Sin(Time.time * 8f) * 0.5f + 0.5f;
            foreach (Image edge in alarmFrame) edge.color = alarmOn ? UiFactory.WithAlpha(UiFactory.Danger, 0.35f + 0.45f * pulse) : Color.clear;
            if (alarmOn) alarmText.text = UIText.Alarm(config.alarmPenaltySeconds);
        }

        /// <summary>Prompts written as "E  text" get a key cap for the first letter.</summary>
        private void UpdatePrompt()
        {
            CodePanel panel = CodePanel.Instance;
            string text = panel != null && panel.LocalPlayerAtPanel ? UIText.PanelPrompt : CarryInteractor.Prompt;
            promptCard.gameObject.SetActive(!string.IsNullOrEmpty(text));
            if (string.IsNullOrEmpty(text)) return;

            bool hasKey = text.Length > 3 && text[1] == ' ' && text[2] == ' ';
            promptKey.transform.parent.gameObject.SetActive(hasKey);
            promptKey.text = hasKey ? text.Substring(0, 1) : string.Empty;
            promptText.text = hasKey ? text.Substring(3) : text;
            promptText.rectTransform.anchoredPosition = new Vector2(hasKey ? 72f : 24f, 0f);
        }

        private void UpdateAbility(RoleType role)
        {
            bool prism = role == RoleType.Prism;
            abilityCard.gameObject.SetActive(prism);
            if (!prism) return;
            float left = LaserPing.LocalCooldownLeft;
            float total = config.pingDuration + config.pingCooldown;
            abilityStatus.text = left > 0f ? UIText.Seconds(left) : UIText.Ready;
            abilityStatus.color = left > 0f ? UiFactory.TextMuted : UiFactory.Text;
            UiFactory.SetBar(abilityBar, 1f - left / total);
        }
    }
}
