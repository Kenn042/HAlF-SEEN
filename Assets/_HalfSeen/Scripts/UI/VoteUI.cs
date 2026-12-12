using System.Collections.Generic;
using HalfSeen.Core;
using HalfSeen.Player;
using HalfSeen.Round;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HalfSeen.UI
{
    /// <summary>
    /// The 30-second vote: one button per other player plus "There was no traitor",
    /// and a live count of who has voted (never whom they voted for).
    /// </summary>
    public class VoteUI : MonoBehaviour
    {
        private const float OptionHeight = 84f;
        private const float OptionGap = 14f;
        private const float OptionWidth = 860f;

        private readonly List<Button> options = new List<Button>();
        private RectTransform root;
        private RectTransform optionArea;
        private TextMeshProUGUI heistLine;
        private TextMeshProUGUI status;
        private TextMeshProUGUI countdown;
        private Image countdownBar;
        private bool built;

        private void Start()
        {
            RectTransform canvas = UiFactory.CreateCanvas(this, "VoteCanvas", 20);
            root = UiFactory.Panel(canvas, "Vote", Color.clear);
            UiFactory.GradientBackground(root).GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.94f);

            var centre = new Vector2(0.5f, 0.5f);
            var top = new Vector2(0.5f, 1f);
            var bottom = new Vector2(0.5f, 0f);
            var size = new Vector2(1100f, 800f);
            Image card = UiFactory.Card(root, "Card", centre, Vector2.zero, size, UiFactory.Surface);
            Transform c = card.transform;
            UiFactory.Card(c, "Stripe", top, Vector2.zero, new Vector2(size.x, 12f), UiFactory.Danger);

            UiFactory.Caption(c, UIText.Vote, top, new Vector2(0f, -56f), new Vector2(1000f, 40f));
            TextMeshProUGUI question = UiFactory.Label(c, UIText.VoteQuestion, UiFactory.HeadingSize, top,
                new Vector2(0f, -96f), new Vector2(1000f, 70f), UiFactory.Text);
            question.fontStyle = FontStyles.Bold;
            heistLine = UiFactory.Label(c, string.Empty, UiFactory.BodySize, top, new Vector2(0f, -176f),
                new Vector2(1000f, 44f), UiFactory.TextMuted);

            optionArea = UiFactory.Panel(c, "Options", Color.clear);
            UiFactory.Place(optionArea, top, new Vector2(0f, -250f), new Vector2(OptionWidth, 3f * (OptionHeight + OptionGap)));

            status = UiFactory.Label(c, string.Empty, UiFactory.BodySize, bottom, new Vector2(0f, 110f),
                new Vector2(1000f, 44f), UiFactory.Text);
            countdown = UiFactory.Label(c, string.Empty, UiFactory.SmallSize, bottom, new Vector2(0f, 66f),
                new Vector2(1000f, 36f), UiFactory.TextMuted);
            countdown.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            countdown.characterSpacing = 4f;
            countdownBar = UiFactory.Bar(c, "Countdown", bottom, new Vector2(0f, 36f), new Vector2(940f, 10f), UiFactory.Danger);
        }

        private void Update()
        {
            RoundManager round = RoundManager.Instance;
            VoteManager vote = VoteManager.Instance;
            PlayerIdentity me = PlayerIdentity.Local;
            bool show = round != null && vote != null && me != null && round.Phase == RoundPhase.Vote;
            root.gameObject.SetActive(show);
            if (!show)
            {
                built = false;
                return;
            }
            if (!built) BuildOptions(me);

            heistLine.text = UIText.HeistEndLine(round.HeistEndReason, round.HeistV, round.StartValue);
            foreach (Button option in options) option.interactable = !vote.LocalHasVoted;
            string count = UIText.VotesCast(vote.VotesCast, vote.Voters);
            status.text = vote.LocalHasVoted ? UIText.YouVoted(UIText.ChoiceName(vote.LocalChoice)) + "   " + count : count;
            countdown.text = UIText.VoteEndsIn(round.SecondsLeft);
            UiFactory.SetBar(countdownBar, round.SecondsLeft / Mathf.Max(1f, round.VoteSeconds));
        }

        private void BuildOptions(PlayerIdentity me)
        {
            built = true;
            foreach (Button option in options) Destroy(option.gameObject);
            options.Clear();

            var top = new Vector2(0.5f, 1f);
            float y = 0f;
            foreach (PlayerIdentity player in PlayerIdentity.AllSortedByNumber())
            {
                if (player == me) continue; // no self-votes
                int number = player.Number;
                Button button = UiFactory.Button(optionArea, UIText.VoteOption(number, player.Role), top, new Vector2(0f, y),
                    new Vector2(OptionWidth, OptionHeight), () => VoteManager.Instance.Vote(number), false);
                UiFactory.Dot(button.transform, "Colour", new Vector2(0f, 0.5f), new Vector2(34f, 0f), 26f,
                    PlayerIdentity.ColorFor(number));
                options.Add(button);
                y -= OptionHeight + OptionGap;
            }
            options.Add(UiFactory.Button(optionArea, UIText.NoTraitorOption, top, new Vector2(0f, y),
                new Vector2(OptionWidth, OptionHeight), () => VoteManager.Instance.Vote(VoteCounter.NoTraitorChoice), true));
        }
    }
}
