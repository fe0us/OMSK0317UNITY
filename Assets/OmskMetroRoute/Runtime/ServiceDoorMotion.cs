using UnityEngine;

namespace OmskMetroRoute
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class ServiceDoorMotion : MonoBehaviour
    {
        public bool startOpen;
        [Min(1f)] public float degreesPerSecond = 95f;
        [SerializeField] private Quaternion closedRotation = Quaternion.identity;
        [SerializeField] private Vector3 hingeAxisInParent = Vector3.up;
        [SerializeField] private float openAngle = 88f;

        private Rigidbody body;
        private float angle;
        private bool wantsOpen;

        public void Bind(Vector3 axis, float openDegrees)
        {
            closedRotation = transform.localRotation;
            hingeAxisInParent = axis;
            openAngle = openDegrees;
        }

        public void SetOpen(bool open) => wantsOpen = open;
        public void Toggle() => SetOpen(!wantsOpen);

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            wantsOpen = startOpen;
            angle = startOpen ? openAngle : 0f;
            body.rotation = WorldRotation(angle);
        }

        private void FixedUpdate()
        {
            float target = wantsOpen ? openAngle : 0f;
            if (Mathf.Approximately(angle, target))
                return;
            angle = Mathf.MoveTowards(angle, target, Time.fixedDeltaTime * degreesPerSecond);
            body.MoveRotation(WorldRotation(angle));
        }

        private Quaternion WorldRotation(float rotation)
        {
            Quaternion localRotation = Quaternion.AngleAxis(rotation, hingeAxisInParent) * closedRotation;
            return transform.parent == null ? localRotation : transform.parent.rotation * localRotation;
        }
    }
}
