using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Otval.RetroPS1;

namespace Otval.PostProcessing
{
    /// <summary>
    /// Controls the overall post-processing intensity of the game.
    /// Lerps PS1-style profile parameters and URP Volume overrides
    /// between their base (intensity = 0) and peak (intensity = 1) values.
    /// Also provides a heartbeat screen-pulse effect with dedicated vignette
    /// and chromatic aberration punch.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PostProcessIntensityService : MonoBehaviour
    {
        // ── Inspector refs ──────────────────────────────────────────
        [Header("References")]
        [SerializeField] private PS1StyleProfile ps1Profile;
        [SerializeField] private Volume globalVolume;

        [Header("Intensity")]
        [SerializeField, Range(0f, 1f)] private float intensity;

        // ── PS1 Profile ranges ──────────────────────────────────────
        [Header("PS1 — Dither Strength")]
        [SerializeField] private float ditherStrengthMin = 0.45f;
        [SerializeField] private float ditherStrengthMax = 1f;

        [Header("PS1 — Scanline Strength")]
        [SerializeField] private float scanlineStrengthMin = 0.12f;
        [SerializeField] private float scanlineStrengthMax = 0.5f;

        [Header("PS1 — Color Steps")]
        [SerializeField] private int colorStepsMin = 32;
        [SerializeField] private int colorStepsMax = 3;

        // ── URP Volume ranges ───────────────────────────────────────
        [Header("Volume — Vignette Intensity")]
        [SerializeField] private float vignetteIntensityMin = 0.3f;
        [SerializeField] private float vignetteIntensityMax = 0.5f;

        [Header("Volume — Film Grain Intensity")]
        [SerializeField] private float filmGrainIntensityMin = 0f;
        [SerializeField] private float filmGrainIntensityMax = 1f;

        // ── Heartbeat ───────────────────────────────────────────────
        [Header("Heartbeat Pulse")]
        [Tooltip("How strong the heartbeat pulse is (0 = off, 1 = max).")]
        [SerializeField, Range(0f, 1f)] private float heartbeatIntensity;

        [Tooltip("Heart rate in beats per minute.")]
        [SerializeField, Min(10f)] private float heartbeatBPM = 72f;

        [Tooltip("The heartbeat waveform. X = normalised cycle time (0–1), Y = pulse (0–1).")]
        [SerializeField] private AnimationCurve heartbeatCurve = CreateDefaultHeartbeatCurve();

        [Header("Heartbeat — Extra Vignette Punch")]
        [Tooltip("Extra vignette added on top during heartbeat peak.")]
        [SerializeField] private float heartbeatVignetteAdd = 0.35f;

        [Header("Heartbeat — Chromatic Aberration")]
        [Tooltip("Chromatic aberration intensity at heartbeat peak.")]
        [SerializeField, Range(0f, 1f)] private float heartbeatChromaticAberration = 0.4f;

        [Header("Heartbeat — FOV Punch")]
        [Tooltip("How many degrees the FOV shrinks at heartbeat peak.")]
        [SerializeField] private float heartbeatFOVPunch = 3f;

        // ── Cached overrides ────────────────────────────────────────
        private Vignette vignette;
        private FilmGrain filmGrain;
        private ChromaticAberration chromaticAberration;
        private bool volumeResolved;
        private float heartbeatTimer;
        private float currentPulse;
        private float lastAppliedT = -1f;
        private float lastAppliedPulse = -1f;

        // ── Public API ──────────────────────────────────────────────

        /// <summary>
        /// Current base intensity value in [0, 1].
        /// </summary>
        public float Intensity
        {
            get => intensity;
            set
            {
                intensity = Mathf.Clamp01(value);
                if (heartbeatIntensity <= 0f) ApplyAll(intensity, 0f);
            }
        }

        /// <summary>
        /// How strong the heartbeat pulsing effect is (0 = off, 1 = full).
        /// </summary>
        public float HeartbeatIntensity
        {
            get => heartbeatIntensity;
            set => heartbeatIntensity = Mathf.Clamp01(value);
        }

        /// <summary>
        /// Heart rate in BPM.
        /// </summary>
        public float HeartbeatBPM
        {
            get => heartbeatBPM;
            set => heartbeatBPM = Mathf.Max(10f, value);
        }

        /// <summary>
        /// Current raw pulse value (0–1) within the heartbeat cycle.
        /// Useful for external systems (e.g. Cinemachine FOV extension).
        /// </summary>
        public float CurrentPulse => currentPulse;

        /// <summary>
        /// FOV punch in degrees at peak heartbeat. Read by HeartbeatFOVExtension.
        /// </summary>
        public float HeartbeatFOVPunch
        {
            get => heartbeatFOVPunch;
            set => heartbeatFOVPunch = value;
        }

        /// <summary>
        /// Fires every frame parameters are applied.
        /// Passes the effective intensity (base + heartbeat).
        /// </summary>
        public event Action<float> OnIntensityChanged;

        // ── Singleton-lite for Cinemachine extension access ──────────
        private static PostProcessIntensityService activeInstance;

        /// <summary>
        /// The currently active instance. Used by <see cref="HeartbeatFOVExtension"/>.
        /// </summary>
        public static PostProcessIntensityService ActiveInstance => activeInstance;

        // ── Unity callbacks ─────────────────────────────────────────

        private void OnEnable()
        {
            activeInstance = this;
            ResolveVolumeOverrides();
            heartbeatTimer = 0f;
            currentPulse = 0f;
            ApplyAll(intensity, 0f);
        }

        private void OnDisable()
        {
            if (activeInstance == this) activeInstance = null;

            // Reset chromatic aberration when disabled.
            if (chromaticAberration != null)
            {
                chromaticAberration.intensity.Override(0f);
            }
        }

        private void Update()
        {
            float pulse = 0f;

            if (heartbeatIntensity > 0f)
            {
                float cycleDuration = 60f / Mathf.Max(10f, heartbeatBPM);
                heartbeatTimer += Time.deltaTime;
                if (heartbeatTimer >= cycleDuration)
                {
                    heartbeatTimer -= cycleDuration;
                }

                float normalizedTime = heartbeatTimer / cycleDuration;
                pulse = heartbeatCurve.Evaluate(normalizedTime) * heartbeatIntensity;
            }

            currentPulse = pulse;
            float effective = Mathf.Clamp01(intensity + pulse);

            // Skip redundant work: when the heartbeat is idle and intensity has not changed,
            // the URP volume overrides would be re-applied with the very same values every frame.
            if (Mathf.Approximately(effective, lastAppliedT) && Mathf.Approximately(pulse, lastAppliedPulse)) return;

            ApplyAll(effective, pulse);
        }

        private void OnValidate()
        {
            ResolveVolumeOverrides();
            ApplyAll(intensity, 0f);
        }

        // ── Core logic ──────────────────────────────────────────────

        private void ResolveVolumeOverrides()
        {
            volumeResolved = false;
            vignette = null;
            filmGrain = null;
            chromaticAberration = null;

            if (globalVolume == null || globalVolume.profile == null) return;

            globalVolume.profile.TryGet(out vignette);
            globalVolume.profile.TryGet(out filmGrain);
            globalVolume.profile.TryGet(out chromaticAberration);

            // Auto-add ChromaticAberration override if missing.
            if (chromaticAberration == null && globalVolume.profile != null)
            {
                chromaticAberration = globalVolume.profile.Add<ChromaticAberration>(true);
            }

            volumeResolved = true;
        }

        /// <param name="t">Effective intensity (base + heartbeat contribution).</param>
        /// <param name="pulse">Raw heartbeat pulse (0–1) for heartbeat-only effects.</param>
        private void ApplyAll(float t, float pulse)
        {
            t = Mathf.Clamp01(t);
            lastAppliedT = t;
            lastAppliedPulse = pulse;

            ApplyPS1(t);
            ApplyVolume(t, pulse);

            OnIntensityChanged?.Invoke(t);
        }

        private void ApplyPS1(float t)
        {
            if (ps1Profile == null) return;

            ps1Profile.DitherStrength = Mathf.Lerp(ditherStrengthMin, ditherStrengthMax, t);
            ps1Profile.ScanlineStrength = Mathf.Lerp(scanlineStrengthMin, scanlineStrengthMax, t);
            ps1Profile.ColorSteps = Mathf.RoundToInt(Mathf.Lerp(colorStepsMin, colorStepsMax, t));
        }

        private void ApplyVolume(float t, float pulse)
        {
            if (!volumeResolved)
            {
                ResolveVolumeOverrides();
            }

            if (vignette != null)
            {
                // Base vignette from intensity lerp + extra punch from heartbeat.
                float baseVignette = Mathf.Lerp(vignetteIntensityMin, vignetteIntensityMax, t);
                float extraVignette = pulse * heartbeatVignetteAdd;
                vignette.intensity.Override(Mathf.Clamp01(baseVignette + extraVignette));
            }

            if (filmGrain != null)
            {
                filmGrain.intensity.Override(Mathf.Lerp(filmGrainIntensityMin, filmGrainIntensityMax, t));
            }

            if (chromaticAberration != null)
            {
                // Chromatic aberration only during heartbeat pulses.
                chromaticAberration.intensity.Override(pulse * heartbeatChromaticAberration);
            }
        }

        // ── Heartbeat curve factory ─────────────────────────────────

        /// <summary>
        /// Creates a default double-peak "lub-dub" heartbeat curve
        /// with sharper peaks for more visible pulsing.
        /// </summary>
        private static AnimationCurve CreateDefaultHeartbeatCurve()
        {
            var curve = new AnimationCurve(
                // ── first beat (lub) — strong ──
                new Keyframe(0.00f, 0.0f, 0f, 12f),
                new Keyframe(0.06f, 1.0f, 0f, 0f),
                new Keyframe(0.12f, 0.0f, -12f, 0f),
                // ── second beat (dub) — medium ──
                new Keyframe(0.18f, 0.0f, 0f, 8f),
                new Keyframe(0.23f, 0.7f, 0f, 0f),
                new Keyframe(0.30f, 0.0f, -8f, 0f),
                // ── rest ──
                new Keyframe(1.00f, 0.0f, 0f, 0f)
            );

            curve.preWrapMode = WrapMode.Loop;
            curve.postWrapMode = WrapMode.Loop;

            return curve;
        }
    }
}
