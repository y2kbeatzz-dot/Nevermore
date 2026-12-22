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
            if (!publishing && !testing && (!window.avatar || window.Root(Selection.activeGameObject))) window.Pick(Selection.activeGameObject);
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
            ClearImage();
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

        Texture2D banner, preview;
        string titleText = "", details = "", imagePath = "", draftId;
        GameObject draftTarget;
        int page;
        bool rights;
        readonly bool[] warnings = new bool[5];
        static readonly string[] warningKeys = { "content_adult", "content_gore", "content_horror", "content_sex", "content_violence" };
        static readonly string[] warningNames = { "Adult language and themes", "Excessive gore", "Extreme horror", "Sexually suggestive", "Graphic violence" };
        static readonly string[] pages = { "Publish", "Checks", "Optimizer" };
        static bool publishing;
        float fraction;
        Color accent;
        string lastUpload = "";

        void Header()
        {
            var style = Workspace.For("VRChat SDK");
            var lavender = new Color(.82f,.69f,1f);
            accent = Store.Data.enabled && style != null && style.enabled ?
                Color.Lerp(style.ColorOf(style.accent, lavender), Color.white, .28f) : lavender;
            if (!banner) banner = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Packages/com.ksyusha.nevermore/Editor/RavenBanner.jpg");
            var rect = GUILayoutUtility.GetRect(1, Mathf.Clamp(position.width / 3f, 98, 180), GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(rect, new Color(.065f,.035f,.105f));
            if (banner) GUI.DrawTexture(rect, banner, ScaleMode.ScaleAndCrop);
            var ink = new GUIStyle(EditorStyles.boldLabel);
            var x = rect.x + 15;
            var y = rect.center.y - 37;
            ink.fontSize = 12;
            ink.normal.textColor = new Color(.87f,.76f,1f);
            GUI.Label(new Rect(x,y,180,17), "NEVERMORE   /   SDK", ink);
            ink.fontSize = 29;
            ink.normal.textColor = Color.white;
            GUI.Label(new Rect(x-1,y+13,170,39), "Raven", ink);
            ink.fontSize = 11;
            ink.normal.textColor = new Color(.94f,.89f,1f);
            GUI.Label(new Rect(x,y+54,205,17), "Made by Ksyusha (Ксюша)", ink);
            EditorGUI.DrawRect(new Rect(rect.x,rect.yMax-2,rect.width,2), accent);
        }

        void Tabs()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                for (int i = 0; i < pages.Length; i++)
                {
                    var r = GUILayoutUtility.GetRect(1, 32, GUILayout.ExpandWidth(true));
                    EditorGUI.DrawRect(r, i == page ? new Color(.23f,.15f,.32f) : new Color(.095f,.07f,.14f));
                    if (i == page) EditorGUI.DrawRect(new Rect(r.x,r.yMax-2,r.width,2), accent);
                    var label = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter };
                    label.normal.textColor = i == page ? accent : Color.white;
                    if (GUI.Button(r, pages[i], label)) { page = i; scroll = Vector2.zero; GUI.FocusControl(null); }
                }
            }
        }

        void ChooseAvatar()
        {
            var list = Resources.FindObjectsOfTypeAll(avatarType).OfType<Component>()
                .Where(c => c && Root(c.gameObject) == c.gameObject).OrderBy(c => c.name).ToArray();
            var menu = new GenericMenu();
            if (list.Length == 0) menu.AddDisabledItem(new GUIContent("No scene avatars"));
            int i = 0;
            foreach (var c in list)
            {
                var go = c.gameObject;
                var label = (++i) + "   " + go.name.Replace("/", "∕") + "   ·   " + go.scene.name;
                menu.AddItem(new GUIContent(label), go == avatar, () => { if (!publishing && !testing) Pick(go); });
            }
            menu.ShowAsContext();
        }

        void ClearImage()
        {
            if (preview) DestroyImmediate(preview);
            preview = null;
            imagePath = "";
        }

        void ChooseImage()
        {
            var path = EditorUtility.OpenFilePanelWithFilters("Avatar thumbnail", "", new[] { "Image", "png,jpg,jpeg" });
            if (string.IsNullOrEmpty(path)) return;
            Texture2D temp = null;
            try
            {
                if (new System.IO.FileInfo(path).Length > 16*1024*1024) throw new Exception("Choose an image under 16 MB.");
                temp = new Texture2D(2,2) { hideFlags = HideFlags.HideAndDontSave };
                if (!temp.LoadImage(System.IO.File.ReadAllBytes(path), true)) throw new Exception("Choose a PNG or JPEG.");
                ClearImage();
                preview = temp;
                imagePath = path;
                status = "";
                rights = false;
            }
            catch (Exception ex) { if (temp) DestroyImmediate(temp); status = ex.Message; }
        }

        void PublishPage()
        {
            string id;
            try { id = RavenPublisher.Blueprint(avatar); }
            catch (Exception ex) { EditorGUILayout.HelpBox(ex.Message, MessageType.Error); return; }
            if (draftTarget != avatar || draftId != id)
            {
                draftTarget = avatar;
                draftId = id;
                titleText = avatar.name;
                details = "";
                ClearImage();
                Array.Clear(warnings, 0, warnings.Length);
                rights = false;
            }
            bool create = id.Length == 0;
            var platform = EditorUserBuildSettings.activeBuildTarget;
            bool supported = platform == BuildTarget.Android || platform == BuildTarget.StandaloneWindows64 || platform == BuildTarget.iOS;
            string login;
            bool signedIn = false;
            try { RavenPublisher.Account(out login); signedIn = true; }
            catch (Exception e) { login = e.Message; }
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                GUILayout.Label(create ? "New avatar   /   Private" : "Update linked avatar", EditorStyles.boldLabel);
                GUILayout.Label("Account   ·   " + login, EditorStyles.wordWrappedLabel);
                if (!create)
                {
                    EditorGUILayout.SelectableLabel(id, EditorStyles.miniLabel, GUILayout.Height(19));
                    if (GUILayout.Button("Copy blueprint ID")) EditorGUIUtility.systemCopyBuffer = id;
                    EditorGUILayout.HelpBox("Keeps the existing name, description, visibility, tags and thumbnail. Check them in the SDK before uploading changes.", MessageType.Info);
                }
                else
                {
                    EditorGUILayout.LabelField("Avatar name");
                    titleText = EditorGUILayout.TextField(titleText);
                    EditorGUILayout.LabelField("Description");
                    details = EditorGUILayout.TextArea(details, GUILayout.MinHeight(45));
                    if (preview)
                    {
                        var r = GUILayoutUtility.GetRect(1,125,GUILayout.ExpandWidth(true));
                        EditorGUI.DrawRect(r, new Color(.04f,.03f,.07f));
                        GUI.DrawTexture(r, preview, ScaleMode.ScaleToFit);
                        GUILayout.Label($"{preview.width} × {preview.height}   ·   {System.IO.Path.GetFileName(imagePath)}", EditorStyles.miniLabel);
                    }
                    if (GUILayout.Button(preview ? "Change thumbnail" : "Choose thumbnail   ·   PNG or JPEG", GUILayout.Height(26))) ChooseImage();
                    GUILayout.Space(5);
                    GUILayout.Label("Content warnings", EditorStyles.boldLabel);
                    for (int i = 0; i < warnings.Length; i++)
                        warnings[i] = EditorGUILayout.ToggleLeft(warningNames[i], warnings[i]);
                }
            }
            if (!supported) EditorGUILayout.HelpBox("Switch Unity to Android, Windows x64 or iOS in Build Settings.", MessageType.Warning);
            if (!avatar.activeInHierarchy) EditorGUILayout.HelpBox("Enable this avatar before building.", MessageType.Warning);
            if (create && (!preview || string.IsNullOrWhiteSpace(titleText)))
                EditorGUILayout.HelpBox("Add a name and thumbnail to continue.", MessageType.Info);
            rights = EditorGUILayout.ToggleLeft("I have upload rights and reviewed the warnings.", rights);
            using (new EditorGUI.DisabledScope(!rights || !signedIn || !supported || !avatar.activeInHierarchy ||
                EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                (create && (!preview || string.IsNullOrWhiteSpace(titleText)))))
            {
                var old = GUI.backgroundColor;
                GUI.backgroundColor = accent;
                bool send = GUILayout.Button(create ? "Review & upload private avatar" : "Review & update avatar", GUILayout.Height(36));
                GUI.backgroundColor = old;
                if (send)
                {
                    GUI.FocusControl(null);
                    var requested = avatar;
                    var requestedId = id;
                    EditorApplication.delayCall += () =>
                    {
                        if (this && avatar == requested && draftId == requestedId &&
                            platform == EditorUserBuildSettings.activeBuildTarget) Upload();
                    };
                }
            }
            GUILayout.Label("Keep the VRChat SDK panel open. Raven asks for confirmation before uploading.", EditorStyles.wordWrappedMiniLabel);
        }

        async void Upload()
        {
            if (!this || publishing || testing || !rights || !avatar || avatar != draftTarget ||
                Root(avatar) != avatar || !avatar.activeInHierarchy || EditorApplication.isPlayingOrWillChangePlaymode) return;
            var target = avatar;
            var platform = EditorUserBuildSettings.activeBuildTarget;
            if (platform != BuildTarget.Android && platform != BuildTarget.StandaloneWindows64 && platform != BuildTarget.iOS) return;
            var id = draftId;
            var creating = string.IsNullOrEmpty(id);
            var path = creating ? imagePath : null;
            publishing = true;
            fraction = 0;
            rights = false;
            status = "Checking account and blueprint…";
            try
            {
                var account = RavenPublisher.Account(out var display);
                if (RavenPublisher.Blueprint(target) != id) throw new Exception("Blueprint changed. Review the target again.");
                object data;
                if (creating)
                {
                    if (!preview || !System.IO.File.Exists(path) || string.IsNullOrWhiteSpace(titleText))
                        throw new Exception("Check the name and thumbnail.");
                    data = RavenPublisher.Draft(titleText.Trim(), details, warningKeys.Where((key,i) => warnings[i]).ToList());
                }
                else data = await RavenPublisher.Existing(id, account, System.Threading.CancellationToken.None);
                if (!this || !target || avatar != target) return;
                if (platform != EditorUserBuildSettings.activeBuildTarget || account != RavenPublisher.Account(out _))
                    throw new Exception("Platform or account changed. Review again.");
                var summary = RavenPublisher.Summary(data);
                var message = display + "  /  " + platform + "\nScene object: " + target.name + "\n" + summary +
                    (creating ? "\nNew private avatar\nThumbnail: " + System.IO.Path.GetFileName(path) :
                    "\nReplace this platform build for\n" + id + "\nListing details will be retained.");
                if (!EditorUtility.DisplayDialog("Confirm VRChat upload", message, creating ? "Build & upload" : "Build & replace", "Cancel"))
                { status = "Upload canceled."; return; }
                if (!target || avatar != target || !target.activeInHierarchy || Root(target) != target ||
                    EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                    platform != EditorUserBuildSettings.activeBuildTarget || RavenPublisher.Blueprint(target) != id ||
                    account != RavenPublisher.Account(out _))
                    throw new Exception("Account, scene or target changed. Review again.");
                status = "SDK validation and build…";
                Repaint();
                await RavenPublisher.Send(target, data, path, System.Threading.CancellationToken.None, (sender, update) =>
                {
                    fraction = Mathf.Clamp01(update.Item2 > 1 ? update.Item2 / 100f : update.Item2);
                    status = update.Item1 ?? "Uploading…";
                    if (this) Repaint();
                });
                lastUpload = DateTime.Now.ToShortTimeString() + "   ·   " + summary + "   ·   " + platform;
                status = "SDK upload completed. Save the scene to retain the blueprint ID.";
            }
            catch (Exception e)
            {
                status = "Upload not confirmed. " + e.GetBaseException().Message + " Check the SDK panel before retrying.";
            }
            finally { publishing = false; if (this) Repaint(); }
        }

        void DrawRaven()
        {
            Header();
            Tabs();
            if (publishing) EditorGUI.ProgressBar(GUILayoutUtility.GetRect(1, 19, GUILayout.ExpandWidth(true)), fraction, status);
            else if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status, MessageType.Info);
            using (new EditorGUI.DisabledScope(publishing || testing))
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
                if (lastUpload.Length > 0) GUILayout.Label("Last upload   " + lastUpload, EditorStyles.wordWrappedMiniLabel);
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
                    if (GUILayout.Button("Scene ▾", GUILayout.Width(66))) ChooseAvatar();
                    if (GUILayout.Button("Selection", GUILayout.Width(75))) Pick(Selection.activeGameObject);
                }
                if (!avatar || Root(avatar) != avatar)
                {
                    EditorGUILayout.HelpBox("Drag a scene avatar here. Selecting parts during review keeps the avatar pinned.", MessageType.Info);
                    if (optimizerType == null) InstallHelp();
                    return;
                }

                if (page == 0) { PublishPage(); return; }
                if (page == 2)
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
                if (page == 2) return;
                if (GUILayout.Button("Scan avatar including inactive objects", GUILayout.Height(28))) Scan();
                if (report.Length > 0) EditorGUILayout.HelpBox(report, MessageType.Info);
                foreach (var issue in issues)
                    if (issue.obj && GUILayout.Button(issue.label + "  /  " + issue.obj.name)) Locate(issue.obj);

                using (new EditorGUI.DisabledScope(testing || EditorApplication.isPlayingOrWillChangePlaymode ||
                    !avatar.activeInHierarchy || Application.platform != RuntimePlatform.WindowsEditor ||
                    EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64))
                    if (GUILayout.Button(testing ? "Testing…" : "Build & Test locally (Windows PC)")) TestAvatar();
                EditorGUILayout.LabelField("Local testing requires Windows. Open Publish to review the active platform and upload through the SDK.", EditorStyles.wordWrappedLabel);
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
            if (testing || publishing) return;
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
