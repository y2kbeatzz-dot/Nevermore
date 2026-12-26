using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Nevermore
{
    // Only public SDK members are resolved. Worlds-only and plain Unity projects can load the editor.
    internal static class RavenPublisher
    {
        const string Api = "VRC.SDKBase.Editor.Api.";
        static readonly Dictionary<string, Type> resolved = new Dictionary<string, Type>();
        internal static Type Find(string name)
        {
            if (!resolved.TryGetValue(name, out var type))
                resolved[name] = type = AppDomain.CurrentDomain.GetAssemblies()
                    .Select(a => a.GetType(name)).FirstOrDefault(t => t != null);
            return type;
        }

        static Type Require(string name) => Find(name) ??
            throw new InvalidOperationException("Missing " + name + ". Check the installed VRChat SDK.");

        internal static object Read(object obj, string key)
        {
            if (obj == null) return null;
            var t = obj as Type ?? obj.GetType();
            var instance = obj is Type ? null : obj;
            var prop = t.GetProperty(key);
            if (prop != null) return prop.GetValue(instance);
            var field = t.GetField(key);
            if (field != null) return field.GetValue(instance);
            throw new MissingMemberException(t.FullName, key);
        }

        internal static void Write(object obj, string key, object value)
        {
            var t = obj.GetType();
            var p = t.GetProperty(key);
            if (p != null) { p.SetValue(obj, value); return; }
            var f = t.GetField(key);
            if (f == null) throw new MissingMemberException(t.FullName, key);
            f.SetValue(obj, value);
        }

        internal static string Blueprint(GameObject target)
        {
            var type = Require("VRC.Core.PipelineManager");
            var managers = target.GetComponents(type);
            if (managers.Length > 1) throw new InvalidOperationException("Multiple Pipeline Managers on avatar.");
            if (managers.Length == 0) return "";
            var id = (string)Read(managers[0], "blueprintId") ?? "";
            if (id != "" && (!id.StartsWith("avtr_", StringComparison.Ordinal) ||
                !Guid.TryParseExact(id.Substring(5), "D", out _)))
                throw new InvalidOperationException("Invalid avatar ID. Review Pipeline Manager.");
            return id;
        }

        internal static string Account(out string display)
        {
            var user = Read(Require("VRC.Core.APIUser"), "CurrentUser");
            if (user == null) throw new InvalidOperationException("Sign in through the VRChat SDK panel first.");
            display = (string)Read(user, "displayName");
            var id = (string)Read(user, "id");
            if (string.IsNullOrEmpty(id)) throw new InvalidOperationException("SDK session unavailable.");
            return id;
        }

        internal static async Task<object> Existing(string id, string account, CancellationToken token)
        {
            var get = Require(Api + "VRCApi").GetMethods(BindingFlags.Public | BindingFlags.Static)
                .FirstOrDefault(m => m.Name == "GetAvatar" && m.GetParameters().Length > 0 &&
                    m.GetParameters()[0].ParameterType == typeof(string) &&
                    m.GetParameters().Skip(1).All(p => p.ParameterType == typeof(bool) ||
                        p.ParameterType == typeof(CancellationToken) || p.IsOptional));
            if (get == null) throw new MissingMethodException("SDK GetAvatar unavailable.");
            var args = get.GetParameters().Select(p => p.Position == 0 ? (object)id :
                p.ParameterType == typeof(bool) ? (object)true :
                p.ParameterType == typeof(CancellationToken) ? (object)token : Type.Missing).ToArray();
            var fetch = (Task)get.Invoke(null, args);
            await fetch;
            var data = Read(fetch, "Result");
            if ((string)Read(data, "ID") != id || (string)Read(data, "AuthorId") != account)
                throw new InvalidOperationException("Could not verify ownership. Check the account and avatar ID.");
            return data;
        }

        internal static bool Pending(object data)
        {
            try { return Read(data, "PendingUpload") is bool pending && pending; }
            catch (MissingMemberException) { return false; }
        }

        internal static string Summary(object data) =>
            (string)Read(data, "Name") + "  ·  " + (string)Read(data, "ReleaseStatus");

        internal static object Draft(string title, string description, List<string> tags)
        {
            var data = Activator.CreateInstance(Require(Api + "VRCAvatar"));
            Write(data, "Name", title);
            Write(data, "Description", description);
            Write(data, "ReleaseStatus", "private");
            Write(data, "Tags", tags);
            return data;
        }

        internal static MethodInfo UploadMethod(Type api)
        {
            var record = Require(Api + "VRCAvatar");
            var types = new[] { api }.Concat(api.GetInterfaces()).ToArray();
            return types.SelectMany(t => t.GetMethods()).FirstOrDefault(m =>
            {
                var p = m.GetParameters();
                return m.Name == "BuildAndUpload" && typeof(Task).IsAssignableFrom(m.ReturnType) &&
                    p.Length >= 3 && p[0].ParameterType == typeof(GameObject) && p[1].ParameterType == record &&
                    p[2].ParameterType == typeof(string) && p.Skip(3).All(x => x.IsOptional || x.ParameterType == typeof(CancellationToken));
            });
        }

        static ParameterInfo ImageParameter(MethodInfo method) =>
            method.GetParameters().Skip(3).FirstOrDefault(p => p.ParameterType == typeof(string) &&
                ((p.Name ?? "").IndexOf("image", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 (p.Name ?? "").IndexOf("thumbnail", StringComparison.OrdinalIgnoreCase) >= 0));

        static MethodInfo UpdateMethod(string operation, Type record, bool needsImage)
        {
            bool transfer = operation == "UpdateAvatarBundle";
            int count = transfer ? 3 : 2;
            return Require(Api + "VRCApi").GetMethods(BindingFlags.Static | BindingFlags.Public)
                .Where(m => m.Name == operation && typeof(Task).IsAssignableFrom(m.ReturnType))
                .Where(m =>
                {
                    var p = m.GetParameters();
                    if (p.Length < count || p[0].ParameterType != typeof(string) || p[1].ParameterType != record ||
                        (transfer && p[2].ParameterType != typeof(string))) return false;
                    var image = transfer ? ImageParameter(m) : null;
                    if (needsImage && image == null) return false;
                    return p.Skip(count).All(x => x.IsOptional || x.ParameterType == typeof(CancellationToken) ||
                        (image != null && x.Position == image.Position) || (transfer && x.ParameterType == typeof(Action<string,float>)));
                }).OrderByDescending(m => m.GetParameters().Any(p => p.ParameterType == typeof(Action<string,float>)))
                .FirstOrDefault();
        }

        // 3.11 reserves an ID before build. Finish that record with its existing ID.
        // Matches the public six-argument call in VRCSdkControlPanelAvatarBuilder.Upload.
        static MethodInfo FinishMethod(Type record)
        {
            var signature = new[] { typeof(string), record, typeof(string), typeof(string),
                typeof(Action<string,float>), typeof(CancellationToken) };
            var method = Require(Api + "VRCApi").GetMethod("CreateNewAvatar",
                BindingFlags.Public | BindingFlags.Static, null, signature, null);
            return method != null && typeof(Task).IsAssignableFrom(method.ReturnType) ? method : null;
        }

        internal static bool SupportsPendingTransfer(object data) =>
            FinishMethod(data.GetType()) != null || UpdateMethod("UpdateAvatarBundle",data.GetType(),true) != null;

        internal static async Task FinishPending(string id, object data, string bundle, string png,
            Action<string,float> progress)
        {
            if (string.IsNullOrWhiteSpace(id) || (string)Read(data,"ID") != id || !Pending(data))
                throw new InvalidOperationException("Check the reserved ID again before sending.");
            var finish = FinishMethod(data.GetType());
            if (finish == null)
            {
                await Update("UpdateAvatarBundle",id,data,bundle,png,progress);
                return;
            }
            // Never fall through to a second transfer after a write.
            await (Task)finish.Invoke(null, new object[] { id,data,bundle,png,progress,CancellationToken.None });
        }

        internal static async Task Update(string operation, string id, object data, string bundle, string thumbnail,
            Action<string,float> progress = null)
        {
            if (operation != "UpdateAvatarInfo" && operation != "UpdateAvatarBundle") throw new ArgumentException(nameof(operation));
            var method = UpdateMethod(operation,data.GetType(),thumbnail != null);
            if (method == null) throw new MissingMethodException("This SDK cannot perform this transfer. Use the official Builder with the same blueprint ID.");
            var args = method.GetParameters().Select(x => x.ParameterType == typeof(CancellationToken) ?
                (object)CancellationToken.None : x.ParameterType == typeof(Action<string,float>) ?
                (object)(progress ?? new Action<string,float>((_,value) => { })) : Type.Missing).ToArray();
            args[0] = id;
            args[1] = data;
            if (operation == "UpdateAvatarBundle")
            {
                args[2] = bundle;
                var image = ImageParameter(method);
                if (image != null) args[image.Position] = thumbnail;
            }
            await (Task)method.Invoke(null,args);
        }

        internal static async Task Send(GameObject target, object data, string path, CancellationToken token,
            EventHandler<(string, float)> progress, EventHandler<string> buildProgress, EventHandler<string> error, EventHandler<string> built)
        {
            var api = Require("VRC.SDK3A.Editor.IVRCSdkAvatarBuilderApi");
            var builder = RavenSDK.Builder();
            var types = new[] { api }.Concat(api.GetInterfaces()).ToArray();
            var method = UploadMethod(api);
            if (method == null) throw new MissingMethodException("Unsupported BuildAndUpload signature. Use the official SDK panel.");
            var args = method.GetParameters().Select(p => p.ParameterType == typeof(CancellationToken) ?
                (object)token : Type.Missing).ToArray();
            args[0] = target;
            args[1] = data;
            args[2] = path;
            var evt = types.SelectMany(t => t.GetEvents()).FirstOrDefault(e =>
                e.Name == "OnSdkUploadProgress" && e.EventHandlerType == progress.GetType());
            var events = types.SelectMany(t => t.GetEvents()).Where(e => e.EventHandlerType == typeof(EventHandler<string>)).ToArray();
            var build = events.FirstOrDefault(e => e.Name == "OnSdkBuildProgress");
            var success = events.FirstOrDefault(e => e.Name == "OnSdkBuildSuccess");
            var uploaded = events.FirstOrDefault(e => e.Name == "OnSdkUploadSuccess");
            string confirmedId = null;
            EventHandler<string> confirm = (_, id) => confirmedId = id;
            var failed = events.FirstOrDefault(e => e.Name == "OnSdkUploadError");
            var invalid = events.FirstOrDefault(e => e.Name == "OnSdkBuildError");
            try
            {
                uploaded?.AddEventHandler(builder, confirm);
                evt?.AddEventHandler(builder, progress);
                success?.AddEventHandler(builder, built);
                build?.AddEventHandler(builder, buildProgress);
                invalid?.AddEventHandler(builder, error);
                failed?.AddEventHandler(builder, error);
                await (Task)method.Invoke(builder, args);
                if (uploaded != null && (string.IsNullOrEmpty(confirmedId) || confirmedId != Blueprint(target)))
                    throw new InvalidOperationException("SDK did not confirm this blueprint. Check dry run and upload status before retrying.");
            }
            finally
            {
                uploaded?.RemoveEventHandler(builder, confirm);
                evt?.RemoveEventHandler(builder, progress);
                success?.RemoveEventHandler(builder, built);
                build?.RemoveEventHandler(builder, buildProgress);
                failed?.RemoveEventHandler(builder, error);
                invalid?.RemoveEventHandler(builder, error);
            }
        }
    }
}
