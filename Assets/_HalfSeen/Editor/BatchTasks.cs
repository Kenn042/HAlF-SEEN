using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HalfSeen.Editor
{
    /// <summary>Entry points for running checks from the command line (-executeMethod).</summary>
    public static class BatchTasks
    {
        private const string GameScene = "Assets/_HalfSeen/Scenes/Game.unity";

        public static void CheckVault()
        {
            EditorSceneManager.OpenScene(GameScene);
            VaultPathCheck.Run();
        }

        public static void ValidateLaserPaths()
        {
            EditorSceneManager.OpenScene(GameScene);
            Art.LaserPathValidator.Run();
        }

        /// <summary>Saves a top-down picture of Vault 01 to Docs/vault01_top.png.</summary>
        public static void SnapshotVault()
        {
            EditorSceneManager.OpenScene(GameScene);
            var camera = new GameObject("SnapshotCamera").AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 33f;
            camera.transform.SetPositionAndRotation(new Vector3(0f, 40f, 23f), Quaternion.Euler(90f, 0f, 0f));
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.1f, 0.1f, 0.12f);

            var target = new RenderTexture(1100, 2048, 24);
            camera.targetTexture = target;
            camera.Render();

            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes("Docs/vault01_top.png", image.EncodeToPNG());
            Object.DestroyImmediate(camera.gameObject);
            Debug.Log("[HALF-SEEN] Saved Docs/vault01_top.png");
        }
    }
}
