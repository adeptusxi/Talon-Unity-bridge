using System;
using System.Collections.Generic;
using UnityEngine;

namespace TalonBridge.Gaze
{
    /// <summary>
    /// Access point for gaze data. Providers register themselves when enabled
    /// and the highest-priority one becomes active, so game code can read gaze
    /// without holding a reference to a specific provider component.
    /// </summary>
    public static class GazeService
    {
        private static readonly List<IGazeProvider> Providers = new List<IGazeProvider>();

        /// <summary>The provider currently supplying gaze, or null.</summary>
        public static IGazeProvider Active { get; private set; }

        public static event Action<IGazeProvider> ActiveProviderChanged;

        /// <summary>Raised for every sample published by the active provider.</summary>
        public static event Action<GazeSample> SampleReceived;

        public static bool HasValidGaze => Active != null && Active.IsValid;

        public static Vector2 GazePositionNormalized =>
            Active != null ? Active.NormalizedPosition : Vector2.zero;

        public static Vector2 GazePositionScreen =>
            Active != null ? Active.ScreenPosition : Vector2.zero;

        public static double LastGazeTimestamp =>
            Active != null ? Active.LastTimestamp : 0d;

        /// <summary>
        /// Seconds since the active provider last received a valid sample.
        /// Infinity when there is no active provider or it has never had a
        /// valid sample. Follows the active provider when it changes.
        /// </summary>
        public static float TimeSinceValidSample =>
            Active != null ? Active.TimeSinceValidSample : float.PositiveInfinity;

        public static GazeSample LastSample =>
            Active != null ? Active.LastSample : default;

        public static IReadOnlyList<IGazeProvider> RegisteredProviders => Providers;

        /// <summary>
        /// True when the active provider supports calibration requests and can
        /// send one now. See <see cref="IGazeCalibration"/>.
        /// </summary>
        public static bool CanRequestCalibration =>
            Active is IGazeCalibration calibration && calibration.CanRequestCalibration;

        /// <summary>
        /// Asks the active provider's tracking software to start calibrating.
        /// Returns false if the active provider does not support it, or the
        /// request could not be sent.
        /// </summary>
        public static bool RequestCalibration()
        {
            return Active is IGazeCalibration calibration && calibration.RequestCalibration();
        }

        public static void Register(IGazeProvider provider)
        {
            if (provider == null || Providers.Contains(provider))
            {
                return;
            }

            Providers.Add(provider);
            SelectActive();
        }

        public static void Unregister(IGazeProvider provider)
        {
            if (provider == null || !Providers.Remove(provider))
            {
                return;
            }

            SelectActive();
        }

        internal static void Publish(IGazeProvider provider, GazeSample sample)
        {
            if (provider == Active)
            {
                SampleReceived?.Invoke(sample);
            }
        }

        private static void SelectActive()
        {
            IGazeProvider best = null;
            for (int i = 0; i < Providers.Count; i++)
            {
                if (best == null || Providers[i].Priority > best.Priority)
                {
                    best = Providers[i];
                }
            }

            if (best == Active)
            {
                return;
            }

            Active = best;
            ActiveProviderChanged?.Invoke(best);
        }

        // Static state survives "enter play mode without domain reload", so it
        // is cleared explicitly on every play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            Providers.Clear();
            Active = null;
            ActiveProviderChanged = null;
            SampleReceived = null;
        }
    }
}
