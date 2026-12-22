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

        // Only accept the SDK signature for a named, owned avatar and a specific bundle.
        internal static async Task Update(string operation, string id, object data, string bundle, string thumbnail)
        {
            if (operation != "UpdateAvatarInfo" && operation != "UpdateAvatarBundle") throw new ArgumentException(nameof(operation));
            bool transfer = operation == "UpdateAvatarBundle";
            int count = transfer ? 3 : 2;
            var method = Require(Api + "VRCApi").GetMethods(BindingFlags.Static | BindingFlags.Public).FirstOrDefault(m =>
            {
                var p = m.GetParameters();
                return m.Name == operation && typeof(Task).IsAssignableFrom(m.ReturnType) &&
                    p.Length >= count && p[0].ParameterType == typeof(string) && p[1].ParameterType == data.GetType() &&
                    (!transfer || p[2].ParameterType == typeof(string)) &&
                    p.Skip(count).All(x => x.IsOptional || x.ParameterType == typeof(CancellationToken));
            });
            if (method == null) throw new MissingMethodException("This SDK does not expose " + operation + ". Use the official SDK panel.");
            var args = method.GetParameters().Select(x => x.ParameterType == typeof(CancellationToken) ?
                (object)CancellationToken.None : Type.Missing).ToArray();
            args[0] = id;
            args[1] = data;
            if (transfer)
            {
                args[2] = bundle;
                if (thumbnail != null)
                {
                    var image = method.GetParameters().Skip(3).FirstOrDefault(x => x.ParameterType == typeof(string) &&
                        (x.Name.ToLowerInvariant().Contains("image") || x.Name.ToLowerInvariant().Contains("thumbnail")));
                    if (image == null) throw new MissingMethodException("This SDK cannot resume a thumbnail. Use the regular publish flow.");
                    args[image.Position] = thumbnail;
                }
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
            var failed = events.FirstOrDefault(e => e.Name == "OnSdkUploadError");
            var invalid = events.FirstOrDefault(e => e.Name == "OnSdkBuildError");
            try
            {
                evt?.AddEventHandler(builder, progress);
                success?.AddEventHandler(builder, built);
                build?.AddEventHandler(builder, buildProgress);
                invalid?.AddEventHandler(builder, error);
                failed?.AddEventHandler(builder, error);
                await (Task)method.Invoke(builder, args);
            }
            finally
            {
                evt?.RemoveEventHandler(builder, progress);
                success?.RemoveEventHandler(builder, built);
                build?.RemoveEventHandler(builder, buildProgress);
                failed?.RemoveEventHandler(builder, error);
                invalid?.RemoveEventHandler(builder, error);
            }
        }
    }
}
