using System.Text;
using HalfSeen.Core;
using HalfSeen.Net;
using HalfSeen.Player;
using HalfSeen.Round;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HalfSeen.UI
{
    /// <summary>
    /// The result: outcome in big letters, a one-line explanation, the payouts, the traitor revealed
    /// and who voted for whom. The host can start the next round from here.
    /// </summary>
    public class ResultUI : MonoBehaviour
    {
        private RectTransform root;
        private Image stripe;
        private TextMeshProUGUI outcomeName;
        private TextMeshProUGUI outcomeLine;
        private TextMeshProUGUI teamPayout;
        private RectTransform teamCard;
        private TextMeshProUGUI agentCaption;
        private TextMeshProUGUI agentPayout;
        private TextMeshProUGUI reveal;
        private TextMeshProUGUI voteList;
        private TextMeshProUGUI statList;
        private Button playAgain;
        private Button replay;
        private TextMeshProUGUI waiting;

        private void Start()
        {
            RectTransform canvas = UiFactory.CreateCanvas(this, "ResultCanvas", 30);
            root = UiFactory.Panel(canvas, "Result", Color.clear);
            UiFactory.GradientBackground(root).GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.97f);

            var centre = new Vector2(0.5f, 0.5f);
            var top = new Vector2(0.5f, 1f);
            var bottom = new Vector2(0.5f, 0f);
            var size = new Vector2(1240f, 900f);
            Image card = UiFactory.Card(root, "Card", centre, Vector2.zero, size, UiFactory.Surface);
            Transform c = card.transform;
            stripe = UiFactory.Card(c, "Stripe", top, Vector2.zero, new Vector2(size.x, 12f), UiFactory.Accent);

            UiFactory.Caption(c, UIText.Result, top, new Vector2(0f, -56f), new Vector2(1100f, 40f));
            outcomeName = UiFactory.Label(c, string.Empty, 120f, top, new Vector2(0f, -90f), new Vector2(1160f, 140f), UiFactory.Text);
            outcomeName.fontStyle = FontStyles.Bold;
            outcomeName.characterSpacing = 10f;
            outcomeName.enableAutoSizing = true;
            outcomeName.fontSizeMin = 60f;
            outcomeName.fontSizeMax = 120f;
            outcomeLine = UiFactory.Label(c, string.Empty, 34f, top, new Vector2(0f, -236f), new Vector2(1100f, 50f), UiFactory.TextMuted);

            Image team = UiFactory.Card(c, "Team", top, new Vector2(-280f, -316f), new Vector2(520f, 130f), UiFactory.SurfaceRaised);
            teamCard = team.rectTransform;
            UiFactory.Caption(team.transform, UIText.TeamPayout, top, new Vector2(0f, -16f), new Vector2(480f, 32f));
            teamPayout = UiFactory.Label(team.transform, string.Empty, 56f, top, new Vector2(0f, -48f), new Vector2(480f, 70f), UiFactory.Accent);
            teamPayout.fontStyle = FontStyles.Bold;

            Image agent = UiFactory.Card(c, "Agent", top, new Vector2(280f, -316f), new Vector2(520f, 130f), UiFactory.SurfaceRaised);
            agentCaption = UiFactory.Caption(agent.transform, UIText.AgentPayout, top, new Vector2(0f, -16f), new Vector2(480f, 32f));
            agentPayout = UiFactory.Label(agent.transform, string.Empty, 56f, top, new Vector2(0f, -48f), new Vector2(480f, 70f), UiFactory.Danger);
            agentPayout.fontStyle = FontStyles.Bold;

            reveal = UiFactory.Label(c, string.Empty, 40f, top, new Vector2(0f, -476f), new Vector2(1100f, 56f), UiFactory.Text);
            reveal.fontStyle = FontStyles.Bold;

            UiFactory.Rect(c, "Divider", top, new Vector2(0f, -552f), new Vector2(1060f, 2f), UiFactory.Line);
            UiFactory.Caption(c, UIText.Votes, top, new Vector2(-280f, -572f), new Vector2(520f, 36f));
            voteList = UiFactory.Label(c, string.Empty, 28f, top, new Vector2(-280f, -612f), new Vector2(520f, 150f), UiFactory.Text);
            UiFactory.Caption(c, UIText.Stats, top, new Vector2(280f, -572f), new Vector2(520f, 36f));
            statList = UiFactory.Label(c, string.Empty, 26f, top, new Vector2(280f, -612f), new Vector2(560f, 150f), UiFactory.TextMuted);
            statList.lineSpacing = 12f;
            voteList.lineSpacing = 18f;

            replay = UiFactory.Button(c, UIText.WatchReplay, bottom, new Vector2(-220f, 40f), new Vector2(420f, 76f),
                () => RoundManager.Instance.ServerShowReplay(), true);
            playAgain = UiFactory.Button(c, UIText.PlayAgain, bottom, new Vector2(0f, 40f), new Vector2(420f, 76f),
                () => LanLobby.Instance.ReturnToLobby(), false);
            waiting = UiFactory.Label(c, UIText.WaitingForHostNext, UiFactory.BodySize, bottom, new Vector2(0f, 56f),
                new Vector2(1000f, 44f), UiFactory.TextMuted);
        }

        private void Update()
        {
            RoundManager round = RoundManager.Instance;
            RoundSummary summary = round != null ? round.Summary : null;
            bool show = summary != null && round.Phase == RoundPhase.Result;
            root.gameObject.SetActive(show);
            if (!show) return;

            Color color = OutcomeColor(summary.Outcome);
            stripe.color = color;
            outcomeName.text = UIText.OutcomeName(summary.Outcome);
            outcomeName.color = color;
            outcomeLine.text = UIText.OutcomeLine(summary.Outcome);
            teamPayout.text = UIText.Dollars(summary.TeamPayout);

            bool traitor = summary.Traitor != 0;
            agentCaption.transform.parent.gameObject.SetActive(traitor);
            teamCard.anchoredPosition = new Vector2(traitor ? -280f : 0f, -316f); // centred when it is alone
            agentPayout.text = UIText.Dollars(summary.AgentPayout);
            PlayerIdentity agent = traitor ? Find(summary.Traitor) : null;
            reveal.text = traitor ? UIText.TraitorReveal(summary.Traitor, agent != null ? agent.Role : RoleType.None)
                                  : UIText.NoTraitorReveal;
            reveal.color = traitor ? UiFactory.Danger : UiFactory.Text;
            voteList.text = VoteLines(summary);
            HalfSeen.Stats.RoundStats stats = HalfSeen.Stats.RoundLogger.Instance != null ? HalfSeen.Stats.RoundLogger.Instance.Stats : null;
            statList.text = stats != null ? StatLines(stats) : string.Empty;

            bool host = LanLobby.Instance != null && LanLobby.Instance.IsHost;
            playAgain.gameObject.SetActive(host);
            replay.gameObject.SetActive(host && round.ReplayEnabled);
            // Side by side when both show, centred when only Play Again does.
            ((RectTransform)playAgain.transform).anchoredPosition = new Vector2(round.ReplayEnabled ? 220f : 0f, 40f);
            waiting.gameObject.SetActive(!host);
        }

        private static string VoteLines(RoundSummary summary)
        {
            var text = new StringBuilder();
            foreach (PlayerIdentity player in PlayerIdentity.AllSortedByNumber())
            {
                int choice = summary.ChoiceOf(player.Number);
                string choiceText = choice < 0 ? UIText.NoVote : UIText.ChoiceName(choice);
                if (text.Length > 0) text.Append('\n');
                text.Append(UIText.VoteLine(UIText.PlayerName(player.Number), choiceText));
            }
            return text.ToString();
        }

        /// <summary>Four short, fun lines about the round.</summary>
        private static string StatLines(HalfSeen.Stats.RoundStats stats)
        {
            var text = new StringBuilder();
            text.AppendLine(HalfSeen.Stats.RoundStats.Most(stats.LaserHits, out int hitter, out int hits)
                ? UIText.MostLaserHits(hitter, hits) : UIText.NoLaserHits);
            text.AppendLine(HalfSeen.Stats.RoundStats.Most(stats.WrongCodes, out int typer, out int wrong)
                ? UIText.MostWrongCodes(typer, wrong) : UIText.NoWrongCodes);
            text.AppendLine(stats.DamageEvents > 0 ? UIText.LootDamage(stats.DamageTotal, stats.DamageEvents) : UIText.NoLootDamage);
            text.Append(UIText.HeistTime(stats.SecondsUsed));
            return text.ToString();
        }

        private static PlayerIdentity Find(int number)
        {
            foreach (PlayerIdentity player in PlayerIdentity.AllSortedByNumber())
                if (player.Number == number) return player;
            return null;
        }

        private static Color OutcomeColor(Outcome outcome)
        {
            switch (outcome)
            {
                case Outcome.CleanHeist:
                case Outcome.TeamWin: return UiFactory.Accent;
                case Outcome.HiddenAgent:
                case Outcome.AuditVictory: return UiFactory.Danger;
                default: return UiFactory.Warning;
            }
        }
    }
}
