using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace TalonBridge.Gaze
{
    /// <summary>
    /// Finds where in a 2D scene the player is looking: casts the gaze ray from
    /// the camera against 2D colliders, each tested at its own z, and reports
    /// the nearest one. Works with orthographic and perspective cameras.
    /// </summary>
    [AddComponentMenu("Talon Gaze Bridge/Gaze World Pointer 2D")]
    public sealed class GazeWorldPointer2D : MonoBehaviour
    {
        [Tooltip("Camera the gaze ray is cast from. Leave empty to use Camera.main.")]
        [SerializeField]
        private Camera sourceCamera = null;

        [Tooltip("Provider to read. Leave empty to follow the active provider.")]
        [SerializeField]
        private GazeProviderBase provider = null;

        [Header("Hit Test")]
        [Tooltip("Layers whose 2D colliders the gaze can hit.")]
        [SerializeField]
        private LayerMask layerMask = ~0;

        [Tooltip("How far the gaze ray reaches, in world units, from the camera's near plane.")]
        [SerializeField]
        [Min(0.01f)]
        private float maxDistance = 1000f;

        [Tooltip("Whether trigger colliders can be hit.")]
        [SerializeField]
        private bool includeTriggers = false;

        [Header("Fallback")]
        [Tooltip("World z of the plane used for the gaze position when no collider is hit.")]
        [SerializeField]
        [FormerlySerializedAs("planeZ")]
        private float fallbackPlaneZ = 0f;

        private const float CameraLookupInterval = 1f;

        private readonly List<RaycastHit2D> rayHits = new List<RaycastHit2D>(8);

        private Camera resolvedCamera;
        private float nextCameraLookup;
        private bool warnedNoCamera;

        /// <summary>Raised when the collider under the gaze changes, including to null.</summary>
        public event Action<Collider2D> HitColliderChanged;

        /// <summary>
        /// Latest world position under the gaze: on the hit collider's z, or on
        /// the plane at <see cref="FallbackPlaneZ"/> when nothing is hit. Valid
        /// only while <see cref="HasWorldPosition"/> is true; retains its last
        /// value otherwise.
        /// </summary>
        public Vector3 GazePositionWorld { get; private set; }

        /// <summary>
        /// True when <see cref="GazePositionWorld"/> is current, from a hit or
        /// from the fallback plane. False while gaze is invalid, or when nothing
        /// is hit and the fallback plane is not in front of the camera.
        /// </summary>
        public bool HasWorldPosition { get; private set; }

        /// <summary>True when the gaze ray hit a 2D collider.</summary>
        public bool HasWorldHit { get; private set; }

        /// <summary>
        /// Collider under the gaze, or null: the one nearest the camera along
        /// the gaze ray. Colliders at the same z have no defined order, and
        /// sorting layers are not considered.
        /// </summary>
        public Collider2D HitCollider { get; private set; }

        /// <summary>The gaze ray used this frame.</summary>
        public Ray GazeRay { get; private set; }

        public Camera SourceCamera
        {
            get => sourceCamera != null ? sourceCamera : ResolveCamera();
            set
            {
                sourceCamera = value;
                nextCameraLookup = 0f;
            }
        }

        public LayerMask LayerMask
        {
            get => layerMask;
            set => layerMask = value;
        }

        public float MaxDistance
        {
            get => maxDistance;
            set => maxDistance = Mathf.Max(0.01f, value);
        }

        public bool IncludeTriggers
        {
            get => includeTriggers;
            set => includeTriggers = value;
        }

        public float FallbackPlaneZ
        {
            get => fallbackPlaneZ;
            set => fallbackPlaneZ = value;
        }

        private IGazeProvider Source => provider != null ? provider : GazeService.Active;

        private void OnEnable()
        {
            nextCameraLookup = 0f;
            warnedNoCamera = false;
        }

        private void OnDisable()
        {
            Clear();
        }

        private void Update()
        {
            IGazeProvider source = Source;
            Camera camera = SourceCamera;

            if (camera == null || source == null || !source.IsValid)
            {
                Clear();
                return;
            }

            Ray ray = camera.ScreenPointToRay(source.ScreenPosition);
            GazeRay = ray;

            if (TryFindNearestHit(ray, out Collider2D hit, out Vector3 hitPoint))
            {
                GazePositionWorld = hitPoint;
                HasWorldHit = true;
                HasWorldPosition = true;
                SetCollider(hit);
                return;
            }

            HasWorldHit = false;
            SetCollider(null);

            if (TryIntersectPlane(ray, fallbackPlaneZ, out float enter))
            {
                GazePositionWorld = PointOnPlane(ray, enter, fallbackPlaneZ);
                HasWorldPosition = true;
            }
            else
            {
                // Parallel to the plane, or the plane is behind the camera.
                HasWorldPosition = false;
            }
        }

        /// <summary>
        /// Casts the ray against 2D colliders, each treated as flat at its
        /// Transform's z, and picks the one nearest along the ray.
        /// </summary>
        private bool TryFindNearestHit(Ray ray, out Collider2D nearest, out Vector3 point)
        {
            nearest = null;
            point = default;

            // GetRayIntersection has no contact filter, so triggers are
            // controlled through the global setting for the duration of the
            // query and restored afterwards.
            bool previousHitTriggers = Physics2D.queriesHitTriggers;
            Physics2D.queriesHitTriggers = includeTriggers;
            try
            {
                Physics2D.GetRayIntersection(ray, maxDistance, rayHits, layerMask);
            }
            finally
            {
                Physics2D.queriesHitTriggers = previousHitTriggers;
            }

            float nearestEnter = float.PositiveInfinity;
            float nearestZ = 0f;
            for (int i = 0; i < rayHits.Count; i++)
            {
                Collider2D collider = rayHits[i].collider;
                if (collider == null)
                {
                    continue;
                }

                float z = collider.transform.position.z;
                if (TryIntersectPlane(ray, z, out float enter) && enter < nearestEnter)
                {
                    nearestEnter = enter;
                    nearestZ = z;
                    nearest = collider;
                }
            }

            // Do not keep references to colliders that may be destroyed.
            rayHits.Clear();

            if (nearest == null)
            {
                return false;
            }

            point = PointOnPlane(ray, nearestEnter, nearestZ);
            return true;
        }

        private static bool TryIntersectPlane(Ray ray, float z, out float enter)
        {
            var plane = new Plane(Vector3.forward, new Vector3(0f, 0f, z));
            return plane.Raycast(ray, out enter);
        }

        private static Vector3 PointOnPlane(Ray ray, float enter, float z)
        {
            Vector3 point = ray.GetPoint(enter);
            point.z = z;
            return point;
        }

        /// <summary>
        /// Drops the current hit but keeps the last world position, matching how
        /// providers retain their last valid gaze.
        /// </summary>
        private void Clear()
        {
            HasWorldHit = false;
            HasWorldPosition = false;
            SetCollider(null);
        }

        private void SetCollider(Collider2D collider)
        {
            // Compare by reference in case a collider was destroyed
            if (ReferenceEquals(HitCollider, collider))
            {
                return;
            }

            HitCollider = collider;
            HitColliderChanged?.Invoke(collider);
        }

        /// <summary>
        /// Camera.main, cached while it stays usable. Looked up again when the
        /// cached camera is destroyed or disabled, and at an interval while
        /// there is none, rather than every frame.
        /// </summary>
        private Camera ResolveCamera()
        {
            if (resolvedCamera != null && resolvedCamera.isActiveAndEnabled)
            {
                return resolvedCamera;
            }

            resolvedCamera = null;

            float now = Time.realtimeSinceStartup;
            if (now < nextCameraLookup)
            {
                return null;
            }

            resolvedCamera = Camera.main;
            if (resolvedCamera == null)
            {
                nextCameraLookup = now + CameraLookupInterval;
                if (!warnedNoCamera)
                {
                    warnedNoCamera = true;
                    Debug.LogWarning(
                        "GazeWorldPointer2D has no camera. Tag one MainCamera, or assign one to Source Camera.", this);
                }
            }

            return resolvedCamera;
        }
    }
}
