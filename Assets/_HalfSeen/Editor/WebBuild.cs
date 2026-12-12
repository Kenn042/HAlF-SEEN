using System;
using System.Linq;
using FishNet.Managing;
using FishNet.Managing.Server;
using FishNet.Managing.Transporting;
using FishNet.Transporting;
using HalfSeen.Net;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.SceneManagement;

namespace HalfSeen.Editor
{
    public sealed class WebBuild : IProcessSceneWithReport
    {
        private const string TransportType = "FishNet.Transporting.Bayou.Bayou, Bayou";
        public int callbackOrder => 0;

        [MenuItem("Tools/HALF-SEEN/Build Web Client", priority = 42)]
        public static void BuildClient()
        {
            RequireTransport();
            bool fallback = PlayerSettings.WebGL.decompressionFallback;
            try
            {
                PlayerSettings.WebGL.decompressionFallback = true;
                Build(BuildTarget.WebGL, "Builds/HALF-SEEN-Web");
            }
            finally
            {
                PlayerSettings.WebGL.decompressionFallback = fallback;
            }
        }

        [MenuItem("Tools/HALF-SEEN/Build Linux Web Server", priority = 43)]
        public static void BuildServer() =>
            Build(BuildTarget.StandaloneLinux64, "Builds/HALF-SEEN-Server/HALF-SEEN-Server.x86_64",
                (int)StandaloneBuildSubtarget.Server);

        private static void Build(BuildTarget target, string output, int subtarget = 0)
        {
            RequireTransport();
            if (EditorUserBuildSettings.activeBuildTarget != target)
                throw new BuildFailedException($"[HALF-SEEN] Switch the active build platform to {target} before building.");

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = output,
                target = target,
                subtarget = subtarget
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"[HALF-SEEN] Build ended with {report.summary.result}.");
        }

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null || scene.name != LanLobby.TitleScene) return;
            bool server = report.summary.platform == BuildTarget.StandaloneLinux64 &&
                report.summary.GetSubtarget<StandaloneBuildSubtarget>() == StandaloneBuildSubtarget.Server;
            if (report.summary.platform != BuildTarget.WebGL && !server) return;

            Type transportType = RequireTransport();
            NetworkManager network = scene.GetRootGameObjects().Select(root => root.GetComponent<NetworkManager>())
                .FirstOrDefault(manager => manager != null);
            if (network == null)
                throw new BuildFailedException("[HALF-SEEN] Title is missing its NetworkManager.");

            var manager = network.GetComponent<TransportManager>();
            if (manager == null)
                throw new BuildFailedException("[HALF-SEEN] Title is missing its TransportManager.");

            Transport previous = manager.Transport;
            var transport = (Transport)network.gameObject.AddComponent(transportType);
            manager.Transport = transport;
            if (previous != null) UnityEngine.Object.DestroyImmediate(previous);

            if (server)
            {
                transport.SetPort(7770);
                var serverManager = network.GetComponent<ServerManager>();
                if (serverManager == null) serverManager = network.gameObject.AddComponent<ServerManager>();
                serverManager.SetStartOnHeadless(false);
            }
        }

        private static Type RequireTransport() =>
            Type.GetType(TransportType) ?? throw new BuildFailedException(
                "[HALF-SEEN] Import Bayou 4.1.5 before creating a Web client or server. See Docs/WEB_BUILD.md.");
    }
}
