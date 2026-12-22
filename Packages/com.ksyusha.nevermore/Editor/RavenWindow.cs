using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace Nevermore
{
    internal sealed class RavenWindow : EditorWindow
    {
        const string Repo = "https://d4rkc0d3r.github.io/vpm-repos/main.json";
        const string Descriptor = "VRC.SDK3.Avatars.Components.VRCAvatarDescriptor";
        static Type ComponentType(string name) =>
            TypeCache.GetTypesDerivedFrom<MonoBehaviour>().FirstOrDefault(t => t.FullName == name);

        Type avatarType, optimizerType;
        [SerializeField] GameObject avatar;
        Vector2 scroll;
        string status = "", report = "";
        static bool testing;
        readonly List<(GameObject obj, string label)> issues = new List<(GameObject, string)>();
        Component[] optimizers = Array.Empty<Component>();

        [MenuItem("Nevermore/SDK — Raven", false, 41)]
        internal static void Open()
        {
            var window = GetWindow<RavenWindow>("Nevermore SDK");
            window.minSize = new Vector2(345, 325);
            window.Pick(Selection.activeGameObject);
            window.Show();
        }

        void OnEnable()
        {
            avatarType = ComponentType(Descriptor);
            optimizerType = ComponentType("d4rkAvatarOptimizer");
            Store.Changed += Repaint;
            Undo.undoRedoPerformed += Refresh;
            EditorApplication.hierarchyChanged += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            Store.Changed -= Repaint;
            Undo.undoRedoPerformed -= Refresh;
            EditorApplication.hierarchyChanged -= Refresh;
        }

        GameObject Root(GameObject obj)
        {
            if (!obj || avatarType == null || EditorUtility.IsPersistent(obj) ||
                !obj.scene.IsValid() || !obj.scene.isLoaded ||
                UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(obj.scene)) return null;
            for (var t = obj.transform; t; t = t.parent)
                if (t.GetComponent(avatarType)) return t.gameObject;
            return null;
        }

        void Pick(GameObject obj)
        {
            avatar = Root(obj);
            status = obj && !avatar ? "Select a scene avatar or one of its children." : "";
            Refresh();
        }

        void Refresh()
        {
            report = "";
            issues.Clear();
            optimizers = avatar && optimizerType != null
                ? avatar.GetComponentsInChildren(optimizerType, true) : Array.Empty<Component>();
            Repaint();
        }

        static void Locate(GameObject go)
        {
            Selection.activeGameObject = go;
            EditorGUIUtility.PingObject(go);
        }

        // Host the controls inside the themed root so the root always paints first.
        public void CreateGUI()
        {
            var root = rootVisualElement;
            root.Clear();
            var controls = new UnityEngine.UIElements.IMGUIContainer(DrawRaven)
            {
                name = "nevermore-raven-controls"
            };
            controls.style.flexGrow = 1;
            controls.style.flexShrink = 1;
            controls.style.minHeight = 0;
            root.Add(controls);
        }

        void DrawRaven()
        {
            var style = Workspace.For("VRChat SDK");
            var header = GUILayoutUtility.GetRect(1, 62, GUILayout.ExpandWidth(true));
            var themed = Store.Data.enabled && style != null && style.enabled;
            EditorGUI.DrawRect(header, themed ? style.ColorOf(style.header, Color.black) : Color.black);
            var title = new GUIStyle(EditorStyles.boldLabel) { fontSize = 17 };
            title.normal.textColor = themed ? style.ColorOf(style.accent, Color.white) : Color.white;
            GUI.Label(new Rect(14, 7, header.width-18, 25), "Nevermore SDK   /   Raven", title);
            title.fontSize = 12;
            title.normal.textColor = themed ? style.ColorOf(style.text, Color.white) : Color.white;
            GUI.Label(new Rect(14, 32, header.width-18, 22), "Made by Ksyusha (Ксюша)", title);

            using (var view = new EditorGUILayout.ScrollViewScope(scroll))
            {
                scroll = view.scrollPosition;
                GUILayout.Space(6);
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("VRChat SDK panel") &&
                        !EditorApplication.ExecuteMenuItem("VRChat SDK/Show Control Panel"))
                        status = "Open the control panel from VRChat SDK or check the SDK installation.";
                    if (GUILayout.Button("Creator Tools")) MidnightTools.Open();
                }
                EditorGUILayout.LabelField("Build target", EditorUserBuildSettings.activeBuildTarget.ToString());
                if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status, MessageType.Info);
                if (avatarType == null)
                {
                    EditorGUILayout.HelpBox("Avatar tools require VRChat SDK – Avatars. For worlds, use the SDK panel above.", MessageType.Info);
                    return;
                }

                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUI.BeginChangeCheck();
                    var next = (GameObject)EditorGUILayout.ObjectField(avatar, typeof(GameObject), true);
                    if (EditorGUI.EndChangeCheck()) Pick(next);
                    if (GUILayout.Button("Use selection", GUILayout.Width(108))) Pick(Selection.activeGameObject);
                }
                if (!avatar || Root(avatar) != avatar)
                {
                    EditorGUILayout.HelpBox("Drag a scene avatar here. Selecting parts during review keeps the avatar pinned.", MessageType.Info);
                    if (optimizerType == null) InstallHelp();
                    return;
                }

                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    GUILayout.Label("d4rkAvatarOptimizer  ·  by d4rkpl4y3r", EditorStyles.boldLabel);
                    if (optimizerType == null) InstallHelp();
                    else
                    {
                        if (optimizers.Length > 1)
                            EditorGUILayout.HelpBox("Multiple optimizers found. Review before building.", MessageType.Warning);
                        foreach (var component in optimizers)
                            if (component && GUILayout.Button("Inspect settings on " + component.name))
                                Locate(component.gameObject);
                        if (optimizers.Length == 0)
                        {
                            using (new EditorGUI.DisabledScope(testing || EditorApplication.isPlayingOrWillChangePlaymode))
                                if (GUILayout.Button("Add optimizer to avatar")) Attach();
                        }
                        EditorGUILayout.LabelField("Review Apply On Upload in the component Inspector before publishing.", EditorStyles.wordWrappedLabel);
                    }
                }
                if (GUILayout.Button("Scan avatar including inactive objects", GUILayout.Height(28))) Scan();
                if (report.Length > 0) EditorGUILayout.HelpBox(report, MessageType.Info);
                foreach (var issue in issues)
                    if (issue.obj && GUILayout.Button(issue.label + "  /  " + issue.obj.name)) Locate(issue.obj);

                using (new EditorGUI.DisabledScope(testing || EditorApplication.isPlayingOrWillChangePlaymode ||
                    !avatar.activeInHierarchy || Application.platform != RuntimePlatform.WindowsEditor ||
                    EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64))
                    if (GUILayout.Button(testing ? "Testing…" : "Build & Test locally (Windows PC)")) TestAvatar();
                EditorGUILayout.LabelField("Use the official SDK panel for validation and upload. Confirm the avatar and platform there.", EditorStyles.wordWrappedLabel);
            }
        }

        void InstallHelp()
        {
            EditorGUILayout.HelpBox("Optional component unavailable. Add the repository in VCC or ALCOM, then install d4rkAvatarOptimizer in this project. Check Console if already installed.", MessageType.Info);
            if (GUILayout.Button("Copy d4rk repository URL"))
            {
                EditorGUIUtility.systemCopyBuffer = Repo;
                status = "Copied " + Repo;
            }
            if (GUILayout.Button("Optimizer documentation"))
                Application.OpenURL("https://github.com/d4rkc0d3r/d4rkAvatarOptimizer");
        }

        void Attach()
        {
            Refresh();
            if (optimizers.Length != 0 || Root(avatar) != avatar || !avatar) return;
            if (!EditorUtility.DisplayDialog("Add d4rkAvatarOptimizer?", "Add to " + avatar.name +
                "? Default settings can change the uploaded build. You can undo this component addition.", "Add", "Cancel")) return;
            var added = Undo.AddComponent(avatar, optimizerType);
            Refresh();
            if (added) Locate(avatar);
            status = added ? "Component added. Review its settings in the Inspector." : "Could not add component. Check Console.";
        }

        void Scan()
        {
            Refresh();
            int slots = 0, skinned = 0, bones = 0, contacts = 0;
            long triangles = 0;
            var materials = new HashSet<Material>();
            foreach (var t in avatar.GetComponentsInChildren<Transform>(true))
            {
                var go = t.gameObject;
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go) > 0)
                    issues.Add((go, "Missing script"));
                foreach (var c in go.GetComponents<MonoBehaviour>())
                {
                    if (!c) continue;
                    var name = c.GetType().Name;
                    if (name == "VRCPhysBone") bones++;
                    if (name == "VRCContactSender" || name == "VRCContactReceiver") contacts++;
                }
                foreach (var renderer in go.GetComponents<Renderer>())
                {
                    Mesh mesh = null;
                    if (renderer is SkinnedMeshRenderer skin) { skinned++; mesh = skin.sharedMesh; }
                    else if (renderer is MeshRenderer) mesh = go.GetComponent<MeshFilter>()?.sharedMesh;
                    else continue;
                    if (!mesh) issues.Add((go, "Missing mesh"));
                    else for (int i = 0; i < mesh.subMeshCount; i++)
                        if (mesh.GetTopology(i) == MeshTopology.Triangles) triangles += mesh.GetIndexCount(i) / 3;
                    foreach (var mat in renderer.sharedMaterials)
                    {
                        slots++;
                        if (!mat) { issues.Add((go, "Empty material slot")); continue; }
                        materials.Add(mat);
                        if (!mat.shader || mat.shader.name == "Hidden/InternalErrorShader")
                            issues.Add((go, "Missing shader"));
                        else if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android &&
                            !mat.shader.name.StartsWith("VRChat/Mobile/", StringComparison.Ordinal))
                            issues.Add((go, "Review Android shader · " + mat.name));
                    }
                }
            }
            report = $"Source meshes · {triangles:N0} triangles · {skinned} skinned renderers\n" +
                $"{slots} slots · {materials.Count} materials · {bones} PhysBones · {contacts} contacts\n" +
                $"{issues.Count} review items. Snapshot before optimization. Rescan after edits. SDK checks determine compatibility.";
        }

        // Resolve only the public SDK API so projects without the Avatars package can load Nevermore.
        async void TestAvatar()
        {
            if (testing) return;
            testing = true;
            var target = avatar;
            try
            {
                var panel = TypeCache.GetTypesDerivedFrom<EditorWindow>().FirstOrDefault(t => t.Name == "VRCSdkControlPanel");
                var get = panel?.GetMethods(BindingFlags.Static | BindingFlags.Public)
                    .FirstOrDefault(m => m.Name == "TryGetBuilder" && m.IsGenericMethodDefinition &&
                        m.GetGenericArguments().Length == 1 && m.GetParameters().Length == 1 && m.GetParameters()[0].IsOut);
                var api = AppDomain.CurrentDomain.GetAssemblies()
                    .Select(a => a.GetType("VRC.SDK3A.Editor.IVRCSdkAvatarBuilderApi")).FirstOrDefault(t => t != null);
                if (get == null || api == null) { status = "Use Build & Test in your installed SDK panel."; return; }
                var args = new object[] { null };
                if (!(bool)get.MakeGenericMethod(api).Invoke(null, args))
                {
                    status = "Open the SDK panel and sign in, then try again.";
                    return;
                }
                var build = api.GetMethods().FirstOrDefault(m => m.Name == "BuildAndTest" &&
                    typeof(Task).IsAssignableFrom(m.ReturnType) && m.GetParameters().Length > 0 &&
                    m.GetParameters()[0].ParameterType == typeof(GameObject) && m.GetParameters().Skip(1).All(p => p.IsOptional));
                if (build == null) { status = "Use Build & Test in your installed SDK panel."; return; }
                var inputs = build.GetParameters().Select(p => (object)Type.Missing).ToArray();
                inputs[0] = target;
                status = "Building " + target.name + " for local testing…";
                await (Task)build.Invoke(args[0], inputs);
                status = "Local test build completed.";
            }
            catch (Exception ex) { status = "Test failed · " + ex.GetBaseException().Message; }
            finally { testing = false; if (this) Repaint(); }
        }
    }
}
