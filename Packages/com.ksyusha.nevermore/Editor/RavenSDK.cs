using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace Nevermore
{
    /// <summary>Raven's editor-only API. Call from Unity's main thread.</summary>
    public static class RavenSDK
    {
        public enum State { Missing, SignedOut, PanelClosed, Incompatible, Ready }

        public readonly struct Connection
        {
            public readonly State Status;
            public readonly string DisplayName, Detail;
            internal readonly string AccountId;
            public bool Ready => Status == State.Ready;
            internal Connection(State state, string message, string display = "", string id = "")
            {
                Status = state;
                Detail = message;
                DisplayName = display;
                AccountId = id;
            }
        }

        internal const string Interface = "VRC.SDK3A.Editor.IVRCSdkAvatarBuilderApi";
        static readonly Type api = RavenPublisher.Find(Interface);
        static readonly Type descriptor = RavenPublisher.Find("VRC.SDK3.Avatars.Components.VRCAvatarDescriptor");
        static readonly Type panel = TypeCache.GetTypesDerivedFrom<EditorWindow>()
            .FirstOrDefault(t => t.Name == "VRCSdkControlPanel");
        static MethodInfo getBuilder;
        internal static readonly Type worldApi = RavenPublisher.Find("VRC.SDK3.Editor.IVRCSdkWorldBuilderApi");
        internal static readonly Type worldDescriptor = RavenPublisher.Find("VRC.SDK3.Components.VRCSceneDescriptor")
            ?? RavenPublisher.Find("VRC.SDKBase.VRC_SceneDescriptor");
        internal static bool WorldsOnly => worldApi != null && api == null;

        [MenuItem("Raven SDK/World Studio", false, 3)]
        public static void OpenWorld() => RavenWindow.ShowPage(3);

        [MenuItem("Raven SDK/Scene Content", false, 4)]
        public static void OpenContent() => RavenWindow.ShowPage(4);

        [MenuItem("Raven SDK/Avatar Studio", false, 1)]
        public static void Open() => RavenWindow.Open();

        [MenuItem("Raven SDK/Connect to VRChat", false, 2)]
        public static void Connect()
        {
            var window = EditorWindow.GetWindow<RavenWindow>("Raven SDK");
            window.Show();
            window.BeginConnect();
        }

        public static GameObject AvatarRoot(GameObject obj)
        {
            if (!obj || descriptor == null || EditorUtility.IsPersistent(obj) || !obj.scene.IsValid() ||
                !obj.scene.isLoaded || UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(obj.scene)) return null;
            for (var t = obj.transform; t; t = t.parent)
                if (t.GetComponent(descriptor)) return t.gameObject;
            return null;
        }

        internal static EditorWindow CurrentPanel() => panel == null ? null :
            Resources.FindObjectsOfTypeAll(panel).OfType<EditorWindow>().FirstOrDefault(w => w);

        internal static bool OpenPanel()
        {
            if (panel != null)
            {
                var existing = Resources.FindObjectsOfTypeAll(panel).OfType<EditorWindow>().FirstOrDefault(w => w);
                if (existing) { existing.Focus(); return true; }
            }
            return EditorApplication.ExecuteMenuItem("VRChat SDK/Show Control Panel");
        }

        static object TryBuilder(bool world = false)
        {
            var contract = world ? worldApi : api;
            if (contract == null || panel == null) return null;
            if (getBuilder == null)
            {
                var method = panel.GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .FirstOrDefault(m => m.Name == "TryGetBuilder" && m.IsGenericMethodDefinition &&
                        m.GetGenericArguments().Length == 1 && m.GetParameters().Length == 1 && m.GetParameters()[0].IsOut);
                if (method == null) throw new MissingMethodException("Update the VRChat SDK. TryGetBuilder is unavailable.");
                getBuilder = method;
            }
            var args = new object[1];
            return (bool)getBuilder.MakeGenericMethod(contract).Invoke(null, args) ? args[0] : null;
        }

        // Some SDK versions retain a registered builder after closing the panel.
        static bool BuilderAvailable(bool world)
        {
            try { return TryBuilder(world) != null; }
            catch (TargetInvocationException) when (!CurrentPanel()) { return false; }
        }

        internal static object Builder(bool world = false) => TryBuilder(world) ??
            throw new InvalidOperationException("Builder unavailable. Reconnect VRChat and retry.");

        public static Connection GetConnection() => ConnectionFor(WorldsOnly);

        internal static Connection ConnectionFor(bool world)
        {
            if (world && (worldApi == null || worldDescriptor == null))
                return new Connection(State.Missing, "Open a VRChat Worlds project with the Worlds SDK installed.");
            if (!world && (api == null || descriptor == null))
                return new Connection(State.Missing, "Install VRChat SDK – Avatars in this project using VCC or ALCOM.");
            if (panel == null) return new Connection(State.Incompatible, "VRChat SDK control panel unavailable. Check Console.");
            string name = "", id = "";
            try
            {
                try { id = RavenPublisher.Account(out name); }
                catch (InvalidOperationException e) { return new Connection(State.SignedOut, e.Message); }
                if (!BuilderAvailable(world))
                    return new Connection(State.PanelClosed, "Signed in. Raven starts the builder on demand.", name, id);
                if (!world && RavenPublisher.UploadMethod(api) == null)
                    return new Connection(State.Incompatible, "This SDK has no compatible avatar upload method. Update the Avatars package.", name, id);
                return new Connection(State.Ready, world ? "World builder connected" : "Avatar builder connected", name, id);
            }
            catch (Exception ex) { return new Connection(State.Incompatible, ex.GetBaseException().Message, name, id); }
        }

        public static bool SupportsTarget(BuildTarget target) =>
            target == BuildTarget.Android || target == BuildTarget.StandaloneWindows64 || target == BuildTarget.iOS;

        public static string CheckTarget(GameObject root)
        {
            if (!root || AvatarRoot(root) != root) return "Select a scene avatar root.";
            if (!root.activeInHierarchy) return "Enable the avatar before building.";
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || BuildPipeline.isBuildingPlayer)
                return "Wait for Edit Mode and compilation to finish.";
            if (!SupportsTarget(EditorUserBuildSettings.activeBuildTarget)) return "Switch to Android, Windows x64 or iOS.";
            if (root.GetComponentsInChildren(descriptor, true).Length != 1) return "Remove nested avatar descriptors before building.";
            try { RavenPublisher.Blueprint(root); }
            catch (Exception ex) { return ex.GetBaseException().Message; }
            return "";
        }

        internal static async Task<string> Build(GameObject target, bool test, EventHandler<string> progress)
        {
            var reason = CheckTarget(target);
            if (reason.Length != 0) throw new InvalidOperationException(reason);
            var builder = Builder();
            var types = new[] { api }.Concat(api.GetInterfaces()).ToArray();
            var method = types.SelectMany(t => t.GetMethods()).FirstOrDefault(m =>
            {
                var p = m.GetParameters();
                return m.Name == (test ? "BuildAndTest" : "Build") && typeof(Task).IsAssignableFrom(m.ReturnType) &&
                    p.Length > 0 && p[0].ParameterType == typeof(GameObject) &&
                    p.Skip(1).All(x => x.IsOptional || x.ParameterType == typeof(CancellationToken));
            });
            if (method == null) throw new MissingMethodException("This version of the SDK does not support this build action.");
            var inputs = method.GetParameters().Select(p => p.ParameterType == typeof(CancellationToken) ?
                (object)CancellationToken.None : Type.Missing).ToArray();
            inputs[0] = target;
            var evt = types.SelectMany(t => t.GetEvents()).FirstOrDefault(e =>
                e.Name == "OnSdkBuildProgress" && e.EventHandlerType == typeof(EventHandler<string>));
            evt?.AddEventHandler(builder, progress);
            try
            {
                var task = (Task)method.Invoke(builder, inputs);
                await task;
                return (task as Task<string>)?.Result;
            }
            finally { evt?.RemoveEventHandler(builder, progress); }
        }
    }
}
