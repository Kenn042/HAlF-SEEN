using HalfSeen.Core;
using HalfSeen.Player;
using HalfSeen.Round;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HalfSeen.UI
{
    /// <summary>Full-screen briefing card: your role, your goal, your controls, and a countdown bar.</summary>
    public class BriefingUI : MonoBehaviour
    {
        [SerializeField] private BalanceConfig config;

        private RectTransform root;
        private Image stripe;
        private TextMeshProUGUI roleCaption;
        private TextMeshProUGUI roleName;
        private TextMeshProUGUI tagline;
        private TextMeshProUGUI goal;
        private TextMeshProUGUI controls;
        private TextMeshProUGUI countdown;
        private Image countdownBar;

        private void Start()
        {
            RectTransform canvas = UiFactory.CreateCanvas(this, "BriefingCanvas", 10);
            root = UiFactory.Panel(canvas, "Briefing", Color.clear);
            UiFactory.GradientBackground(root).GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.97f);

            var centre = new Vector2(0.5f, 0.5f);
            var top = new Vector2(0.5f, 1f);
            var size = new Vector2(1240f, 820f);
            Image card = UiFactory.Card(root, "Card", centre, Vector2.zero, size, UiFactory.Surface);
            Transform c = card.transform;
            stripe = UiFactory.Card(c, "Stripe", top, Vector2.zero, new Vector2(size.x, 12f), UiFactory.Accent);

            UiFactory.Caption(c, UIText.Briefing, top, new Vector2(0f, -60f), new Vector2(1100f, 40f));
            roleCaption = UiFactory.Caption(c, UIText.YourRole, top, new Vector2(0f, -120f), new Vector2(1100f, 40f));
            roleName = UiFactory.Label(c, string.Empty, 150f, top, new Vector2(0f, -150f), new Vector2(1100f, 170f), UiFactory.Text);
            roleName.fontStyle = FontStyles.Bold;
            roleName.characterSpacing = 16f;
            tagline = UiFactory.Label(c, string.Empty, 34f, top, new Vector2(0f, -320f), new Vector2(1100f, 50f), UiFactory.TextMuted);
            goal = UiFactory.Label(c, string.Empty, 38f, top, new Vector2(0f, -385f), new Vector2(1060f, 110f), UiFactory.Text);

            UiFactory.Rect(c, "Divider", top, new Vector2(0f, -515f), new Vector2(1060f, 2f), UiFactory.Line);
            UiFactory.Caption(c, UIText.Controls, top, new Vector2(0f, -535f), new Vector2(1060f, 36f));
            controls = UiFactory.Label(c, string.Empty, 28f, top, new Vector2(0f, -575f), new Vector2(1060f, 90f), UiFactory.TextMuted);
            controls.lineSpacing = 20f;

            var bottom = new Vector2(0.5f, 0f);
            countdown = UiFactory.Label(c, string.Empty, 30f, bottom, new Vector2(0f, 64f), new Vector2(1060f, 44f), UiFactory.Text);
            countdown.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            countdown.characterSpacing = 6f;
            countdownBar = UiFactory.Bar(c, "Countdown", bottom, new Vector2(0f, 34f), new Vector2(1060f, 10f), UiFactory.Accent);
        }

        private void Update()
        {
            PlayerIdentity me = PlayerIdentity.Local;
            RoundManager round = RoundManager.Instance;
            bool show = me != null && round != null && round.Phase == RoundPhase.Briefing;
            root.gameObject.SetActive(show);
            if (!show) return;

            Color color = UiFactory.RoleColor(me.Role);
            stripe.color = color;
            roleName.text = UIText.RoleName(me.Role);
            roleName.color = color;
            tagline.text = UIText.RoleTagline(me.Role);
            // The traitor's secret briefing (MASTER_PROMPT 7.5) arrives by TargetRpc to this machine only.
            bool secret = round.LocalIsTraitor;
            roleCaption.text = secret ? UIText.SecretRole : UIText.YourRole;
            roleCaption.color = secret ? UiFactory.Danger : UiFactory.TextMuted;
            goal.text = secret ? UIText.TraitorGoal : UIText.RoleGoal(me.Role);
            goal.color = secret ? UiFactory.Danger : UiFactory.Text;
            controls.text = UIText.RoleControls(me.Role);
            countdown.text = UIText.StartsIn(round.SecondsLeft);
            countdownBar.color = color;
            float total = config != null ? config.ActiveBriefingSeconds : 1f;
            UiFactory.SetBar(countdownBar, round.SecondsLeft / Mathf.Max(1f, total));
        }
    }
}
