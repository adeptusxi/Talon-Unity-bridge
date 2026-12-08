using UnityEngine;

namespace TalonBridge.Gaze.Samples
{
    /// <summary>
    /// Moves a marker object to the 2D gaze position reported by
    /// <see cref="GazeWorldPointer2D"/>. The marker keeps its own z, so its
    /// draw order against the rest of the scene does not change.
    /// </summary>
    [AddComponentMenu("Talon Gaze Bridge/Samples/Gaze World Marker 2D")]
    public sealed class GazeWorldMarker2D : MonoBehaviour
    {
        [Tooltip("Pointer supplying the world position. Leave empty to find one.")]
        [SerializeField]
        private GazeWorldPointer2D pointer = null;

        [Tooltip("Object moved to the gaze position. Leave empty to move this one.")]
        [SerializeField]
        private Transform marker = null;

        [Tooltip("Hide the marker unless a collider is under the gaze.")]
        [SerializeField]
        private bool hideWithoutHit = false;

        private Transform Marker => marker != null ? marker : transform;

        private void Awake()
        {
            if (pointer == null)
            {
                pointer = FindAnyObjectByType<GazeWorldPointer2D>();
            }
        }

        private void LateUpdate()
        {
            if (pointer == null)
            {
                return;
            }

            bool show = hideWithoutHit ? pointer.HasWorldHit : pointer.HasWorldPosition;
            SetVisible(show);

            if (!show)
            {
                return;
            }

            Vector3 position = pointer.GazePositionWorld;
            position.z = Marker.position.z;
            Marker.position = position;
        }

        /// <summary>
        /// Toggles the renderers (not the GameObject)
        /// </summary>
        private void SetVisible(bool visible)
        {
            var renderers = Marker.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].enabled = visible;
            }
        }
    }
}
