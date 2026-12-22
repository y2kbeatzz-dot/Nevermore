using System;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace Nevermore
{
    internal sealed partial class RavenWindow
    {
        EditorWindow ownedPanel;
        int panelEpoch;
        bool Connected => !connecting && (session.Ready ||
            (session.Status == RavenSDK.State.PanelClosed && !string.IsNullOrEmpty(session.AccountId)));

        bool RequestPanel()
        {
            ++panelEpoch;
            var prior = RavenSDK.CurrentPanel();
            if (prior) return true;
            if (!RavenSDK.OpenPanel()) return false;
            // Never take ownership of a window which was already present.
            ownedPanel = RavenSDK.CurrentPanel();
            return true;
        }

        void ReleasePanel()
        {
            if (!ownedPanel) return;
            var stamp = ++panelEpoch;
            var window = ownedPanel;
            EditorApplication.delayCall += () =>
            {
                if (stamp != panelEpoch || !window || window != ownedPanel) return;
                ownedPanel = null;
                window.Close();
                if (this) { nextProbe = 0; Repaint(); }
            };
        }

        async Task AcquireBuilder(bool world)
        {
            var expected = session.AccountId;
            if (string.IsNullOrEmpty(expected)) throw new InvalidOperationException("Connect your VRChat account first.");
            ++panelEpoch;
            var current = RavenSDK.ConnectionFor(world);
            if (!current.Ready)
            {
                status = "Starting VRChat builder…";
                await Task.Yield();
                if (!this || !RequestPanel()) throw new InvalidOperationException("Could not start the VRChat builder.");
                double until = EditorApplication.timeSinceStartup + 18;
                do
                {
                    await Task.Delay(150);
                    if (!this) throw new OperationCanceledException();
                    current = RavenSDK.ConnectionFor(world);
                    if (current.Ready || current.Status == RavenSDK.State.Incompatible) break;
                } while (EditorApplication.timeSinceStartup < until);
            }
            if (!current.Ready) throw new InvalidOperationException("Builder unavailable. Use Connect to refresh sign-in. " + current.Detail);
            if (expected != current.AccountId) throw new InvalidOperationException("The account changed. Review again.");
            Focus();
        }

        // Retain only a category from Unity's live SDK messages, never raw request data.
        string transferHint;
        void ObserveTransport(string message, string trace, LogType level)
        {
            if (string.IsNullOrEmpty(message) || message.Length > 16384) return;
            if ((trace ?? "").IndexOf("VRC.",StringComparison.OrdinalIgnoreCase) < 0 &&
                message.IndexOf("VRC",StringComparison.OrdinalIgnoreCase) < 0 &&
                message.IndexOf("upload",StringComparison.OrdinalIgnoreCase) < 0) return;
            var hint = Classify(message);
            if (hint.Length != 0) transferHint = hint;
        }

        static string Classify(string message)
        {
            var t = (message ?? "").ToLowerInvariant();
            if (t.Contains("unauthorized") || t.Contains("401 unauthorized")) return "Session rejected. Sign in again before retrying.";
            if (t.Contains("forbidden") || t.Contains("accessdenied")) return "Access denied. Check ownership and upload permission.";
            if (t.Contains("too many requests") || t.Contains("rate limit")) return "Rate limited. Wait before trying again.";
            if (t.Contains("too large") || t.Contains("size limit")) return "Size limit reported. Check compressed and uncompressed size for the selected platform.";
            if (t.Contains("already uploaded") || t.Contains("identical file")) return "Duplicate file reported. Verify the platform build before resending.";
            if (t.Contains("timed out") || t.Contains("timeout") || t.Contains("connection reset") ||
                t.Contains("could not resolve host")) return "Connection interrupted. Check connectivity and the remote record.";
            if (t.Contains("certificate") || t.Contains("ssl error")) return "TLS error. Check the system clock and network.";
            if (t.Contains("service unavailable") || t.Contains("bad gateway")) return "Service unavailable. Check VRChat status before retrying.";
            return "";
        }

        static string PlatformRevision(object data, BuildTarget platform)
        {
            try
            {
                string key = platform == BuildTarget.Android ? "android" : platform == BuildTarget.iOS ? "ios" : "standalonewindows";
                var packages = RavenPublisher.Read(data,"UnityPackages") as System.Collections.IEnumerable;
                if (packages == null) return "";
                int newest = -1;
                foreach (var entry in packages)
                {
                    if (!string.Equals(Convert.ToString(RavenPublisher.Read(entry,"Platform")),key,StringComparison.OrdinalIgnoreCase)) continue;
                    newest = Math.Max(newest,Convert.ToInt32(RavenPublisher.Read(entry,"AssetVersion")));
                }
                return newest >= 0 ? newest.ToString() : "";
            }
            catch (Exception) { return ""; }
        }

        async Task<string> VerifyTransfer(GameObject target, string owner, string originalId,
            BuildTarget platform, string prior, bool first)
        {
            if (!this || !target || string.IsNullOrEmpty(owner)) return "Check the destination before retrying.";
            try
            {
                var id = RavenPublisher.Blueprint(target);
                if (string.IsNullOrEmpty(id)) return "No linked ID. Check Content Manager for a new record before creating another.";
                if ((originalId.Length > 0 && id != originalId) || owner != RavenPublisher.Account(out _))
                    return "Account or blueprint changed. Review the destination.";
                status = "Checking the remote record…";
                Repaint();
                await Task.Delay(1200);
                if (!this || !target || owner != RavenPublisher.Account(out _)) return "Check the account in Content Manager.";
                var record = await RavenPublisher.Existing(id,owner,System.Threading.CancellationToken.None);
                if (!this || !target || target != avatar || id != RavenPublisher.Blueprint(target)) return "Target changed. Check Content Manager.";
                var now = PlatformRevision(record,platform);
                if (RavenPublisher.Pending(record))
                {
                    draftId = pendingId = id;
                    pendingOwner = owner;
                    return "ID reserved. Keep it attached and choose Repair pending upload after reviewing the thumbnail.";
                }
                pendingId = null;
                if (first || (prior.Length > 0 && now.Length > 0 && now != prior))
                {
                    failedTarget = null;
                    return "The remote record changed. Check Content Manager before uploading again.";
                }
                return now.Length > 0 ? "Remote platform revision " + now + ". Check Content Manager before retrying." :
                    "The record exists. The latest platform upload could not be verified.";
            }
            catch (Exception) { return "Remote check unavailable. Keep the ID and check Content Manager before retrying."; }
        }
    }
}
