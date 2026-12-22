using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Nevermore
{
    internal sealed partial class RavenWindow
    {
        // Separate transfers must pass the SDK's compressed and uncompressed size checks.
        static void CheckBundle(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path) || new FileInfo(path).Length == 0)
                throw new InvalidOperationException("No usable local bundle was returned.");
            var helpers = RavenPublisher.Find("VRC.SDKBase.Editor.Validation.ValidationEditorHelpers");
            if (helpers == null)
                throw new InvalidOperationException("SDK size checks unavailable. Use the normal upload button.");
            bool mobile = EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android ||
                EditorUserBuildSettings.activeBuildTarget == BuildTarget.iOS;
            foreach (var key in new[]{"CheckIfAssetBundleFileTooLarge","CheckIfUncompressedAssetBundleFileTooLarge"})
            {
                var method = helpers.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
                    .FirstOrDefault(m => m.Name == key && m.ReturnType == typeof(bool) &&
                        m.GetParameters().Any(p => p.ParameterType.IsEnum && p.ParameterType.Name == "ContentType") &&
                        m.GetParameters().All(p => p.ParameterType.IsEnum || p.ParameterType == typeof(string) ||
                            p.IsOut || p.ParameterType == typeof(bool) || p.IsOptional));
                if (method == null) throw new InvalidOperationException("SDK size checks unavailable. Use normal upload.");
                var args = method.GetParameters().Select(p => p.ParameterType.IsEnum ? Enum.Parse(p.ParameterType,"Avatar") :
                    p.ParameterType == typeof(string) ? path : p.ParameterType == typeof(bool) ? (object)mobile :
                    p.IsOut ? null : Type.Missing).ToArray();
                if ((bool)method.Invoke(null,args))
                    throw new InvalidOperationException("SDK size limit exceeded. Reduce the avatar before publishing.");
            }
        }

        bool prepared;
        string preparedRevision;
        async void PrepareTransfer()
        {
            if (testing || publishing || busy || checkingRecord || !avatar) return;
            var target = avatar;
            var platform = EditorUserBuildSettings.activeBuildTarget;
            testing = true;
            failedTarget = null;
            prepared = false;
            try
            {
                string id = RavenPublisher.Blueprint(target);
                if (id.Length == 0) throw new InvalidOperationException("A linked avatar is required.");
                status = "Preparing local build. No upload yet.";
                await AcquireBuilder(false);
                var owner = RavenPublisher.Account(out _);
                var data = await RavenPublisher.Existing(id,owner,CancellationToken.None);
                if (!this || !target || target != avatar || platform != EditorUserBuildSettings.activeBuildTarget ||
                    RavenPublisher.Blueprint(target) != id || owner != RavenPublisher.Account(out _))
                    throw new InvalidOperationException("Account or target changed.");
                var first = RavenPublisher.Pending(data);
                if (first)
                {
                    pendingId = id;
                    pendingOwner = owner;
                    if (!preview) throw new InvalidOperationException("Choose a thumbnail to finish the pending upload, then prepare again.");
                }
                var file = await RavenSDK.Build(target,false,(sender, step) =>
                {
                    status = Clean(step);
                    if (this) Repaint();
                });
                if (!this || !target || target != avatar || platform != EditorUserBuildSettings.activeBuildTarget ||
                    RavenPublisher.Blueprint(target) != id || owner != RavenPublisher.Account(out _))
                    throw new InvalidOperationException("Account or target changed during build.");
                CheckBundle(file);
                RememberTransfer(target,owner,file,platform,first);
                if (!failedTarget) throw new InvalidOperationException("Could not verify local file.");
                preparedRevision = PlatformRevision(data,platform);
                prepared = true;
                rights = false;
                status = $"Verified {new FileInfo(file).Length/1048576d:F2} MiB for {platform}. Review the built file below. Nothing uploaded yet.";
            }
            catch (Exception ex) { status = "Preparation stopped. " + Clean(ex.GetBaseException().Message); }
            finally { ReleasePanel(); testing = false; if (this) Repaint(); }
        }
        GameObject failedTarget;
        string failedBundle, failedOwner, failedId, failedDigest;
        bool failedFirst;
        BuildTarget failedPlatform;
        static string Digest(string file)
        {
            using (var hash = System.Security.Cryptography.SHA256.Create())
            using (var stream = File.OpenRead(file)) return Convert.ToBase64String(hash.ComputeHash(stream));
        }

        void RememberTransfer(GameObject target, string owner, string bundle, BuildTarget platform, bool first)
        {
            try
            {
                if (!target || !File.Exists(bundle) || new FileInfo(bundle).Length == 0 || string.IsNullOrEmpty(owner)) return;
                var id = RavenPublisher.Blueprint(target);
                if (string.IsNullOrEmpty(id)) return;
                failedDigest = Digest(bundle);
                failedTarget = target;
                failedBundle = bundle;
                failedId = id;
                failedOwner = owner;
                failedPlatform = platform;
                failedFirst = first;
            }
            catch (Exception) { failedTarget = null; }
        }

        async void RetryFile()
        {
            if (testing || publishing || busy || checkingRecord || !rights || !failedTarget || failedTarget != avatar) return;
            publishing = true;
            rights = false;
            fraction = 0;
            string path = null, previous = "";
            bool sent = false;
            transferHint = "";
            try
            {
                status = "Verifying the previous build…";
                if (RavenPublisher.Account(out var display) != failedOwner) throw new Exception("Account changed.");
                var data = await RavenPublisher.Existing(failedId,failedOwner,CancellationToken.None);
                previous = PlatformRevision(data,failedPlatform);
                if (prepared && preparedRevision.Length > 0 && previous != preparedRevision)
                    throw new Exception("Remote revision changed. Prepare the file again.");
                if (failedFirst != RavenPublisher.Pending(data))
                    throw new Exception("Record status changed. Check Content Manager before another upload.");
                if (!this || !avatar || failedTarget != avatar || failedPlatform != EditorUserBuildSettings.activeBuildTarget ||
                    failedId != RavenPublisher.Blueprint(avatar) || failedOwner != RavenPublisher.Account(out _) ||
                    !File.Exists(failedBundle) || Digest(failedBundle) != failedDigest || RavenSDK.CheckTarget(avatar).Length != 0)
                    throw new Exception("Build, account or scene changed. Review and rebuild.");
                if (!EditorUtility.DisplayDialog(prepared ? "Send verified file?" : "Retry verified bundle?", display + " · " + failedPlatform + "\n" +
                    RavenPublisher.Summary(data) + "\n" + failedId + "\nThis sends the previous build. Later scene edits are excluded. Confirm you checked Content Manager first.",
                    prepared ? "Send build" : "Retry transfer","Cancel")) { status = "Retry canceled."; return; }
                if (failedFirst)
                {
                    path = StageThumbnail(preview);
                    Application.logMessageReceived += ObserveTransport;
                    await SendPending(avatar,failedOwner,failedId,failedPlatform,failedBundle,failedDigest,path);
                    return;
                }
                status = "Sending verified file…";
                Application.logMessageReceived += ObserveTransport;
                sent = true;
                await RavenPublisher.Update("UpdateAvatarBundle",failedId,data,failedBundle,path);
                failedTarget = null;
                pendingId = null;
                failureDetail = "";
                status = "SDK transfer completed. Save the scene and check Content Manager.";
            }
            catch (Exception ex)
            {
                Application.logMessageReceived -= ObserveTransport;
                failureDetail = Explain(ex,transferHint,"Separate transfer");
                if (sent)
                {
                    var outcome = await VerifyTransfer(failedTarget,failedOwner,failedId,failedPlatform,previous,failedFirst);
                    failureDetail += "\n" + outcome;
                }
                status = "Transfer not confirmed. " + failureDetail;
            }
            finally
            {
                Application.logMessageReceived -= ObserveTransport;
                if (path != null) { try { File.Delete(path); } catch (Exception) { Debug.LogWarning("Could not remove temporary PNG."); } }
                publishing = false;
                if (this) Repaint();
            }
        }

        string filter = "", worldReport = "", selectedId, recordName, recordDescription, recordOwner;
        string editName, editDescription, worldBundle;
        GameObject recordTarget;
        bool busy;
        static Component[] SceneObjects(Type type)
        {
            if (type == null) return Array.Empty<Component>();
            return Resources.FindObjectsOfTypeAll(type).OfType<Component>().Where(c =>
                c && !EditorUtility.IsPersistent(c) && c.gameObject.scene.isLoaded &&
                !UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(c.gameObject.scene)).ToArray();
        }

        internal static void ShowPage(int index)
        {
            var w = GetWindow<RavenWindow>("Raven SDK");
            w.minSize = new Vector2(345,325);
            w.Show();
            if (publishing || testing || w.busy) return;
            w.page = index;
            w.scroll = Vector2.zero;
            w.Probe();
            w.Focus();
        }

        void ContentPage()
        {
            Caption(Row(24), "Scene content", Paper, 15, true);
            Note("Search loaded scenes, including inactive objects. Use the SDK Content Manager for the full account library.");
            filter = Entry(Row(29), filter, "raven-search", false);
            var objects = SceneObjects(avatarType).Concat(SceneObjects(RavenSDK.worldDescriptor))
                .Where(c => c.name.IndexOf(filter ?? "", StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(c => c.name).ToArray();
            if (objects.Length == 0) Note("No matching scene content.");
            foreach (var item in objects)
            {
                var go = item.gameObject;
                bool world = RavenSDK.worldDescriptor != null && RavenSDK.worldDescriptor.IsInstanceOfType(item);
                string id = "";
                try { id = world ? WorldId(go) : RavenPublisher.Blueprint(go); }
                catch (Exception ex) { Note(ex.Message); }
                var r = Row(36);
                Fill(r, Surface);
                Caption(new Rect(r.x+9,r.y+1,r.width-86,18),go.name,Paper,12,true);
                Caption(new Rect(r.x+9,r.y+17,r.width-86,16),(world ? "World" : "Avatar") + " · " +
                    go.scene.name + (go.activeInHierarchy ? "" : " · Disabled"),Muted,10);
                if (Press(new Rect(r.xMax-68,r.y+5,62,26),"Open"))
                {
                    Locate(go);
                    if (!world) Pick(go);
                    page = world ? 3 : 0;
                    scroll = Vector2.zero;
                    Probe();
                }
                if (id.Length > 0)
                {
                    if (ActionRow("Copy " + id)) EditorGUIUtility.systemCopyBuffer = id;
                    if (!world && Connected && ActionRow("Edit name and description")) ReadListing(go,id);
                }
                GUILayout.Space(6);
            }
            if (recordTarget && recordOwner == session.AccountId)
            {
                Caption(Row(25),"Edit listing · " + recordTarget.name,accent,13,true);
                Note(selectedId);
                editName = Entry(Row(29),editName,"listing-name",false);
                GUILayout.Space(5);
                editDescription = Entry(Row(64),editDescription,"listing-description",true);
                using (new EditorGUI.DisabledScope(!Connected || string.IsNullOrWhiteSpace(editName) ||
                    (recordName == editName.Trim() && recordDescription == editDescription)))
                    if (ActionRow("Review listing changes",true)) SaveListing();
                if (ActionRow("Close editor")) recordTarget = null;
            }
        }

        async void ReadListing(GameObject go, string id)
        {
            busy = true;
            recordTarget = null;
            try
            {
                var owner = RavenPublisher.Account(out _);
                var data = await RavenPublisher.Existing(id,owner,CancellationToken.None);
                if (!this || !go || RavenPublisher.Blueprint(go) != id || owner != RavenPublisher.Account(out _)) return;
                if (RavenPublisher.Pending(data)) throw new Exception("Finish the pending upload first.");
                recordName = editName = (string)RavenPublisher.Read(data,"Name") ?? "";
                recordDescription = editDescription = (string)RavenPublisher.Read(data,"Description") ?? "";
                recordOwner = owner;
                selectedId = id;
                recordTarget = go;
                status = "Listing loaded. Edit below the scene list.";
            }
            catch (Exception ex) { status = Clean(ex.GetBaseException().Message); }
            finally { busy = false; if (this) Repaint(); }
        }

        async void SaveListing()
        {
            busy = true;
            try
            {
                var data = await RavenPublisher.Existing(selectedId,recordOwner,CancellationToken.None);
                if (!this || !recordTarget || recordOwner != RavenPublisher.Account(out var user) ||
                    RavenPublisher.Blueprint(recordTarget) != selectedId || RavenPublisher.Pending(data))
                    throw new Exception("The target changed. Reload the listing.");
                if (((string)RavenPublisher.Read(data,"Name") ?? "") != recordName ||
                    ((string)RavenPublisher.Read(data,"Description") ?? "") != recordDescription)
                    throw new Exception("The remote listing changed. Reload it before editing.");
                if (!EditorUtility.DisplayDialog("Update VRChat listing?",user + "\n" + selectedId + "\n" +
                    recordName + " → " + editName.Trim() + "\n" + editDescription,"Save listing","Cancel")) return;
                RavenPublisher.Write(data,"Name",editName.Trim());
                RavenPublisher.Write(data,"Description",editDescription);
                await RavenPublisher.Update("UpdateAvatarInfo",selectedId,data,null,null);
                recordTarget = null;
                status = "Listing saved. Visibility and build unchanged.";
            }
            catch (Exception ex) { status = "Save not confirmed. " + Clean(ex.GetBaseException().Message); }
            finally { busy = false; if (this) Repaint(); }
        }

        static string WorldId(GameObject go)
        {
            var t = RavenPublisher.Find("VRC.Core.PipelineManager");
            var manager = t == null ? null : go.GetComponent(t);
            return manager ? (string)RavenPublisher.Read(manager,"blueprintId") ?? "" : "";
        }

        void WorldPage()
        {
            var scene = SceneManager.GetActiveScene();
            Caption(Row(26),"World · " + scene.name,Paper,15,true);
            Note("Build target · " + EditorUserBuildSettings.activeBuildTarget);
            if (RavenSDK.worldDescriptor == null || RavenSDK.worldApi == null) return;
            var roots = SceneObjects(RavenSDK.worldDescriptor);
            if (roots.Length != 1 || roots[0].gameObject.scene != scene || !roots[0].gameObject.activeInHierarchy)
            {
                Note("Open a single world with one enabled scene descriptor in the active scene.");
                foreach (var c in roots) if (ActionRow("Locate " + c.name)) Locate(c.gameObject);
                return;
            }
            var obj = roots[0].gameObject;
            if (ActionRow("Select scene descriptor")) Locate(obj);
            if (ActionRow("Check world",true))
            {
                var all = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Transform>(true)).ToArray();
                int missing = all.Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
                var spawns = new SerializedObject(roots[0]).FindProperty("spawns");
                int valid = 0;
                if (spawns != null && spawns.isArray)
                    for (int i=0;i<spawns.arraySize;i++) if (spawns.GetArrayElementAtIndex(i).objectReferenceValue) valid++;
                worldReport = $"{all.Length} objects · {missing} missing scripts · {all.Count(t => t.GetComponent<Light>())} lights\n" +
                    (spawns == null ? "Check spawns in the descriptor." : $"{valid} assigned spawns of {spawns.arraySize}.") +
                    "\n" + (scene.isDirty ? "Save scene changes before building." : "Scene saved.");
            }
            if (!string.IsNullOrEmpty(worldReport)) Note(worldReport);
            using (new EditorGUI.DisabledScope(!Connected || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling))
            {
                if (ActionRow("Build local world bundle")) BuildWorld(false);
                using (new EditorGUI.DisabledScope(Application.platform != RuntimePlatform.WindowsEditor ||
                    EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64))
                    if (ActionRow("Build & Test on Windows")) BuildWorld(true);
            }
            if (File.Exists(worldBundle) && ActionRow("Show world bundle")) EditorUtility.RevealInFinder(worldBundle);
            Note("Review capacity, tags, AI disclosure and publishing in the official SDK Builder.");
            if (ActionRow("Open SDK for world publishing")) OpenSdk();
        }

        async void BuildWorld(bool test)
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.isDirty || string.IsNullOrEmpty(scene.path) || SceneManager.sceneCount != 1)
            { status = "Save the world and keep only its scene open."; return; }
            testing = true;
            worldBundle = null;
            try
            {
                var platform = EditorUserBuildSettings.activeBuildTarget;
                await AcquireBuilder(true);
                if (!this || SceneManager.GetActiveScene() != scene || scene.isDirty || SceneManager.sceneCount != 1 ||
                    platform != EditorUserBuildSettings.activeBuildTarget) throw new Exception("Scene or platform changed. Review again.");
                var builder = RavenSDK.Builder(true);
                var api = RavenSDK.worldApi;
                var method = new[] {api}.Concat(api.GetInterfaces()).SelectMany(t => t.GetMethods())
                    .FirstOrDefault(m => m.Name == (test ? "BuildAndTest" : "Build") &&
                        typeof(Task).IsAssignableFrom(m.ReturnType) &&
                        m.GetParameters().All(p => p.IsOptional || p.ParameterType == typeof(CancellationToken)));
                if (method == null) throw new Exception("Use the official world Builder for this SDK version.");
                status = "Building world…";
                var args = method.GetParameters().Select(p => p.ParameterType == typeof(CancellationToken)
                    ? (object)CancellationToken.None : Type.Missing).ToArray();
                var task = (Task)method.Invoke(builder,args);
                await task;
                worldBundle = (task as Task<string>)?.Result;
                status = File.Exists(worldBundle) ? $"World bundle · {new FileInfo(worldBundle).Length / 1048576d:F2} MiB"
                    : "World build finished. Check the SDK panel for details.";
            }
            catch (Exception ex) { status = "World build failed · " + Clean(ex.GetBaseException().Message); }
            finally { ReleasePanel(); testing = false; if (this) Repaint(); }
        }
    }
}
