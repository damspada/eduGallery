using System.Collections;
using UnityEngine;

namespace EduGallery
{
    /// <summary>
    /// A ball of paint. After it is thrown and hits something, it goes back to the table.
    ///
    /// Throw assist: a moment after the release, if the ball was thrown towards the canvas, its flight is
    /// corrected into an arc that lands on the nearest free target (or where the player aimed). The player still
    /// has to throw in the right direction; the strength and the exact release do not matter any more.
    /// </summary>
    [RequireComponent(typeof(Grabbable))]
    public class PaintBall : MonoBehaviour
    {
        public PaintThrowPuzzle puzzle;
        public Color color = Color.red;
        [SerializeField] private float returnDelay = 0.8f;
        [Tooltip("Slower than this the ball was let go, not thrown (m/s).")]
        [SerializeField] private float minThrowSpeed = 1.2f;
        [Tooltip("The throw must go towards the canvas: at most this angle away from it (degrees).")]
        [SerializeField] private float maxAimAngle = 45f;

        private Grabbable grabbable;
        private bool inFlight;
        private float releaseTime;

        private void Awake() => grabbable = GetComponent<Grabbable>();

        private void OnEnable()
        {
            grabbable.Released += OnReleased;
            grabbable.Grabbed += OnGrabbed;
        }

        private void OnDisable()
        {
            grabbable.Released -= OnReleased;
            grabbable.Grabbed -= OnGrabbed;
        }

        // A ball taken again must not jump back to the table in the middle of the next throw.
        private void OnGrabbed(Grabbable taken)
        {
            CancelInvoke(nameof(ReturnToTable));
            StopAllCoroutines();
        }

        private void OnReleased(Grabbable released)
        {
            inFlight = true;
            releaseTime = Time.time;
            StopAllCoroutines();
            StartCoroutine(AssistThrow());
        }

        /// <summary>
        /// Waits until the throw is given to the ball (in VR the toolkit sets the speed at the end of the frame),
        /// then guides it to the canvas.
        /// </summary>
        private IEnumerator AssistThrow()
        {
            yield return null;
            yield return new WaitForFixedUpdate();
            Rigidbody body = grabbable.Body;
            if (puzzle == null || body.isKinematic || grabbable.IsHeld || !inFlight) yield break;

            Vector3 start = body.position;
            Vector3 velocity = body.linearVelocity;
            if (velocity.magnitude < minThrowSpeed) yield break;

            Vector3 toCanvas = puzzle.CanvasCenter - start;
            Vector3 flatThrow = Vector3.ProjectOnPlane(velocity, Vector3.up);
            Vector3 flatToCanvas = Vector3.ProjectOnPlane(toCanvas, Vector3.up);
            if (flatThrow.sqrMagnitude < 0.01f || Vector3.Angle(flatThrow, flatToCanvas) > maxAimAngle) yield break;

            // Where the player aimed: where the throw direction meets the canvas.
            Plane canvas = puzzle.CanvasPlane;
            var aimRay = new Ray(start, velocity.normalized);
            if (!canvas.Raycast(aimRay, out float enter)) aimRay = new Ray(start, flatThrow.normalized);
            if (!canvas.Raycast(aimRay, out enter)) yield break;
            Vector3 aim = aimRay.GetPoint(enter);
            if (Vector3.Distance(aim, puzzle.CanvasCenter) > 2f) yield break;

            ThrowTarget target = puzzle.NearestTarget(aim, puzzle.AimAssistRadius, freeOnly: true);
            Vector3 goal = target != null ? target.transform.position : aim;
            // Land just in front of the canvas surface.
            goal += canvas.normal * (canvas.GetSide(start) ? 0.05f : -0.05f);

            float distance = Vector3.Distance(start, goal);
            float seconds = Mathf.Clamp(distance / Mathf.Max(velocity.magnitude, 5f), 0.25f, 0.9f);
            body.linearVelocity = (goal - start) / seconds - 0.5f * Physics.gravity * seconds;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!inFlight || grabbable.IsHeld) return;
            ContactPoint contact = collision.GetContact(0);
            var canvas = collision.collider.GetComponentInParent<PaintCanvas>();
            bool target = collision.collider.TryGetComponent(out ThrowTarget hitTarget);
            // Brushing the table or the hand just after the release does not end the throw.
            if (canvas == null && !target && Time.time - releaseTime < 0.25f) return;

            inFlight = false;
            GameEvents.RaiseSound(Sounds.Splat, contact.point);
            if (target) puzzle.TargetHit(hitTarget, color);
            else if (canvas != null) puzzle.SplashAt(contact.point, color);
            if (canvas != null) canvas.AddSplat(contact.point, contact.normal, color);
            Invoke(nameof(ReturnToTable), returnDelay);
        }

        private void ReturnToTable()
        {
            if (!grabbable.IsHeld) grabbable.ReturnHome();
        }
    }
}
