using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Nevermore
{
    internal sealed partial class RavenWindow : EditorWindow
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

#if !RAVEN_STANDALONE
        [MenuItem("Nevermore/SDK — Raven", false, 41)]
#endif
        internal static void Open()
        {
            var window = GetWindow<RavenWindow>("Raven SDK");
            if (!publishing && !testing && !window.busy) window.page = RavenSDK.WorldsOnly ? 3 : 0;
            window.minSize = new Vector2(345, 325);
            if (!publishing && !testing && (!window.avatar || window.Root(Selection.activeGameObject))) window.Pick(Selection.activeGameObject);
            window.Show();
        }

        void OnEnable()
        {
            wantsMouseMove = true;
            EditorApplication.update += Poll;
            EditorApplication.delayCall += FirstProbe;
            LoadArt();
            avatarType = ComponentType(Descriptor);
            if (RavenSDK.WorldsOnly) page = 3;
            optimizerType = ComponentType("d4rkAvatarOptimizer");
#if !RAVEN_STANDALONE
            Store.Changed += Repaint;
#endif
            Undo.undoRedoPerformed += Refresh;
            EditorApplication.hierarchyChanged += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            EditorApplication.update -= Poll;
            EditorApplication.delayCall -= FirstProbe;
            connecting = false;
            if (!publishing && !testing) ReleasePanel();
            ClearImage();
            if (bannerOwned && banner) DestroyImmediate(banner);
            banner = null;
            bannerOwned = false;
            labels.Clear();
#if !RAVEN_STANDALONE
            Store.Changed -= Repaint;
#endif
            Undo.undoRedoPerformed -= Refresh;
            EditorApplication.hierarchyChanged -= Refresh;
        }

        void FirstProbe() { if (this) Probe(); }
        GameObject Root(GameObject obj) => RavenSDK.AvatarRoot(obj);

        void Pick(GameObject obj)
        {
            bundlePath = null;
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
        static readonly string[] pages = { "Publish", "Checks", "Optimize", "World", "Content" };
        static bool publishing;
        float fraction;
        Color accent;
        string lastUpload = "";

        static readonly Color Ink = new Color32(18, 15, 26, 255);
        static readonly Color Surface = new Color32(35, 29, 46, 255);
        static readonly Color Edge = new Color32(66, 54, 83, 255);
        static readonly Color Paper = new Color32(248, 243, 255, 255);
        static readonly Color Muted = new Color32(199, 187, 215, 255);
        static readonly Color Lilac = new Color32(204, 173, 255, 255);
        bool expanded, bannerOwned;
        readonly Dictionary<int, GUIStyle> labels = new Dictionary<int, GUIStyle>();

        static Rect Row(float height) => GUILayoutUtility.GetRect(1, height, GUILayout.ExpandWidth(true));
        static Rect Inset(Rect r, float n) => new Rect(r.x+n, r.y+n, r.width-2*n, r.height-2*n);

        static void Fill(Rect r, Color color, float radius = 7)
        {
            if (Event.current.type != EventType.Repaint || r.width <= 0 || r.height <= 0) return;
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, radius);
        }

        GUIStyle FontFor(int size, bool bold, TextAnchor align)
        {
            int key = size * 100 + (bold ? 20 : 0) + (int)align;
            if (labels.TryGetValue(key, out var font)) return font;
            return labels[key] = new GUIStyle(GUIStyle.none)
            {
                font = EditorStyles.label.font,
                fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                alignment = align, clipping = TextClipping.Clip, richText = false
            };
        }

        void Caption(Rect r, string text, Color color, int size = 12, bool bold = false,
            TextAnchor align = TextAnchor.MiddleLeft)
        {
            if (Event.current.type != EventType.Repaint) return;
            var font = FontFor(size, bold, align);
            font.normal.textColor = color;
            font.Draw(r, new GUIContent(text), false, false, false, false);
        }

        void Note(string text)
        {
            var font = new GUIStyle(FontFor(11, false, TextAnchor.MiddleLeft)) { wordWrap = true };
            font.normal.textColor = Muted;
            GUILayout.Space(4);
            GUILayout.Label(text, font, GUILayout.ExpandWidth(true));
            GUILayout.Space(4);
        }

        bool Press(Rect r, string text, bool primary = false)
        {
            bool hover = GUI.enabled && r.Contains(Event.current.mousePosition);
            Color bg = primary ? (GUI.enabled ? accent : Edge) : (hover ? Edge : Surface);
            Fill(r, primary ? bg : (hover ? accent : Edge), 7);
            Fill(Inset(r,1), primary && hover ? Color.Lerp(accent, Color.white, .22f) : bg, 6);
            Caption(Inset(r,2), text, primary && GUI.enabled ? Ink : GUI.enabled ? Paper : Muted,
                primary ? 13 : 11, true, TextAnchor.MiddleCenter);
            if (GUI.enabled) EditorGUIUtility.AddCursorRect(r, MouseCursor.Link);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        bool ActionRow(string text, bool primary = false)
        {
            GUILayout.Space(5);
            return Press(Row(primary ? 36 : 29), text, primary);
        }

        bool Check(string text, bool value)
        {
            var r = Row(24);
            var box = new Rect(r.x, r.y+5, 14, 14);
            Fill(box, value ? accent : Edge, 4);
            if (value) Caption(box, "✓", Ink, 11, true, TextAnchor.MiddleCenter);
            else Fill(Inset(box,1), Surface, 3);
            Caption(new Rect(r.x+21,r.y,r.width-21,r.height),text,Paper,11);
            return GUI.Toggle(r, value, GUIContent.none, GUIStyle.none);
        }

        void LoadArt()
        {
            // Decode the original JPEG. Texture importer settings and platform overrides
            // can otherwise leave the banner black after a build target switch.
#if !RAVEN_STANDALONE
            const string asset = "Packages/com.ksyusha.nevermore/Editor/RavenBanner.jpg";
#else
            const string asset = "Packages/com.ksyusha.raven/Editor/RavenBanner.jpg";
#endif
            Texture2D raw = null;
            try
            {
                var package = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(asset);
                var file = package == null ? asset : System.IO.Path.Combine(package.resolvedPath, "Editor", "RavenBanner.jpg");
                var bytes = System.IO.File.ReadAllBytes(file);
                raw = new Texture2D(2,2,TextureFormat.RGBA32,false) { hideFlags = HideFlags.HideAndDontSave };
                if (raw.LoadImage(bytes, true))
                {
                    banner = raw;
                    bannerOwned = true;
                    return;
                }
            }
            catch (Exception ex) { Debug.LogWarning("Raven banner: " + ex.Message); }
            if (raw) DestroyImmediate(raw);
            banner = AssetDatabase.LoadAssetAtPath<Texture2D>(asset);
        }

        void Header()
        {
#if !RAVEN_STANDALONE
            var style = Workspace.For("VRChat SDK");
            accent = Store.Data.enabled && style != null && style.enabled ?
                Color.Lerp(style.ColorOf(style.accent, Lilac), Lilac, .62f) : Lilac;
#else
            accent = Lilac;
#endif
            var r = Row(Mathf.Clamp(position.width * .29f, 96, 156));
            Fill(r, Surface, 0);
            if (banner && Event.current.type == EventType.Repaint && r.width > 0 && r.height > 0)
                GUI.DrawTexture(r, banner, ScaleMode.ScaleAndCrop, false);
            var x = r.x + 17;
            var y = r.center.y - 36;
#if !RAVEN_STANDALONE
            Caption(new Rect(x,y,176,14), "N E V E R M O R E    /    S D K", Lilac, 9, true);
#else
            Caption(new Rect(x,y,176,14), "C R E A T O R    /    S D K", Lilac, 9, true);
#endif
            Caption(new Rect(x-1,y+11,175,41), "Raven", Paper, 31, true);
            Caption(new Rect(x,y+53,185,17), "Made by Ksyusha (Ксюша)", Paper, 11);
        }

        void Tabs()
        {
            var r = Row(43);
            var track = Inset(r, 6);
            Fill(track, Surface, 9);
            for (int i=0; i<pages.Length; i++)
            {
                float width = track.width / pages.Length;
                var tab = Inset(new Rect(track.x+i*width,track.y,width,track.height), 3);
                if (page == i) Fill(tab, Color.Lerp(Surface, accent, .23f), 7);
                else if (tab.Contains(Event.current.mousePosition)) Fill(tab, Edge);
                Caption(tab, pages[i], i == page ? accent : Muted, position.width < 400 ? 10 : 11, true, TextAnchor.MiddleCenter);
                if (GUI.Button(tab, GUIContent.none, GUIStyle.none))
                {
                    if (publishing || testing || busy) continue;
                    page = i;
                    Probe();
                    scroll = Vector2.zero;
                    GUI.FocusControl(null);
                }
            }
        }

        void SourceRow()
        {
            var target = EditorUserBuildSettings.activeBuildTarget;
            string platform = target == BuildTarget.StandaloneWindows64 ? "PC · Windows" :
                target == BuildTarget.Android ? "Quest · Android" : target.ToString();
            var r = Row(22);
            Caption(r,"SCENE AVATAR",Muted,10,true);
            Caption(r,platform,accent,11,true,TextAnchor.MiddleRight);
            r = Row(32);
            var pick = new Rect(r.x,r.y,r.width-94,32);
            Fill(pick,Surface);
            Caption(new Rect(r.x+10,r.y,pick.width-35,32),avatar ? avatar.name : "Choose an avatar",Paper,12,true);
            Caption(new Rect(pick.xMax-23,r.y,20,32),"▾",accent,13,true);
            if (GUI.Button(pick, GUIContent.none, GUIStyle.none)) ChooseAvatar();
            if (Press(new Rect(r.xMax-88,r.y,88,32),"Use selection")) Pick(Selection.activeGameObject);
            var evt = Event.current;
            if (GUI.enabled && pick.Contains(evt.mousePosition) &&
                (evt.type == EventType.DragUpdated || evt.type == EventType.DragPerform))
            {
                var obj = DragAndDrop.objectReferences.OfType<GameObject>().FirstOrDefault(o => Root(o));
                DragAndDrop.visualMode = obj ? DragAndDropVisualMode.Link : DragAndDropVisualMode.Rejected;
                if (obj && evt.type == EventType.DragPerform) { DragAndDrop.AcceptDrag(); Pick(obj); }
                evt.Use();
            }
            GUILayout.Space(7);
        }

        string Entry(Rect r, string value, string key, bool multi)
        {
            Fill(r, GUI.GetNameOfFocusedControl() == key ? accent : Edge);
            Fill(Inset(r,1), Surface, 6);
            var font = new GUIStyle(GUIStyle.none) { font = EditorStyles.textField.font,
                fontSize = 12, alignment = multi ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft,
                wordWrap = multi, clipping = TextClipping.Clip, padding = new RectOffset(8,8,5,5) };
            font.normal.textColor = font.focused.textColor = font.hover.textColor = font.active.textColor = Paper;
            GUI.SetNextControlName(key);
            return multi ? EditorGUI.TextArea(r,value,font) : EditorGUI.TextField(r,value,font);
        }

        void NewListing()
        {
            var row = Row(113);
            float width = Mathf.Clamp(row.width * .31f, 86, 145);
            var image = new Rect(row.x,row.y+3,width,108);
            Fill(image, Edge, 9);
            Fill(Inset(image,1), Surface, 8);
            if (preview) GUI.DrawTexture(new Rect(image.x+4,image.y+4,width-8,77),preview,ScaleMode.ScaleToFit);
            else
            {
                Caption(new Rect(image.x,image.y+8,width,39),"+",accent,28,false,TextAnchor.MiddleCenter);
                Caption(new Rect(image.x,image.y+43,width,20),"Thumbnail",Paper,11,true,TextAnchor.MiddleCenter);
                Caption(new Rect(image.x,image.y+60,width,16),"PNG / JPG",Muted,10,false,TextAnchor.MiddleCenter);
            }
            Caption(new Rect(image.x,image.yMax-26,width,21),preview ? "Change" : "Choose file",accent,11,true,TextAnchor.MiddleCenter);
            if (GUI.Button(image,GUIContent.none,GUIStyle.none)) ChooseImage();
            float x = image.xMax+10, w = row.xMax-x;
            Caption(new Rect(x,row.y,w,17),"Avatar name",Muted,11,true);
            titleText = Entry(new Rect(x,row.y+18,w,28),titleText,"raven-title",false);
            Caption(new Rect(x,row.y+49,w,17),"Description",Muted,11,true);
            details = Entry(new Rect(x,row.y+67,w,44),details,"raven-description",true);
            GUILayout.Space(8);
            var fold = Row(30);
            Fill(fold,Surface);
            Caption(new Rect(fold.x+10,fold.y,fold.width-20,30),"Content warnings",Paper,11,true);
            int count = warnings.Count(v => v);
            Caption(new Rect(fold.x,fold.y,fold.width-10,30),
                (count == 0 ? "None" : count + " selected") + (expanded ? "   −" : "   +"),accent,11,true,TextAnchor.MiddleRight);
            if (GUI.Button(fold,GUIContent.none,GUIStyle.none)) expanded = !expanded;
            if (expanded)
                for (int i=0;i<warnings.Length;i++) warnings[i] = Check(warningNames[i],warnings[i]);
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

        string pendingId, pendingOwner;
        bool checkingRecord, showAdvanced;
        string inspectedKey, verifiedKey, verifiedListing;
        string RecordKey(string id) => avatar.GetInstanceID() + "/" + session.AccountId + "/" + id;

        string failureDetail = "";

        async void InspectRecord(string id)
        {
            if (checkingRecord || testing || publishing) return;
            checkingRecord = true;
            string key = inspectedKey = RecordKey(id);
            verifiedKey = null;
            rights = false;
            var target = avatar;
            var previousStatus = status;
            status = "Checking linked record…";
            try
            {
                var owner = RavenPublisher.Account(out _);
                var record = await RavenPublisher.Existing(id, owner, System.Threading.CancellationToken.None);
                if (!this || !target || avatar != target || id != RavenPublisher.Blueprint(target) ||
                    RavenPublisher.Account(out _) != owner) return;
                rights = false;
                if (key != RecordKey(id) || owner != session.AccountId) return;
                verifiedListing = RavenPublisher.Summary(record);
                verifiedKey = key;
                pendingId = RavenPublisher.Pending(record) ? id : null;
                pendingOwner = owner;
                status = pendingId != null ? "Unfinished upload. Choose a thumbnail and review again." :
                    (previousStatus.StartsWith("SDK upload completed") || previousStatus.StartsWith("Upload not confirmed") ? previousStatus : "");
            }
            catch (Exception ex) { status = "Could not verify the record. " + Clean(ex.GetBaseException().Message); }
            finally { checkingRecord = false; if (this) Repaint(); }
        }

        static string Clean(string value)
        {
            var text = System.Text.RegularExpressions.Regex.Replace(value ?? "", @"(?i)https?://\S+", "[URL]");
            text = System.Text.RegularExpressions.Regex.Replace(text, @"(?i)(authorization|cookie|token|signature|password)\s*[:=].*", "[private]");
            return text.Length > 320 ? text.Substring(0,320) + "…" : text;
        }

        static string Explain(Exception ex, string sdkError, string stage)
        {
            var lines = new List<string>();
            if (!string.IsNullOrWhiteSpace(sdkError)) lines.Add(Clean(sdkError));
            for (var err = ex; err != null && lines.Count < 4; err = err.InnerException)
            {
                var line = Clean(err.Message);
                if (!string.IsNullOrWhiteSpace(line) && !lines.Contains(line)) lines.Add(line);
            }
            return stage + " · " + string.Join(" / ",lines);
        }

        // Use the exact pixels shown in the preview even when the original file moves.
        static string StageThumbnail(Texture2D source)
        {
            if (!source) throw new InvalidOperationException("Choose a thumbnail.");
            const int w = 800, h = 600;
            float aspect = (float)source.width / source.height;
            float frame = (float)w / h;
            var crop = new Vector2(Mathf.Min(1f, frame / aspect), Mathf.Min(1f, aspect / frame));
            var previous = RenderTexture.active;
            var rt = RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            Texture2D copy = null;
            try
            {
                Graphics.Blit(source,rt,crop,(Vector2.one - crop) * .5f);
                RenderTexture.active = rt;
                copy = new Texture2D(w,h,TextureFormat.RGBA32,false);
                copy.ReadPixels(new Rect(0,0,w,h),0,0);
                copy.Apply();
                var bytes = copy.EncodeToPNG();
                if (bytes == null || bytes.Length == 0) throw new InvalidOperationException("Could not encode thumbnail.");
                string file = System.IO.Path.Combine(Application.temporaryCachePath, "raven-" + Guid.NewGuid().ToString("N") + ".png");
                System.IO.File.WriteAllBytes(file,bytes);
                return file;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
                if (copy) DestroyImmediate(copy);
            }
        }

        static readonly System.Reflection.PropertyInfo legacyNormals = typeof(ModelImporter).GetProperty(
            "legacyComputeAllNormalsFromSmoothingGroupsWhenMeshHasBlendShapes",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);

        static bool NeedsLegacy(ModelImporter model) =>
            legacyNormals != null && model.importBlendShapeNormals == ModelImporterNormals.Calculate &&
            !(bool)legacyNormals.GetValue(model);

        static List<string> MeshIssues(GameObject root)
        {
            var paths = root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(x => x.sharedMesh)
                .Concat(root.GetComponentsInChildren<MeshFilter>(true).Select(x => x.sharedMesh))
                .Where(x => x && AssetDatabase.Contains(x)).Select(x => AssetDatabase.GetAssetPath(x)).Distinct();
            return paths.Where(path => AssetImporter.GetAtPath(path) is ModelImporter model &&
                (!model.isReadable || NeedsLegacy(model))).OrderBy(x => x).ToList();
        }

        void RepairMeshes(GameObject target)
        {
            if (!this || !target || target != avatar || busy || publishing || testing || checkingRecord ||
                EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            try
            {
                var paths = MeshIssues(target);
                if (paths.Count == 0)
                {
                    status = legacyNormals == null ? "Legacy normals check unavailable. Inspect the model import settings." :
                        "No Read/Write or legacy normal fixes found on this avatar.";
                    return;
                }
                if (!EditorUtility.DisplayDialog("Fix mesh imports for " + target.name,
                    "Enable Read/Write where disabled and Legacy Blend Shape Normals where normals are calculated. Reimporting affects every use of these files. Package files are skipped.\n\n" +
                    string.Join("\n",paths), "Fix and reimport", "Cancel")) return;
                busy = true;
                rights = false;
                failedTarget = null;
                prepared = false;
                int count = 0;
                foreach (string path in paths)
                {
                    if (!path.StartsWith("Assets/",StringComparison.Ordinal) || !AssetDatabase.IsOpenForEdit(path + ".meta")) continue;
                    var model = AssetImporter.GetAtPath(path) as ModelImporter;
                    if (!model) continue;
                    if (NeedsLegacy(model)) legacyNormals.SetValue(model,true);
                    if (!model.isReadable) model.isReadable = true;
                    model.SaveAndReimport();
                    count++;
                }
                if (!target) { status = "Reselect the avatar after reimport."; return; }
                var remaining = MeshIssues(target);
                status = "Reimported " + count + " model(s). " + (remaining.Count > 0 ?
                    "Check locked or package assets:\n" + string.Join("\n",remaining) :
                    legacyNormals == null ? "Check legacy normals manually." :
                    "Both mesh checks passed. Review the avatar and publish again.");
                if (remaining.Count == 0 && legacyNormals != null) failureDetail = "";
            }
            catch (Exception e) { status = "Mesh repair stopped. " + Clean(e.GetBaseException().Message); }
            finally { busy = false; if (this) Repaint(); }
        }

        readonly List<string> validationLines = new List<string>();
        int validationFrame = -1;
        void ObserveValidation(string message, string trace, LogType level)
        {
            if (level != LogType.Error || string.IsNullOrEmpty(message)) return;
            if (message.StartsWith("Encountered the following validation issues during build",StringComparison.Ordinal))
            {
                validationFrame = Time.frameCount;
                return;
            }
            if (validationFrame != Time.frameCount || validationLines.Count >= 12 ||
                (trace ?? "").IndexOf("AvatarValidation",StringComparison.OrdinalIgnoreCase) < 0) return;
            string line = Clean(message);
            if (!validationLines.Contains(line)) validationLines.Add(line);
        }

        void PublishPage()
        {
            string id;
            try { id = RavenPublisher.Blueprint(avatar); }
            catch (Exception ex) { EditorGUILayout.HelpBox(ex.Message, MessageType.Error); return; }
            if (draftTarget == avatar && draftId != id)
            {
                inspectedKey = verifiedKey = null;
                // A failed first transfer may leave a reserved ID. Keep the draft until verification.
                draftId = id;
                pendingId = null;
                rights = false;
            }
            if (draftTarget != avatar)
            {
                expanded = false;
                pendingId = null;
                inspectedKey = verifiedKey = null;
                showAdvanced = false;
                draftTarget = avatar;
                draftId = id;
                titleText = avatar.name;
                details = "";
                ClearImage();
                Array.Clear(warnings, 0, warnings.Length);
                rights = false;
            }
            bool create = id.Length == 0;
            bool resume = !create && id == pendingId && pendingOwner == session.AccountId;
            var platform = EditorUserBuildSettings.activeBuildTarget;
            var reason = RavenSDK.CheckTarget(avatar);
            var line = Row(25);
            Caption(line,create ? "New avatar" : resume ? "Finish upload" : "Linked avatar",Paper,14,true);
            Caption(line,create ? "PRIVATE" : resume ? "PENDING" : "UPDATE",accent,10,true,TextAnchor.MiddleRight);
            if (create) NewListing();
            else
            {
                string key = RecordKey(id);
                if (Connected && !checkingRecord && !publishing && !testing && !busy && inspectedKey != key)
                {
                    inspectedKey = key;
                    EditorApplication.delayCall += () =>
                    {
                        if (!this || !avatar || !Connected || key != RecordKey(id) || draftId != id ||
                            publishing || testing || busy || checkingRecord)
                        {
                            if (this && inspectedKey == key) inspectedKey = null;
                            return;
                        }
                        InspectRecord(id);
                    };
                }
                if (verifiedKey != key)
                {
                    if (Connected && !checkingRecord && ActionRow("Retry ownership check")) InspectRecord(id);
                    return;
                }
                Note(verifiedListing + "  ·  " + id);
                if (resume)
                {
                    Note(preview ? "Thumbnail ready. Raven will rebuild for this reserved ID." : "Select a thumbnail to finish the reserved avatar.");
                    if (ActionRow(preview ? "Change thumbnail" : "Choose thumbnail")) ChooseImage();
                }
                if (ActionRow(showAdvanced ? "Hide recovery tools" : "Recovery tools")) showAdvanced = !showAdvanced;
                if (showAdvanced && ActionRow("Refresh status")) InspectRecord(id);
                if (showAdvanced && !resume)
                {
                    using (new EditorGUI.DisabledScope(!Connected || checkingRecord || reason.Length > 0))
                        if (ActionRow("Prepare separate upload")) PrepareTransfer();
                    Note("Build locally before confirming a separate transfer.");
                }
                if (showAdvanced && ActionRow("Copy blueprint ID")) EditorGUIUtility.systemCopyBuffer = id;
                if (!resume) Note("Existing visibility, tags and thumbnail will be kept. Only this platform build will be replaced.");
            }
            GUILayout.Space(6);
            if (Connected) Note("Upload to " + session.DisplayName + "  ·  " + platform + "  ·  " + avatar.name);
            if (Connected && (create || resume)) Note("Thumbnail will be center cropped to 800 × 600.");
            rights = Check("I have upload rights and reviewed the warnings.", rights);
            if (showAdvanced && !resume && failedTarget && failedTarget == avatar && id == failedId && failedOwner == session.AccountId &&
                platform == failedPlatform && System.IO.File.Exists(failedBundle))
            {
                Note(prepared ? "Verified build ready. Later scene edits are excluded." : "Check Content Manager before resending the previous build. This skips rebuilding.");
                using (new EditorGUI.DisabledScope(!Connected || !rights || checkingRecord || (failedFirst && !preview)))
                    if (ActionRow(prepared ? "Review and send verified file" : "Review and retry previous file",true)) RetryFile();
            }
            if (reason.Length > 0) Note(reason);
            else if (create && (!preview || string.IsNullOrWhiteSpace(titleText)))
                Note(!preview && string.IsNullOrWhiteSpace(titleText) ? "Add a name and thumbnail." :
                    !preview ? "Choose a thumbnail to continue." : "Enter an avatar name.");
            using (new EditorGUI.DisabledScope(!rights || checkingRecord || (resume && !preview) || !Connected || reason.Length > 0 ||
                EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                (create && (!preview || string.IsNullOrWhiteSpace(titleText)))))
            {
                bool send = ActionRow(create ? "Upload private avatar" : resume ? "Finish upload" : "Replace platform build", true);
                if (send)
                {
                    GUI.FocusControl(null);
                    var requested = avatar;
                    var requestedId = id;
                    var requestedOwner = session.AccountId;
                    EditorApplication.delayCall += () =>
                    {
                        if (this && avatar == requested && draftId == requestedId &&
                            platform == EditorUserBuildSettings.activeBuildTarget) Upload(requestedOwner);
                    };
                }
            }
            if (Connected) Note(resume ? "Rebuild, verify and send once. Your blueprint stays attached." : "Raven builds and sends the avatar automatically.");
        }

        async void Upload(string requestedOwner)
        {
            if (!this || publishing || testing || checkingRecord || !rights || !avatar || avatar != draftTarget ||
                Root(avatar) != avatar || !avatar.activeInHierarchy || EditorApplication.isPlayingOrWillChangePlaymode) return;
            var target = avatar;
            var platform = EditorUserBuildSettings.activeBuildTarget;
            if (platform != BuildTarget.Android && platform != BuildTarget.StandaloneWindows64 && platform != BuildTarget.iOS) return;
            var id = draftId;
            var creating = string.IsNullOrEmpty(id);
            string path = null, sdkError = "", stage = "Account and blueprint";
            string builtPath = null, transferOwner = null, transferStep = "", priorRevision = "";
            transferHint = "";
            failedTarget = null;
            prepared = false;
            failureDetail = "";
            bool resume = false;
            publishing = true;
            fraction = 0;
            rights = false;
            validationLines.Clear();
            validationFrame = -1;
            Application.logMessageReceived += ObserveValidation;
            status = "Checking account and blueprint…";
            try
            {
                var reason = RavenSDK.CheckTarget(target);
                if (reason.Length != 0) throw new InvalidOperationException(reason);
                if (requestedOwner != RavenPublisher.Account(out _))
                    throw new Exception("Account changed. Review the destination again.");
                await AcquireBuilder(false);
                if (!this || !target || avatar != target || platform != EditorUserBuildSettings.activeBuildTarget)
                    throw new Exception("Target changed while connecting.");
                var current = RavenSDK.GetConnection();
                if (!current.Ready || current.AccountId != session.AccountId) throw new Exception("Reconnect VRChat and review again.");
                var account = RavenPublisher.Account(out _);
                if (string.IsNullOrEmpty(requestedOwner) || requestedOwner != account)
                    throw new Exception("Signed-in account changed. Review the destination again.");
                transferOwner = account;
                if (RavenPublisher.Blueprint(target) != id) throw new Exception("Blueprint changed. Review the target again.");
                object data;
                if (creating)
                {
                    if (!preview || string.IsNullOrWhiteSpace(titleText))
                        throw new Exception("Check the name and thumbnail.");
                    data = RavenPublisher.Draft(titleText.Trim(), details, warningKeys.Where((key,i) => warnings[i]).ToList());
                }
                else
                {
                    data = await RavenPublisher.Existing(id, account, System.Threading.CancellationToken.None);
                    priorRevision = PlatformRevision(data,platform);
                    resume = RavenPublisher.Pending(data);
                    if (resume && (pendingId != id || pendingOwner != account || !preview))
                    {
                        pendingId = id;
                        pendingOwner = account;
                        status = "This ID is reserved. Review the thumbnail before finishing the upload.";
                        return;
                    }
                    if (!resume && pendingId == id)
                    {
                        pendingId = null;
                        status = "This upload is no longer pending. Check Content Manager before updating.";
                        return;
                    }
                }
                if (!this || !target || avatar != target) return;
                if (platform != EditorUserBuildSettings.activeBuildTarget || account != RavenPublisher.Account(out _))
                    throw new Exception("Platform or account changed. Review again.");
                var summary = RavenPublisher.Summary(data);
                if (!creating && (verifiedKey != RecordKey(id) || verifiedListing != summary))
                {
                    inspectedKey = verifiedKey = null;
                    throw new Exception("Listing changed. Review the updated destination.");
                }
                if (!target || avatar != target || !target.activeInHierarchy || Root(target) != target ||
                    EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                    platform != EditorUserBuildSettings.activeBuildTarget || RavenPublisher.Blueprint(target) != id ||
                    account != RavenPublisher.Account(out _))
                    throw new Exception("Account, scene or target changed. Review again.");
                if (creating || resume)
                {
                    stage = "Thumbnail preparation";
                    path = StageThumbnail(preview);
                }
                if (resume)
                {
                    stage = "Building for the reserved ID";
                    status = stage;
                    if (!RavenPublisher.SupportsPendingTransfer(data))
                        throw new InvalidOperationException("This SDK cannot send the thumbnail separately. Open the official Builder with this ID.");
                    builtPath = await RavenSDK.Build(target,false,(sender,step) =>
                    {
                        status = Clean(step);
                        if (this) Repaint();
                    });
                    RequireDestination(target,account,id,platform);
                    stage = "Checking avatar size";
                    CheckBundle(builtPath);
                    var digest = Digest(builtPath);
                    stage = "Preparing reserved upload";
                    Application.logMessageReceived += ObserveTransport;
                    ReleasePanel();
                    await SendPending(target,account,id,platform,builtPath,digest,path);
                    return;
                }
                if (creating)
                {
                    var manager = RavenPublisher.Find("VRC.Core.PipelineManager");
                    if (!target.GetComponent(manager))
                    {
                        if (target.GetComponentsInChildren(manager,true).Length != 0)
                            throw new Exception("A child has a Pipeline Manager. Check the avatar hierarchy.");
                        Undo.AddComponent(target,manager);
                    }
                    if (RavenPublisher.Blueprint(target) != "" || requestedOwner != RavenPublisher.Account(out _))
                        throw new Exception("Destination changed during setup. Review again.");
                }
                stage = "SDK validation and build";
                status = stage + "…";
                Repaint();
                Application.logMessageReceived += ObserveTransport;
                await RavenPublisher.Send(target, data, path, System.Threading.CancellationToken.None, (sender, update) =>
                {
                    stage = "File transfer";
                    fraction = Mathf.Clamp01(update.Item2 > 1 ? update.Item2 / 100f : update.Item2);
                    transferStep = Clean(update.Item1 ?? "Uploading…");
                    status = transferStep.Contains("%") ? transferStep : transferStep + " · " + fraction.ToString("P0");
                    if (this) Repaint();
                }, (sender, messageText) =>
                {
                    status = Clean(messageText);
                    if (this) Repaint();
                }, (sender, error) => sdkError = Clean(error), (sender, file) => builtPath = file);
                if (!string.IsNullOrWhiteSpace(sdkError)) throw new Exception(sdkError);
                if (requestedOwner != RavenPublisher.Account(out _))
                    throw new Exception("Session changed during upload. Check the original account before retrying.");
                inspectedKey = verifiedKey = null;
                pendingId = null;
                lastUpload = DateTime.Now.ToShortTimeString() + "   ·   " + summary + "   ·   " + platform;
                status = "SDK upload completed. Save the scene to retain the blueprint ID.";
            }
            catch (Exception e)
            {
                Application.logMessageReceived -= ObserveTransport;
                string outcome = "";
                if (!resume && (stage == "File transfer" || e.GetBaseException().Message.IndexOf("failed to upload file",StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    stage = "File transfer";
                    RememberTransfer(target,transferOwner,builtPath,platform,creating || resume);
                    outcome = await VerifyTransfer(target,transferOwner,id,platform,priorRevision,creating || resume);
                }
                failureDetail = Explain(e, sdkError, stage + (transferStep.Length > 0 ? " · " + transferStep : ""));
                if (failureDetail.IndexOf("validation failed",StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (validationLines.Count > 0) failureDetail += "\n" + string.Join("\n",validationLines);
                    else failureDetail += "\nSee the red Console entries under validation issues during build.";
                    failureDetail += "\nFor Read/Write or Legacy Blendshape Normals, choose Fix mesh imports.";
                }
                if (transferHint.Length == 0) transferHint = Classify(failureDetail);
                failureDetail += (transferHint.Length == 0 ? "" : "\n" + transferHint) + (outcome.Length == 0 ? "" : "\n" + outcome);
                status = "Upload not confirmed. " + failureDetail;
            }
            finally
            {
                Application.logMessageReceived -= ObserveValidation;
                Application.logMessageReceived -= ObserveTransport;
                ReleasePanel();
                if (path != null)
                {
                    try { System.IO.File.Delete(path); }
                    catch (Exception) { Debug.LogWarning("Raven could not remove the temporary thumbnail."); }
                }
                publishing = false;
                if (this) Repaint();
            }
        }

        void OpenSdk()
        {
            ++panelEpoch;
            ownedPanel = null;
            if (!RavenSDK.OpenPanel())
                status = "Open the control panel from VRChat SDK or check the SDK installation.";
        }

        void DrawRaven()
        {
            var old = GUI.color;
            var oldContent = GUI.contentColor;
            var oldBackground = GUI.backgroundColor;
            GUI.color = GUI.contentColor = GUI.backgroundColor = Color.white;
            try
            {
                if (Event.current.type == EventType.MouseMove) Repaint();
                Fill(new Rect(0,0,position.width,position.height),Ink,0);
                Header();
                Tabs();
                using (var view = new EditorGUILayout.ScrollViewScope(scroll))
                using (new EditorGUILayout.VerticalScope(new GUIStyle { padding = new RectOffset(14,14,1,12) }))
                {
                    scroll = view.scrollPosition;
                    if (publishing) { Note(status); EditorGUI.ProgressBar(Row(15), fraction, "Overall"); }
                    else if (!string.IsNullOrEmpty(status)) Note(status);
                    using (new EditorGUI.DisabledScope(publishing || testing || busy))
                    {
                        DrawPage();
                        GUILayout.Space(6);
                        Fill(Row(1),Surface,0);
                        var links = Row(28);
                        var left = new Rect(links.x,links.y,links.width/2,28);
                        var right = new Rect(left.xMax,links.y,left.width,28);
                        Caption(left,"VRChat SDK",Muted,11,true);
#if !RAVEN_STANDALONE
                        Caption(right,"Creator Tools",Muted,11,true,TextAnchor.MiddleRight);
                        if (GUI.Button(left,GUIContent.none,GUIStyle.none)) OpenSdk();
                        if (GUI.Button(right,GUIContent.none,GUIStyle.none)) MidnightTools.Open();
#else
                        Caption(right,"Build Settings",Muted,11,true,TextAnchor.MiddleRight);
                        if (GUI.Button(left,GUIContent.none,GUIStyle.none)) OpenSdk();
                        if (GUI.Button(right,GUIContent.none,GUIStyle.none)) EditorApplication.ExecuteMenuItem("File/Build Settings...");
#endif
                    }
                }
            }
            finally { GUI.color = old; GUI.contentColor = oldContent; GUI.backgroundColor = oldBackground; }
        }

        void DrawPage()
        {
            ConnectionBar();
            if (failureDetail.Length > 0 && ActionRow("Copy last upload error"))
                EditorGUIUtility.systemCopyBuffer = "Raven 0.8.5 · Unity " + Application.unityVersion + "\n" + failureDetail;
            if (page == 3) { WorldPage(); return; }
            if (page == 4) { ContentPage(); return; }
            if (avatarType == null) { Note("Open an Avatars project to use this tab."); return; }
            SourceRow();
            if (lastUpload.Length > 0) Note("Last upload   " + lastUpload);
            if (!avatar || Root(avatar) != avatar)
            {
                Note("Choose a scene avatar above or drag an avatar from the Hierarchy.");
                if (page == 2 && optimizerType == null) InstallHelp();
                return;
            }
            if ((page == 0 || page == 1) && ActionRow("Fix mesh imports"))
            {
                var selected = avatar;
                EditorApplication.delayCall += () => RepairMeshes(selected);
            }
            if (page == 0) { PublishPage(); return; }
            if (page == 2)
            {
                Caption(Row(26),"d4rkAvatarOptimizer",Paper,15,true);
                Note("By d4rkpl4y3r");
                if (optimizerType == null) InstallHelp();
                else
                {
                    if (optimizers.Length > 1) Note("Multiple optimizers found. Review before building.");
                    foreach (var component in optimizers)
                        if (component && ActionRow("Inspect " + component.name)) Locate(component.gameObject);
                    if (optimizers.Length == 0)
                    {
                        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                            if (ActionRow("Add optimizer to avatar",true)) Attach();
                    }
                    Note("Review Apply On Upload in the Inspector before publishing.");
                }
                return;
            }
            if (ActionRow("Scan avatar",true)) Scan();
            Note(report.Length > 0 ? report : "Includes inactive objects, meshes, materials, PhysBones and contacts.");
            foreach (var issue in issues)
                if (issue.obj && ActionRow(issue.label + "  /  " + issue.obj.name)) Locate(issue.obj);
            using (new EditorGUI.DisabledScope(!Connected || EditorApplication.isPlayingOrWillChangePlaymode ||
                !avatar.activeInHierarchy))
                if (ActionRow("Build linked avatar without upload")) RunBuild(false);
            if (System.IO.File.Exists(bundlePath) && ActionRow("Show local bundle")) EditorUtility.RevealInFinder(bundlePath);
            using (new EditorGUI.DisabledScope(!Connected || EditorApplication.isPlayingOrWillChangePlaymode ||
                !avatar.activeInHierarchy || Application.platform != RuntimePlatform.WindowsEditor ||
                EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64))
                if (ActionRow(testing ? "Testing…" : "Build & Test locally")) RunBuild(true);
            Note("Local testing requires Windows with the Windows x64 target.");
        }

        void InstallHelp()
        {
            Note("Add the repository in VCC or ALCOM, then install d4rkAvatarOptimizer in this project.");
            if (ActionRow("Copy d4rk repository URL",true))
            {
                EditorGUIUtility.systemCopyBuffer = Repo;
                status = "Copied " + Repo;
            }
            if (ActionRow("Optimizer documentation"))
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

        RavenSDK.Connection session;
        bool connecting;
        double nextProbe, deadline;
        string bundlePath;
        BuildTarget observedTarget;

        internal void BeginConnect()
        {
            if (publishing || testing || connecting || busy) return;
            Probe();
            if (Connected) { Focus(); return; }
            status = "";
            connecting = true;
            deadline = EditorApplication.timeSinceStartup + 180;
            EditorApplication.delayCall += () =>
            {
                if (!this || !connecting) return;
                if (RavenSDK.CurrentPanel()) RavenSDK.CurrentPanel().Focus();
                if (!RequestPanel())
                {
                    connecting = false;
                    status = "Could not open VRChat SDK. Check the installed Avatars package.";
                    Repaint();
                }
            };
        }

        void Poll()
        {
            if (publishing || testing || EditorApplication.isCompiling || EditorApplication.timeSinceStartup < nextProbe) return;
            nextProbe = EditorApplication.timeSinceStartup + (connecting ? .5 : 2);
            Probe();
        }

        void Probe()
        {
            var before = session;
            session = RavenSDK.ConnectionFor(page == 3 || RavenSDK.WorldsOnly);
            var platform = EditorUserBuildSettings.activeBuildTarget;
            bool changed = before.Status != session.Status || before.AccountId != session.AccountId ||
                before.DisplayName != session.DisplayName || before.Detail != session.Detail || platform != observedTarget;
            if (before.AccountId != session.AccountId)
            {
                inspectedKey = verifiedKey = pendingId = pendingOwner = null;
                failedTarget = null;
                showAdvanced = false;
            }
            if (changed) { rights = false; observedTarget = platform; Repaint(); }
            if (!connecting) return;
            if (session.Ready)
            {
                connecting = false;
                ReleasePanel();
                status = "";
                Focus();
                Repaint();
            }
            else if (EditorApplication.timeSinceStartup >= deadline)
            {
                connecting = false;
                ReleasePanel();
                status = "Sign-in timed out. Choose Connect to continue.";
                Repaint();
            }
        }

        void ConnectionBar()
        {
            var r = Row(39);
            Fill(r, Surface, 8);
            var color = Connected ? new Color(.5f,.91f,.72f) : new Color(1,.72f,.43f);
            Fill(new Rect(r.x+10,r.center.y-4,8,8),color,4);
            var line = new Rect(r.x+26,r.y+3,r.width-132,17);
            Caption(line,string.IsNullOrEmpty(session.DisplayName) ? "VRChat" : session.DisplayName,Paper,12,true);
            line.y += 15;
            Caption(line,Connected ? "Signed in" : connecting ? "Waiting for VRChat" :
                session.Status == RavenSDK.State.SignedOut ? "Signed out" :
                session.Status == RavenSDK.State.PanelClosed ? "Builder starting" : "Setup needed",color,10);
            string action = Connected ? "Account" : connecting ? "Stop waiting" :
                session.Status == RavenSDK.State.Missing ? "Setup guide" : "Sign in";
            if (Press(new Rect(r.xMax-98,r.y+6,92,27),action))
            {
                if (Connected) OpenSdk();
                else if (connecting) { connecting = false; ReleasePanel(); }
                else if (session.Status == RavenSDK.State.Missing) Application.OpenURL("https://creators.vrchat.com/sdk/");
                else BeginConnect();
            }
            if (!Connected)
                Note(connecting ? "Finish sign-in and two-factor verification in VRChat. Raven returns when the builder is ready." : session.Detail);
        }

        async void RunBuild(bool test)
        {
            if (!this || testing || publishing || checkingRecord || !avatar) return;
            var target = avatar;
            var platform = EditorUserBuildSettings.activeBuildTarget;
            testing = true;
            bundlePath = null;
            try
            {
                var reason = RavenSDK.CheckTarget(target);
                if (reason.Length != 0) throw new InvalidOperationException(reason);
                await AcquireBuilder(false);
                if (!this || !target || target != avatar || platform != EditorUserBuildSettings.activeBuildTarget)
                    throw new InvalidOperationException("Target changed while connecting.");
                var blueprint = RavenPublisher.Blueprint(target);
                if (!test)
                {
                    if (string.IsNullOrEmpty(blueprint)) throw new InvalidOperationException("Build only requires an existing blueprint. Use Publish for a new avatar.");
                    status = "Checking blueprint ownership…";
                    var owner = RavenPublisher.Account(out _);
                    await RavenPublisher.Existing(blueprint, owner, System.Threading.CancellationToken.None);
                    if (!this || !target || target != avatar || RavenPublisher.Blueprint(target) != blueprint ||
                        platform != EditorUserBuildSettings.activeBuildTarget || RavenPublisher.Account(out _) != owner)
                        throw new InvalidOperationException("Account or target changed. Review and try again.");
                }
                status = "Building " + target.name + "…";
                var path = await RavenSDK.Build(target, test, (sender,message) =>
                {
                    status = message;
                    if (this) Repaint();
                });
                if (test) status = "Local test build completed.";
                else
                {
                    if (!System.IO.File.Exists(path)) throw new InvalidOperationException("SDK returned no local bundle. Check Console.");
                    bundlePath = path;
                    var size = new System.IO.FileInfo(path).Length / 1048576d;
                    status = $"Local build · {target.name} · {platform} · {size:F2} MiB. No upload.";
                }
            }
            catch (Exception ex) { status = "Build failed · " + ex.GetBaseException().Message; }
            finally { ReleasePanel(); testing = false; if (this) Repaint(); }
        }

    }
}
