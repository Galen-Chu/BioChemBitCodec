using UnityEngine;

namespace BioChemBitCodec.Unity
{
    /// <summary>
    /// Fixed-timestep frame-stepping helper for deterministic 60fps MP4 capture with Unity Recorder.
    /// Set Time.captureFramerate = targetFps before starting Unity Recorder so heavy shaders never drop frames.
    /// </summary>
    public sealed class MandalaRecorderHook : MonoBehaviour
    {
        [SerializeField] private CodonMandalaController controller;
        [SerializeField] private int targetFps = 60;
        [SerializeField] private float durationSeconds = 12f;
        [SerializeField] private bool enableCaptureFramerateOnStart = false;

        private int _capturedFrames;
        private int TotalFrames => Mathf.Max(1, Mathf.RoundToInt(targetFps * durationSeconds));

        private void Start()
        {
            if (enableCaptureFramerateOnStart)
            {
                Time.captureFramerate = targetFps;
                _capturedFrames = 0;
            }
        }

        private void Update()
        {
            if (!enableCaptureFramerateOnStart || controller == null) return;

            _capturedFrames++;
            if (_capturedFrames >= TotalFrames)
            {
                Debug.Log($"[MandalaRecorderHook] Reached {TotalFrames} frames ({durationSeconds:F1}s @ {targetFps}fps).");
                Time.captureFramerate = 0;
                enableCaptureFramerateOnStart = false;
            }
        }

        private void OnDisable()
        {
            Time.captureFramerate = 0;
        }
    }
}
