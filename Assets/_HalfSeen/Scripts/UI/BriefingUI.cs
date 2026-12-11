using HalfSeen.Core;
using HalfSeen.Player;
using HalfSeen.Round;
using TMPro;
using UnityEngine;

namespace HalfSeen.UI
{
    /// <summary>Full-screen briefing: your role, your goal and your controls, with a countdown.</summary>
    public class BriefingUI : MonoBehaviour
    {
        private RectTransform root;
        private TextMeshProUGUI roleName;
        private TextMeshProUGUI goal;
        private TextMeshProUGUI controls;
        private TextMeshProUGUI countdown;

        private void Start()
        {
            RectTransform canvas = UiFactory.CreateCanvas("BriefingCanvas");
            canvas.GetComponent<Canvas>().sortingOrder = 10;
            root = UiFactory.Panel(canvas, "Briefing", new Color(0f, 0f, 0f, 0.88f));
            var wide = new Vector2(1600f, 80f);

            UiFactory.Label(root, UIText.Briefing, 40f, new Vector2(0f, 330f), wide).color = UiFactory.Accent;
            UiFactory.Label(root, UIText.YourRole, 36f, new Vector2(0f, 230f), wide);
            roleName = UiFactory.Label(root, string.Empty, 140f, new Vector2(0f, 120f), new Vector2(1600f, 180f));
            roleName.fontStyle = FontStyles.Bold;
            goal = UiFactory.Label(root, string.Empty, 40f, new Vector2(0f, -20f), new Vector2(1500f, 120f));
            controls = UiFactory.Label(root, string.Empty, 30f, new Vector2(0f, -170f), new Vector2(1500f, 120f));
            controls.color = new Color(0.8f, 0.8f, 0.85f);
            countdown = UiFactory.Label(root, string.Empty, 44f, new Vector2(0f, -340f), wide);
            countdown.color = UiFactory.Accent;
        }

        private void Update()
        {
            PlayerIdentity me = PlayerIdentity.Local;
            RoundManager round = RoundManager.Instance;
            bool show = me != null && round != null && round.Phase == RoundPhase.Briefing;
            root.gameObject.SetActive(show);
            if (!show) return;

            roleName.text = UIText.RoleName(me.Role);
            roleName.color = UiFactory.RoleColor(me.Role);
            goal.text = UIText.RoleGoal(me.Role);
            controls.text = UIText.RoleControls(me.Role);
            countdown.text = UIText.StartsIn(round.SecondsLeft);
        }
    }
}
