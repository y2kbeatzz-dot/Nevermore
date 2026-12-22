using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace Nevermore
{
    internal sealed partial class RavenWindow
    {
        string resumeStep = "";

        void RequireDestination(GameObject target, string owner, string id, BuildTarget platform)
        {
            if (!this || !target || target != avatar || platform != EditorUserBuildSettings.activeBuildTarget ||
                owner != RavenPublisher.Account(out _) || string.IsNullOrEmpty(id) || id != RavenPublisher.Blueprint(target))
                throw new InvalidOperationException("Destination changed. Review the avatar, account and platform.");
            var reason = RavenSDK.CheckTarget(target);
            if (reason.Length > 0) throw new InvalidOperationException(reason);
        }

        // A completed file request is not proof that VRChat committed the avatar record.
        // Poll reads only. Never repeat a write on a timeout or a delayed record.
        async Task<bool> ConfirmPending(GameObject target, string id, string owner, BuildTarget platform)
        {
            bool pending = true;
            foreach (int delay in new[] { 550, 1500, 3000, 5000 })
            {
                status = "Waiting for VRChat to confirm " + platform + "…";
                if (this) Repaint();
                await Task.Delay(delay);
                RequireDestination(target, owner, id, platform);
                var record = await RavenPublisher.Existing(id,owner,CancellationToken.None);
                RequireDestination(target, owner, id, platform);
                pending = RavenPublisher.Pending(record);
                if (!pending && PlatformRevision(record,platform).Length > 0)
                {
                    pendingId = null;
                    failedTarget = null;
                    failureDetail = "";
                    lastUpload = DateTime.Now.ToShortTimeString() + "   ·   " + RavenPublisher.Summary(record) + "   ·   " + platform;
                    status = "VRChat confirms the avatar and platform build. Save the scene to keep the ID.";
                    return true;
                }
            }
            if (pending)
            {
                draftId = pendingId = id;
                pendingOwner = owner;
                status = "VRChat still reports this ID as pending. Keep the ID. No second transfer was sent.";
            }
            else
            {
                failedTarget = null;
                pendingId = null;
                status = "The record is no longer pending. Check the platform in Content Manager before sending again.";
            }
            return false;
        }

        // One deliberate attempt. The caller either explicitly chose a retained file or built a new one.
        async Task SendPending(GameObject target, string owner, string id, BuildTarget platform,
            string bundle, string expectedDigest, string image)
        {
            RequireDestination(target,owner,id,platform);
            if (!File.Exists(image) || new FileInfo(image).Length == 0)
                throw new IOException("Select a readable thumbnail.");
            if (string.IsNullOrEmpty(expectedDigest) || !File.Exists(bundle))
                throw new IOException("Missing avatar bundle. Rebuild to resume.");
            string folder = Path.Combine(Application.temporaryCachePath,"Raven-" + Guid.NewGuid().ToString("N"));
            string file = Path.Combine(folder,"avatar.vrca");
            string png = Path.Combine(folder,"thumbnail.png");
            bool submitted = false;
            try
            {
                Directory.CreateDirectory(folder);
                File.Copy(bundle,file);
                File.Copy(image,png);
                if (Digest(file) != expectedDigest || Digest(png) != Digest(image))
                    throw new IOException("Staging verification failed. No data was sent.");
                var data = await RavenPublisher.Existing(id,owner,CancellationToken.None);
                RequireDestination(target,owner,id,platform);
                if (!RavenPublisher.Pending(data))
                {
                    failedTarget = null;
                    pendingId = null;
                    throw new InvalidOperationException("This ID is no longer pending. Check Content Manager before updating.");
                }
                if (!RavenPublisher.SupportsPendingTransfer(data))
                    throw new InvalidOperationException("This SDK does not expose a bundle transfer with a thumbnail. Open the official Builder and keep the same ID.");
                resumeStep = "Sending verified bundle and PNG";
                status = resumeStep;
                fraction = 0;
                submitted = true;
                await RavenPublisher.Update("UpdateAvatarBundle", id, data, file, png, (step, amount) =>
                {
                    if (!string.IsNullOrWhiteSpace(step)) resumeStep = Clean(step);
                    fraction = Mathf.Clamp01(amount > 1 ? amount / 100f : amount);
                    status = resumeStep;
                });
            }
            catch (Exception ex) when (submitted)
            {
                failureDetail = Explain(ex,transferHint,resumeStep);
                try
                {
                    if (await ConfirmPending(target,id,owner,platform)) return;
                    failureDetail += "\n" + status;
                }
                catch (Exception readError) { failureDetail += "\nRecord check failed: " + Clean(readError.GetBaseException().Message); }
                status = "Transfer not confirmed. " + failureDetail;
                return;
            }
            finally
            {
                try
                {
                    File.Delete(file);
                    File.Delete(png);
                    if (Directory.Exists(folder)) Directory.Delete(folder);
                }
                catch (Exception) { Debug.LogWarning("Raven could not clear temporary transfer files."); }
            }
            if (!await ConfirmPending(target,id,owner,platform)) failureDetail = status;
        }
    }
}
