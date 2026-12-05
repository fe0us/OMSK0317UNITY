using UnityEngine;

namespace OmskMetroRoute
{
    [DisallowMultipleComponent]
    public sealed class EyePosterTracking : MonoBehaviour
    {
        public Transform target;
        [SerializeField] private bool trackingActive;
        [SerializeField, Min(.1f)] private float travelSpeed = 1.65f;
        private bool sliding;
        private Vector3 restPosition;
        [SerializeField, Min(0.01f)] private float response = 14f;
        [SerializeField] private Transform left;
        [SerializeField] private Transform right;
        [SerializeField] private Transform leftHome;
        [SerializeField] private Transform rightHome;
        [SerializeField] private Transform rightAxis;
        [SerializeField] private Transform upAxis;
        [SerializeField] private Transform frontAxis;

        private Vector3 posterRight;
        private Vector3 posterUp;
        private Vector3 posterFront;
        [SerializeField] private AudioClip slidingRustle;
        private AudioSource rustleEmitter;
        private float nextRustle;
        private Camera mainCamera;

        public void SetTracking(bool active, bool slide = false)
        {
            trackingActive = active;
            sliding = slide;
            nextRustle = 0f;
            if (rustleEmitter != null)
                rustleEmitter.Stop();
            transform.position = restPosition;
            left.position = leftHome.position;
            right.position = rightHome.position;
        }

        public void Bind(Transform leftPupil, Transform rightPupil, Transform leftCenter,
            Transform rightCenter, Transform horizontal, Transform vertical, Transform forward)
        {
            left = leftPupil;
            right = rightPupil;
            leftHome = leftCenter;
            rightHome = rightCenter;
            rightAxis = horizontal;
            upAxis = vertical;
            frontAxis = forward;
        }

        private void Awake()
        {
            if (left == null || right == null || leftHome == null || rightHome == null ||
                rightAxis == null || upAxis == null || frontAxis == null)
            {
                enabled = false;
                return;
            }

            restPosition = transform.position;
            if (slidingRustle != null)
                rustleEmitter = MetroAudioEmitter.Create(transform, "Шорох плаката", .65f, 7f);
            posterRight = transform.InverseTransformPoint(rightAxis.position).normalized;
            posterUp = transform.InverseTransformPoint(upAxis.position).normalized;
            posterFront = transform.InverseTransformPoint(frontAxis.position).normalized;
        }

        private void LateUpdate()
        {
            Transform viewer = target;
            if (viewer == null && (trackingActive || sliding))
            {
                if (mainCamera == null || !mainCamera.isActiveAndEnabled)
                    mainCamera = Camera.main;
                if (mainCamera != null)
                    viewer = mainCamera.transform;
            }

            bool follow = trackingActive && viewer != null;
            if (sliding && viewer != null && Time.deltaTime > 0f)
            {
                // Both turns start outside this stretch. Leave clearance for the frame.
                float destination = Mathf.Clamp(viewer.position.z, -10.3f, 11.25f);
                float previousZ = transform.position.z;
                float z = Mathf.MoveTowards(previousZ, destination, travelSpeed * Time.deltaTime);
                // Pass in front of the projecting kiosk, then ease back towards the wall.
                float clearance = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(2.1f,3.55f,z))
                                * Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(10.7f,9.3f,z));
                transform.position = new Vector3(restPosition.x + 1.03f * clearance, restPosition.y, z);
                if (rustleEmitter != null && !Mathf.Approximately(previousZ, z) &&
                    Time.time >= nextRustle && (viewer.position - transform.position).sqrMagnitude < 30f)
                {
                    rustleEmitter.PlayOneShot(slidingRustle, .29f);
                    nextRustle = Time.time + slidingRustle.length + .35f;
                }
            }
            Vector3 localViewer = follow ? transform.InverseTransformPoint(viewer.position) : Vector3.zero;
            float blend = 1f - Mathf.Exp(-response * Time.deltaTime);

            PositionPupil(left, leftHome, localViewer, follow, blend);
            PositionPupil(right, rightHome, localViewer, follow, blend);
        }

        private void PositionPupil(Transform pupil, Transform home, Vector3 viewer, bool follow, float blend)
        {
            Vector3 center = transform.InverseTransformPoint(home.position);
            Vector3 destination = center;
            float depth = Vector3.Dot(viewer, posterFront);
            if (follow && depth > 0.02f)
            {
                Vector3 aim = viewer - center;
                float scale = 1f / Mathf.Max(depth, 0.2f);
                float horizontal = Mathf.Clamp(Vector3.Dot(aim, posterRight) * 0.092f * scale, -0.063f, 0.063f);
                float vertical = Mathf.Clamp(Vector3.Dot(aim, posterUp) * 0.041f * scale, -0.009f, 0.009f);
                destination += posterRight * horizontal + posterUp * vertical;
            }

            pupil.position = Vector3.Lerp(pupil.position, transform.TransformPoint(destination), blend);
        }
    }
}
