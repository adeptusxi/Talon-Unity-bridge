using System;

namespace TalonBridge.Gaze
{
    /// <summary>
    /// Optional capability of a gaze provider: asking the tracking software to
    /// run its eye-tracker calibration. A provider that cannot do this does not
    /// implement the interface; game code goes through
    /// <see cref="GazeService.RequestCalibration"/> or checks for it with
    /// <c>provider is IGazeCalibration</c>.
    ///
    /// All members are used on the main thread, and events are raised there.
    /// </summary>
    public interface IGazeCalibration
    {
        /// <summary>
        /// True when a request can be sent now: the provider is enabled and the
        /// tracking software is running.
        /// </summary>
        bool CanRequestCalibration { get; }

        /// <summary>
        /// True from a successful <see cref="RequestCalibration"/> until it is
        /// acknowledged or times out.
        /// </summary>
        bool CalibrationPending { get; }

        /// <summary>
        /// Id of the last request the tracking software acknowledged, or -1 if
        /// none has been.
        /// </summary>
        int LastAcknowledgedCalibration { get; }

        /// <summary>
        /// Asks the tracking software to start calibrating. Returns false, and
        /// sends nothing, when <see cref="CanRequestCalibration"/> is false or
        /// the request could not be sent.
        /// </summary>
        bool RequestCalibration();

        /// <summary>Raised when the tracking software confirms it received a request.</summary>
        event Action CalibrationAcknowledged;

        /// <summary>Raised when a request got no confirmation in time.</summary>
        event Action CalibrationTimedOut;
    }
}
