using HalfSeen.Core;
using HalfSeen.Net;
using TMPro;
using UnityEngine.UI;
using UnityEngine;

namespace HalfSeen.UI
{
    /// <summary>Title screen: the pitch and the three roles on the left, host or join on the right.</summary>
    public class TitleUI : MonoBehaviour
    {
        private const string LastWebServerKey = "HalfSeen.WebServer";
        private const string LastIpKey = "HalfSeen.LastIp";
        private static readonly Vector2 Left = new Vector2(0f, 0.5f);
        private static readonly Vector2 Centre = new Vector2(0.5f, 0.5f);

        private RectTransform panel;
        private TMP_InputField ipField;
        private TextMeshProUGUI status;

        private void Start()
        {
            RectTransform canvas = UiFactory.CreateCanvas(this, "TitleCanvas");
            // Over the 3D bank hall fly-through when the scene has one, otherwise the flat gradient.
            if (FindAnyObjectByType<HalfSeen.Art.TitleFlythrough>() != null) UiFactory.Scrim(canvas);
            else UiFactory.GradientBackground(canvas);
            panel = UiFactory.Panel(canvas, "Title", Color.clear);
            BuildPitch();
            BuildPlayCard();

            gameObject.AddComponent<LobbyUI>().Build(canvas);
            LanLobby.Instance.Changed += Refresh;
            Refresh();
        }

        private void BuildPitch()
        {
            const float x = 160f;
            TextMeshProUGUI title = UiFactory.Label(panel, UIText.GameTitle, UiFactory.TitleSize, Left, new Vector2(x, 210f),
                new Vector2(1000f, 180f), UiFactory.Text, TextAlignmentOptions.MidlineLeft);
            title.fontStyle = FontStyles.Bold;
            title.characterSpacing = 4f;
            UiFactory.Rect(panel, "Underline", Left, new Vector2(x + 4f, 115f), new Vector2(140f, 4f), UiFactory.Accent);
            UiFactory.Rect(panel, "Hairline", Left, new Vector2(x + 152f, 115f), new Vector2(520f, 1f), UiFactory.Line);
            TextMeshProUGUI pitch = UiFactory.Label(panel, UIText.Pitch, 40f, Left, new Vector2(x, 55f), new Vector2(1000f, 60f),
                UiFactory.Text, TextAlignmentOptions.MidlineLeft);
            pitch.fontStyle = FontStyles.Italic;

            RoleType[] roles = { RoleType.Prism, RoleType.Cipher, RoleType.Atlas };
            for (int i = 0; i < roles.Length; i++)
            {
                float y = -70f - i * 105f;
                Image chip = UiFactory.Card(panel, "Role " + roles[i], Left, new Vector2(x, y), new Vector2(660f, 86f), UiFactory.Surface);
                UiFactory.Rect(chip.transform, "Stripe", new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(8f, 86f),
                    UiFactory.RoleColor(roles[i]));
                TextMeshProUGUI name = UiFactory.Label(chip.transform, UIText.RoleName(roles[i]), 32f, Left, new Vector2(34f, 0f),
                    new Vector2(200f, 60f), UiFactory.RoleColor(roles[i]), TextAlignmentOptions.MidlineLeft);
                name.fontStyle = FontStyles.Bold;
                name.characterSpacing = 6f;
                UiFactory.Label(chip.transform, UIText.RoleTagline(roles[i]), 26f, Left, new Vector2(220f, 0f),
                    new Vector2(430f, 60f), UiFactory.Text, TextAlignmentOptions.MidlineLeft);
            }
        }

        private void BuildPlayCard()
        {
            var size = new Vector2(620f, 640f);
            Image card = UiFactory.Card(panel, "PlayCard", new Vector2(1f, 0.5f), new Vector2(-160f, 0f), size, UiFactory.Surface);
            Transform c = card.transform;
            var top = new Vector2(0.5f, 1f);
            var field = new Vector2(520f, 76f);

            UiFactory.Caption(c, UIText.Play, top, new Vector2(0f, -40f), new Vector2(520f, 40f));
            if (LanLobby.BrowserClient)
            {
                ipField = UiFactory.Input(c, UIText.WebAddressPlaceholder, top, new Vector2(0f, -190f), field);
                ipField.text = PlayerPrefs.GetString(LastWebServerKey, string.Empty);
                ipField.onSubmit.AddListener(_ => JoinClicked());
                UiFactory.Button(c, UIText.Join, top, new Vector2(0f, -300f), field, JoinClicked, true);
                status = BuildStatus();
                return;
            }

            UiFactory.Button(c, UIText.Host, top, new Vector2(0f, -100f), field, () =>
            {
                SoundFx.PlayAmbience();
                LanLobby.Instance.Host();
            }, true);

            UiFactory.Rect(c, "DividerL", top, new Vector2(-205f, -232f), new Vector2(110f, 2f), UiFactory.Line);
            UiFactory.Rect(c, "DividerR", top, new Vector2(205f, -232f), new Vector2(110f, 2f), UiFactory.Line);
            UiFactory.Caption(c, UIText.OrJoin, top, new Vector2(0f, -214f), new Vector2(300f, 36f)).textWrappingMode = TextWrappingModes.NoWrap;

            ipField = UiFactory.Input(c, UIText.IpPlaceholder, top, new Vector2(0f, -270f), field);
            ipField.text = PlayerPrefs.GetString(LastIpKey, string.Empty);
            ipField.onSubmit.AddListener(_ => JoinClicked());
            UiFactory.Button(c, UIText.Join, top, new Vector2(0f, -362f), field, JoinClicked, false);
            UiFactory.Button(c, UIText.Quit, top, new Vector2(0f, -470f), new Vector2(240f, 60f), Application.Quit, false);

            UiFactory.Label(c, UIText.YourIp(LocalAddress.Describe()), UiFactory.SmallSize, new Vector2(0.5f, 0f), new Vector2(0f, 30f),
                new Vector2(560f, 40f), UiFactory.TextMuted);
            status = BuildStatus();
        }

        private TextMeshProUGUI BuildStatus()
        {
            return UiFactory.Label(panel, string.Empty, UiFactory.BodySize, new Vector2(1f, 0.5f), new Vector2(-160f, -360f),
                new Vector2(620f, 60f), UiFactory.Accent);
        }

        private void OnDestroy()
        {
            if (LanLobby.Instance != null) LanLobby.Instance.Changed -= Refresh;
        }

        private void JoinClicked()
        {
            PlayerPrefs.SetString(LanLobby.BrowserClient ? LastWebServerKey : LastIpKey, ipField.text);
            SoundFx.PlayAmbience();
            LanLobby.Instance.Join(ipField.text);
        }

        private void Refresh()
        {
            panel.gameObject.SetActive(!LanLobby.Instance.InLobby);
            status.text = LanLobby.Instance.Status;
        }
    }
}
