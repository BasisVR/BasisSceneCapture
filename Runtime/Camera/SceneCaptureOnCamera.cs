using Basis.BasisUI;
using Basis.HandheldCameraSystem;
using UnityEngine;
[assembly: UnityEngine.Scripting.AlwaysLinkAssembly]
namespace Basis.Capture
{
    /// <summary>
    /// Puts <see cref="SceneCaptureMode"/> on every handheld camera while its setting is on and this player may record,
    /// and takes it off when that ends. A running take keeps it. A take goes on when the camera is put away, so a notification then says so and can stop it.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class SceneCaptureOnCamera
    {
        private static readonly SceneCaptureMode mode = new SceneCaptureMode();
        private static BasisNotification notice;
        private static int cameras;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            notice = null;
            cameras = 0;
            BasisCaptureNetwork.Changed -= Refresh;
            BasisCaptureNetwork.Changed += Refresh;
            BasisCaptureSession.Changed -= OnTakeChanged;
            BasisCaptureSession.Changed += OnTakeChanged;
            BasisSettingsDefaults.ShowSceneCaptureButton.OnChanged -= OnShownChanged;
            BasisSettingsDefaults.ShowSceneCaptureButton.OnChanged += OnShownChanged;
            CameraExtensions.Add("com.basis.capture", () => new Watcher());
            Refresh();
        }
        private static void OnTakeChanged(BasisCaptureSession take) => Refresh();
        private static void OnShownChanged(bool shown) => Refresh();
        private static bool Offered => CaptureModes.Find(SceneCaptureMode.ModeName) != null;
        private static void Refresh()
        {
            bool shown = Offered, offered = (BasisSettingsDefaults.ShowSceneCaptureButton.RawValue && BasisCaptureNetwork.RecordingOffered) || (shown && BasisCapture.Recording);
            if (offered != shown)
            {
                if (offered)
                {
                    CaptureModes.AddMode(mode);
                }
                else
                {
                    CaptureModes.RemoveMode(SceneCaptureMode.ModeName);
                }
            }
            if (!BasisCapture.Recording)
            {
                DropNotice();
            }
        }
        private static void DropNotice()
        {
            BasisNotification dropped = notice;
            notice = null;
            BasisNotificationCenter.Dismiss(dropped);
        }
        private static void ShowNotice()
        {
            if (!BasisCapture.Recording || !Offered || cameras > 0 || (notice != null && notice.Status == BasisNotificationStatus.Pending))
            {
                return;
            }
            notice = BasisNotificationCenter.AddPending(Title, Recording, AddressableAssets.Sprites.Information, AskToStop);
        }
        private static void AskToStop()
        {
            notice = null;
            BasisMainMenu.Open();
            if (!BasisMainMenu.Instance || (BasisMainMenu.Instance.Dialogue && !BasisMainMenu.Instance.Dialogue.IsReleased))
            {
                ShowNotice();
                return;
            }
            bool stop = false;
            BasisMenuDialoguePanel panel = BasisMenuDialoguePanel.CreateNew(Title, Recording, BasisLocalization.Get("settings.developer.capture.stop"), BasisLocalization.Get("ui.cancel"), accepted => stop = accepted, false, BasisPanelSeverity.None, BasisNotificationCategory.System);
            if (panel == null)
            {
                ShowNotice();
                return;
            }
            BasisMainMenu.Instance.Dialogue = panel;
            panel.CaptureOnClose = false;
            panel.OnInstanceReleased += () =>
            {
                if (stop)
                {
                    BasisCapture.Stop();
                }
                else
                {
                    ShowNotice();
                }
            };
        }
        private static string Title => BasisLocalization.Get("settings.developer.capture.title");
        private static string Recording => BasisLocalization.Get("settings.developer.capture.status.recording");
        private sealed class Watcher : CameraExtension
        {
            protected override void OnAttached()
            {
                cameras++;
                DropNotice();
                Refresh();
                if (BasisCapture.Recording && Offered)
                {
                    Camera.SetCaptureMode(mode);
                }
            }
            protected override void OnDetached()
            {
                cameras--;
                ShowNotice();
            }
        }
    }
}
