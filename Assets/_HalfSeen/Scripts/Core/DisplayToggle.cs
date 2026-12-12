using UnityEngine;
using UnityEngine.InputSystem;

namespace HalfSeen.Core
{
    /// <summary>F11 switches between a 1920x1080 window and borderless fullscreen.</summary>
    public class DisplayToggle : MonoBehaviour
    {
        private const int WindowWidth = 1920;
        private const int WindowHeight = 1080;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var go = new GameObject("DisplayToggle");
            DontDestroyOnLoad(go);
            go.AddComponent<DisplayToggle>();
        }

        private void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.f11Key.wasPressedThisFrame) return;
            if (Screen.fullScreenMode == FullScreenMode.Windowed)
            {
                Resolution native = Screen.currentResolution;
                Screen.SetResolution(native.width, native.height, FullScreenMode.FullScreenWindow);
            }
            else
            {
                Screen.SetResolution(WindowWidth, WindowHeight, FullScreenMode.Windowed);
            }
            Debug.Log("[HALF-SEEN] Display mode toggled");
        }
    }
}
