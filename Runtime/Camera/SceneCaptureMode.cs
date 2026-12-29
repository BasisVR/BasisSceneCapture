using Basis.HandheldCameraSystem;
using UnityEngine;
namespace Basis.Capture
{
    /// <summary>
    /// The scene capture on the handheld camera's own screen: the shutter starts and stops the same take as the
    /// settings page, with the options last chosen there. <see cref="SceneCaptureOnCamera"/> offers it only while
    /// this player may record. It never counts as busy, as photos and videos can be taken during a take.
    /// </summary>
    public sealed class SceneCaptureMode : CaptureMode
    {
        public const string ModeName = "SceneCapture";
        private const string IconPath = "BasisCapture/SceneCapture";
        private Sprite icon;
        public SceneCaptureMode()
        {
            AddFeature(CaptureModes.Selfie);
            AddFeature(CaptureModes.Flight);
            AddFeature(CaptureModes.Grid);
        }
        public override string Name => ModeName;
        public override int Order => 30;
        public override bool Records => true;
        public override FocusableButtonState ButtonState
        {
            get
            {
                if (icon == null)
                {
                    icon = Resources.Load<Sprite>(IconPath);
                }
                return new FocusableButtonState { labelKey = "settings.developer.capture.title", sprite = icon };
            }
        }
        public override void PrimaryAction(BasisHandHeldCamera camera) => BasisCapture.Toggle();
        public override bool IsSaving(BasisHandHeldCamera camera)
        {
            BasisCaptureSession take = BasisCaptureSession.Current;
            return take != null && take.State == BasisCaptureSession.SessionState.Finalizing && !take.options.peerMode;
        }
        /// <summary>A new take may start while the last one is saved, as on the settings page, but not while this player is recorded for someone else.</summary>
        public override bool CanUsePrimary(BasisHandHeldCamera camera) => BasisCapture.Recording || BasisCaptureSession.Current == null || BasisCaptureSession.Current.State != BasisCaptureSession.SessionState.Recording;
        public override bool TryGetProgress(BasisHandHeldCamera camera, out float seconds, out float fraction)
        {
            seconds = 0f;
            fraction = 0f;
            if (!BasisCapture.Recording)
            {
                return false;
            }
            BasisCaptureSession take = BasisCaptureSession.Current;
            float limit = take.options.maxSeconds;
            seconds = limit > 0f ? Mathf.Max(0f, limit - (float)take.Elapsed) : (float)take.Elapsed;
            fraction = limit > 0f ? Mathf.Clamp01(seconds / limit) : 1f;
            return true;
        }
    }
}
