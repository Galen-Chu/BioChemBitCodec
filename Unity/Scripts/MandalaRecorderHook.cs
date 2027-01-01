using UnityEngine;

namespace BioChemBitCodec.Unity
{
    /// <summary>
    /// Fixed-timestep frame-stepping helper for deterministic 60fps MP4 capture with Unity Recorder.
    /// Set Time.captureFramerate = targetFps before starting Unity Recorder so heavy shaders never drop frames.
    /// </summary>
    public sealed class MandalaRecorderHook : MonoBehaviour
    {
        [SerializeField] private int targetFps = 60;
        [SerializeField] private float durationSeconds = 12f;
        [SerializeField] private bool enableCaptureFramerateOnStart = false;

        private int _capturedFrames;
        private bool _reportedEnd;
        private int TotalFrames => Mathf.Max(1, Mathf.RoundToInt(targetFps * durationSeconds));

        private void Start()
        {
            if (enableCaptureFramerateOnStart)
            {
                Time.captureFramerate = targetFps;
                _capturedFrames = 0;
                _reportedEnd = false;
            }
        }

        private void Update()
        {
            if (!enableCaptureFramerateOnStart || _reportedEnd) return;

            _capturedFrames++;
            if (_capturedFrames >= TotalFrames)
            {
                // The capture rate is global and shared with Unity Recorder: clearing it here would make the rest of a
                // longer recording run at an uneven speed. Recorder clears it when it stops, OnDisable does otherwise.
                Debug.Log($"[MandalaRecorderHook] Reached {TotalFrames} frames ({durationSeconds:F1}s @ {targetFps}fps). You can stop recording.");
                _reportedEnd = true;
            }
        }

        private void OnDisable()
        {
            if (enableCaptureFramerateOnStart) Time.captureFramerate = 0;
        }
    }
}
