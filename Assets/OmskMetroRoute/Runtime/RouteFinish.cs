using UnityEngine;
using UnityEngine.Events;

namespace OmskMetroRoute
{
    [DisallowMultipleComponent]
    public sealed class RouteFinish : MonoBehaviour
    {
        public Transform arrival;
        public bool repeatRoute;
        public UnityEvent OnReached = new UnityEvent();

        private void OnTriggerEnter(Collider other)
        {
            if (!isActiveAndEnabled)
                return;

            var controller = other.GetComponentInParent<CharacterController>();
            if (controller != null && controller.enabled &&
                controller.gameObject.CompareTag("Player"))
            {
                var actor = controller.transform;
                if (!IsApproaching(actor.position))
                    return;

                if (repeatRoute && arrival != null)
                {
                    Vector3 destination = GetDestination(actor.position);
                    controller.enabled = false;
                    actor.position = destination;
                    controller.enabled = true;
                    Physics.SyncTransforms();
                }
                OnReached.Invoke();
                return;
            }

            Rigidbody body = other.attachedRigidbody;
            if (body == null || !body.CompareTag("Player") || !IsApproaching(body.position))
                return;

            if (repeatRoute && arrival != null)
                body.position = GetDestination(body.position);
            OnReached.Invoke();
        }

        private bool IsApproaching(Vector3 position)
        {
            return Vector3.Dot(position - transform.position, transform.forward) <= .06f;
        }

        private Vector3 GetDestination(Vector3 position)
        {
            Vector3 offset = position - transform.position;
            float lateral = Mathf.Clamp(Vector3.Dot(offset, transform.right), -.88f, .88f);
            return arrival.position + transform.right * lateral + transform.up * Vector3.Dot(offset, transform.up);
        }
    }
}
