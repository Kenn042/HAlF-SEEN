using FishNet.Object;
using HalfSeen.Cipher;
using HalfSeen.Core;
using TMPro;
using UnityEngine;

namespace HalfSeen.Editor
{
    /// <summary>Builds the Cipher UV wall, the code panel and the alarm lights in the open scene.</summary>
    public static class CipherBuilder
    {
        public const string WallName = "CipherWall";
        public const string PanelName = "CodePanel";

        // Vault 01 light positions for the alarm: antechamber and the north end of the laser hall.
        private static readonly Vector3[] AlarmLights =
        {
            new Vector3(-4f, 3f, 40f), new Vector3(4f, 3f, 40f), new Vector3(0f, 3f, 33f)
        };

        public static void Build(BalanceConfig config)
        {
            foreach (string old in new[] { WallName, PanelName })
            {
                GameObject found = GameObject.Find(old);
                if (found != null) Object.DestroyImmediate(found);
            }
            BuildWall();
            BuildPanel(config);
        }

        private static void BuildWall()
        {
            Transform slot = GameObject.Find("CipherWallSlot")?.transform;
            if (slot == null)
            {
                Debug.LogError("[HALF-SEEN] CipherWallSlot not found. Build Vault 01 first.");
                return;
            }
            var wall = new GameObject(WallName);
            wall.transform.position = slot.position;

            // Blank plate everyone sees; only CIPHER sees the glowing digits on it.
            GameObject plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.name = "Plate";
            Object.DestroyImmediate(plate.GetComponent<Collider>());
            plate.transform.SetParent(wall.transform, false);
            plate.transform.localPosition = new Vector3(0f, 0f, 0.04f);
            plate.transform.localScale = new Vector3(2.4f, 1f, 0.04f);
            plate.GetComponent<Renderer>().sharedMaterial = Materials.Get("CipherPlate", new Color(0.18f, 0.18f, 0.22f));
            plate.layer = GameLayers.Environment;

            TextMeshPro text = Text(wall.transform, "UvText", new Vector3(0f, 0f, 0f), 7f,
                new Color(0.75f, 0.35f, 1f), GameLayers.CipherUV);
            text.text = string.Empty;

            wall.AddComponent<NetworkObject>();
            var cipher = wall.AddComponent<CipherWall>();
            NetworkSceneBuilder.Set(cipher, "uvText", text);
        }

        private static void BuildPanel(BalanceConfig config)
        {
            Transform slot = GameObject.Find("CodePanelSlot")?.transform;
            Transform door = GameObject.Find("VaultDoor")?.transform;
            if (slot == null || door == null)
            {
                Debug.LogError("[HALF-SEEN] CodePanelSlot or VaultDoor not found. Build Vault 01 first.");
                return;
            }
            var panel = new GameObject(PanelName);
            panel.transform.position = slot.position;

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Keypad";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(panel.transform, false);
            body.transform.localPosition = new Vector3(0f, 0f, 0.05f);
            body.transform.localScale = new Vector3(0.5f, 0.7f, 0.08f);
            body.GetComponent<Renderer>().sharedMaterial = Materials.Get("Keypad", new Color(0.1f, 0.1f, 0.12f));
            body.layer = GameLayers.Environment;

            TextMeshPro display = Text(panel.transform, "Display", new Vector3(0f, 0.15f, 0f), 0.9f, new Color(0.3f, 1f, 0.5f), 0);
            TextMeshPro log = Text(panel.transform, "Log", new Vector3(0f, 0.6f, 0f), 0.6f, new Color(1f, 0.9f, 0.6f), 0);
            log.rectTransform.sizeDelta = new Vector2(3f, 0.3f);
            display.rectTransform.sizeDelta = new Vector2(0.45f, 0.2f);

            var alarmRoot = new GameObject("Alarm");
            alarmRoot.transform.SetParent(panel.transform, false);
            var audio = alarmRoot.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f; // heard everywhere in the vault
            var lights = new Light[AlarmLights.Length];
            for (int i = 0; i < AlarmLights.Length; i++)
            {
                lights[i] = new GameObject("AlarmLight").AddComponent<Light>();
                lights[i].transform.SetParent(alarmRoot.transform, false);
                lights[i].transform.position = AlarmLights[i];
                lights[i].type = LightType.Point;
                lights[i].color = new Color(1f, 0.1f, 0.05f);
                lights[i].range = 14f;
                lights[i].enabled = false;
            }
            var alarm = alarmRoot.AddComponent<AlarmFx>();
            var serializedAlarm = new UnityEditor.SerializedObject(alarm);
            UnityEditor.SerializedProperty list = serializedAlarm.FindProperty("lights");
            list.arraySize = lights.Length;
            for (int i = 0; i < lights.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = lights[i];
            serializedAlarm.ApplyModifiedPropertiesWithoutUndo();

            panel.AddComponent<NetworkObject>();
            var code = panel.AddComponent<CodePanel>();
            NetworkSceneBuilder.Set(code, "config", config);
            NetworkSceneBuilder.Set(code, "display", display);
            NetworkSceneBuilder.Set(code, "logText", log);
            NetworkSceneBuilder.Set(code, "door", door);
            NetworkSceneBuilder.Set(code, "alarm", alarm);
        }

        /// <summary>World-space text readable by someone facing +Z (the slots face the room at -Z).</summary>
        private static TextMeshPro Text(Transform parent, string name, Vector3 localPosition, float size, Color color, int layer)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.rotation = Quaternion.identity;
            var text = go.AddComponent<TextMeshPro>();
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.rectTransform.sizeDelta = new Vector2(2.4f, 1f);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }
    }
}
