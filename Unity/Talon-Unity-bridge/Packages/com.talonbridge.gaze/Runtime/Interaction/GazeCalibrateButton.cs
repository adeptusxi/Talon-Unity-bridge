using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TalonBridge.Gaze
{
    /// <summary>
    /// Makes a uGUI <see cref="Button"/> start the eye-tracker calibration of
    /// the gaze provider (Talon's calibration, with <c>UdpGazeProvider</c>).
    ///
    /// Clicking the button calls <see cref="Request"/>. To trigger it by dwell
    /// as well, add a <see cref="GazeInteractable"/> and point its Activated
    /// event at <see cref="Request"/>; a mouse click is the dependable choice
    /// when gaze is badly calibrated.
    /// </summary>
    [AddComponentMenu("Talon Gaze Bridge/Gaze Calibrate Button")]
    [RequireComponent(typeof(Button))]
    public sealed class GazeCalibrateButton : MonoBehaviour
    {
        private const float StateCheckInterval = 0.25f;

        [Tooltip("Provider to calibrate. Leave empty to use the active provider.")]
        [SerializeField]
        private GazeProviderBase provider = null;

        [Tooltip("Make the button non-interactable while calibration cannot be " +
                 "requested (unsupported provider, Talon not running) or a " +
                 "request is waiting for Talon to confirm it.")]
        [SerializeField]
        private bool disableWhenUnavailable = true;

        [Tooltip("Raised when a request was sent.")]
        [SerializeField]
        private UnityEvent onRequested = new UnityEvent();

        [Tooltip("Raised when Talon confirmed it received the request.")]
        [SerializeField]
        private UnityEvent onAcknowledged = new UnityEvent();

        [Tooltip("Raised when Talon did not confirm the request in time.")]
        [SerializeField]
        private UnityEvent onTimedOut = new UnityEvent();

        private Button button;
        private IGazeCalibration subscribed;
        private bool disabledByThis;
        private float nextStateCheck;

        public UnityEvent Requested => onRequested;

        public UnityEvent Acknowledged => onAcknowledged;

        public UnityEvent TimedOut => onTimedOut;

        /// <summary>Provider to calibrate; null follows the active provider.</summary>
        public GazeProviderBase Provider
        {
            get => provider;
            set
            {
                provider = value;
                nextStateCheck = 0f;
            }
        }

        /// <summary>The calibration target now in use, or null if there is none.</summary>
        public IGazeCalibration Target =>
            provider != null ? provider as IGazeCalibration : GazeService.Active as IGazeCalibration;

        /// <summary>True when a request would be sent now.</summary>
        public bool IsAvailable
        {
            get
            {
                IGazeCalibration target = Target;
                return target != null && target.CanRequestCalibration && !target.CalibrationPending;
            }
        }

        private void OnEnable()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(OnClick);
            nextStateCheck = 0f;
            UpdateState();
        }

        private void OnDisable()
        {
            if (button != null)
            {
                button.onClick.RemoveListener(OnClick);
                if (disabledByThis)
                {
                    button.interactable = true;
                }
            }

            disabledByThis = false;
            Subscribe(null);
        }

        private void Update()
        {
            if (Time.unscaledTime < nextStateCheck)
            {
                return;
            }

            UpdateState();
        }

        /// <summary>
        /// Sends a calibration request. Returns false, and raises nothing, when
        /// none could be sent.
        /// </summary>
        public bool Request()
        {
            IGazeCalibration target = Target;
            Subscribe(target);
            if (target == null || target.CalibrationPending || !target.RequestCalibration())
            {
                return false;
            }

            onRequested.Invoke();
            UpdateState();
            return true;
        }

        private void OnClick()
        {
            Request();
        }

        private void UpdateState()
        {
            nextStateCheck = Time.unscaledTime + StateCheckInterval;
            Subscribe(Target);

            if (!disableWhenUnavailable)
            {
                if (disabledByThis)
                {
                    button.interactable = true;
                    disabledByThis = false;
                }

                return;
            }

            bool available = IsAvailable;
            if (!available && button.interactable)
            {
                button.interactable = false;
                disabledByThis = true;
            }
            else if (available && disabledByThis)
            {
                button.interactable = true;
                disabledByThis = false;
            }
        }

        private void Subscribe(IGazeCalibration target)
        {
            if (ReferenceEquals(target, subscribed))
            {
                return;
            }

            if (subscribed != null)
            {
                subscribed.CalibrationAcknowledged -= OnAcknowledged;
                subscribed.CalibrationTimedOut -= OnTimedOut;
            }

            subscribed = target;

            if (subscribed != null)
            {
                subscribed.CalibrationAcknowledged += OnAcknowledged;
                subscribed.CalibrationTimedOut += OnTimedOut;
            }
        }

        private void OnAcknowledged()
        {
            onAcknowledged.Invoke();
            UpdateState();
        }

        private void OnTimedOut()
        {
            onTimedOut.Invoke();
            UpdateState();
        }
    }
}
