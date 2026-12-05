using UnityEngine;

namespace OmskMetroPassenger
{
    [DisallowMultipleComponent]
    public sealed class PassengerHeadMotion : MonoBehaviour
    {
        public enum MotionMode
        {
            OnApproach,
            FollowPlayer,
            Manual,
            OnGaze
        }

        public MotionMode motion = MotionMode.OnApproach;
        public Transform target;
        public Transform viewingGate;
        [Min(0.1f)] public float gazeDistance = 13f;
        [Min(0.1f)] public float triggerDistance = 4.25f;
        [Range(0f, 85f)] public float maxYaw = 62f;
        [Min(1f)] public float turnSpeed = 85f;

        [SerializeField] private Animator animator;
        [SerializeField] private Transform neck;
        [SerializeField] private Transform head;
        [SerializeField] private Transform forwardGuide;
        [SerializeField] private Quaternion neutralNeck = Quaternion.identity;
        [SerializeField] private Quaternion neutralHead = Quaternion.identity;

        private static readonly int Waiting = Animator.StringToHash("Base Layer.Waiting");
        private static readonly int HeadTurn = Animator.StringToHash("Base Layer.HeadTurn");
        [SerializeField] private AudioClip coatRustle;
        private AudioSource coatEmitter;
        private Camera mainCamera;
        private bool hasTurned;
        private float yaw;

        public void Bind(Animator modelAnimator, Transform modelNeck, Transform modelHead, Transform modelForward)
        {
            animator = modelAnimator;
            neck = modelNeck;
            head = modelHead;
            forwardGuide = modelForward;
            neutralNeck = neck.localRotation;
            neutralHead = head.localRotation;
        }

        public void PlayHeadTurn()
        {
            if (animator == null)
                return;
            hasTurned = true;
            animator.Play(HeadTurn, 0, 0f);
            if (coatRustle != null)
            {
                if (coatEmitter == null)
                    coatEmitter = MetroAudioEmitter.Create(head != null ? head : transform,
                                                           "Шорох пальто", .65f, 15f);
                coatEmitter.PlayOneShot(coatRustle, .25f);
            }
        }

        public void ResetHeadTurn()
        {
            hasTurned = false;
            if (coatEmitter != null)
                coatEmitter.Stop();
            yaw = 0f;
            if (animator != null)
                animator.Play(Waiting, 0, 0f);
        }

        private void Update()
        {
            if (hasTurned || Time.timeScale == 0f || (motion != MotionMode.OnApproach && motion != MotionMode.OnGaze))
                return;
            Transform viewer = ResolveTarget();
            if (viewer == null)
                return;

            if (motion == MotionMode.OnGaze)
            {
                if (head != null && CanSeeHead(viewer))
                    PlayHeadTurn();
                return;
            }

            Vector3 offset = viewer.position - transform.position;
            if (offset.sqrMagnitude <= triggerDistance * triggerDistance)
                PlayHeadTurn();
        }

        private bool CanSeeHead(Transform viewer)
        {
            Vector3 ray = head.position - viewer.position;
            if (ray.sqrMagnitude > gazeDistance * gazeDistance ||
                Vector3.Dot(viewer.forward, ray.normalized) < 0.975f || viewingGate == null)
                return false;

            // Intersect the sightline with the grille opening in station world space.
            Vector3 gate = viewingGate.position;
            if (viewer.position.x >= gate.x || ray.x <= 0f)
                return false;
            Vector3 crossing = viewer.position + ray * ((gate.x - viewer.position.x) / ray.x);
            return Mathf.Abs(crossing.z - gate.z) < 2.45f && crossing.y > 0f && crossing.y < 2.9f;
        }

        private void LateUpdate()
        {
            if (motion != MotionMode.FollowPlayer || head == null || neck == null || forwardGuide == null)
                return;

            Vector3 up = transform.up;
            Vector3 forward = Vector3.ProjectOnPlane(forwardGuide.position - transform.position, up);
            Transform viewer = ResolveTarget();
            float desired = 0f;

            if (viewer != null)
            {
                Vector3 look = Vector3.ProjectOnPlane(viewer.position - head.position, up);
                if (look.sqrMagnitude > 0.0001f)
                    desired = Mathf.Clamp(Vector3.SignedAngle(forward, look, up), -maxYaw, maxYaw);
            }

            yaw = Mathf.MoveTowardsAngle(yaw, desired, turnSpeed * Time.deltaTime);
            neck.localRotation = neutralNeck;
            head.rotation = Quaternion.AngleAxis(yaw, up) * head.parent.rotation * neutralHead;
        }

        private Transform ResolveTarget()
        {
            if (motion != MotionMode.OnGaze && target != null)
                return target;
            if (mainCamera == null || !mainCamera.isActiveAndEnabled)
                mainCamera = Camera.main;
            return mainCamera == null ? null : mainCamera.transform;
        }
    }
}
