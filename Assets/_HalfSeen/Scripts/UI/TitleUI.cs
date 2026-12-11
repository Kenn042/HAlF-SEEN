using HalfSeen.Core;
using HalfSeen.Net;
using TMPro;
using UnityEngine;

namespace HalfSeen.UI
{
    /// <summary>Title screen: host, join or quit.</summary>
    public class TitleUI : MonoBehaviour
    {
        private const string LastIpKey = "HalfSeen.LastIp";
        private static readonly Vector2 ButtonSize = new Vector2(420f, 80f);

        private RectTransform panel;
        private TMP_InputField ipField;
        private TextMeshProUGUI status;

        private void Start()
        {
            RectTransform canvas = UiFactory.CreateCanvas("TitleCanvas");
            UiFactory.Panel(canvas, "Background", UiFactory.Background);
            panel = UiFactory.Panel(canvas, "Title", Color.clear);

            UiFactory.Label(panel, UIText.GameTitle, 130f, new Vector2(0f, 330f), new Vector2(1600f, 170f));
            UiFactory.Label(panel, UIText.Pitch, 40f, new Vector2(0f, 220f), new Vector2(1600f, 60f)).color = UiFactory.Accent;

            UiFactory.Button(panel, UIText.Host, new Vector2(0f, 90f), ButtonSize, () => LanLobby.Instance.Host());
            ipField = UiFactory.Input(panel, UIText.IpPlaceholder, new Vector2(0f, -30f), ButtonSize);
            ipField.text = PlayerPrefs.GetString(LastIpKey, string.Empty);
            UiFactory.Button(panel, UIText.Join, new Vector2(0f, -130f), ButtonSize, JoinClicked);
            UiFactory.Button(panel, UIText.Quit, new Vector2(0f, -250f), ButtonSize, Application.Quit);

            UiFactory.Label(panel, UIText.YourIp(LocalAddress.Describe()), 30f, new Vector2(0f, -360f), new Vector2(1600f, 50f));
            status = UiFactory.Label(panel, string.Empty, 32f, new Vector2(0f, -430f), new Vector2(1600f, 60f));
            status.color = UiFactory.Accent;

            gameObject.AddComponent<LobbyUI>().Build(canvas);

            LanLobby.Instance.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (LanLobby.Instance != null) LanLobby.Instance.Changed -= Refresh;
        }

        private void JoinClicked()
        {
            PlayerPrefs.SetString(LastIpKey, ipField.text);
            LanLobby.Instance.Join(ipField.text);
        }

        private void Refresh()
        {
            panel.gameObject.SetActive(!LanLobby.Instance.InLobby);
            status.text = LanLobby.Instance.Status;
        }
    }
}
