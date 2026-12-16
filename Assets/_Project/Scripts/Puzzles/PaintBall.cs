using UnityEngine;

namespace EduGallery
{
    /// <summary>A ball of paint. After it is thrown and hits something, it goes back to the table.</summary>
    [RequireComponent(typeof(Grabbable))]
    public class PaintBall : MonoBehaviour
    {
        public PaintThrowPuzzle puzzle;
        public Color color = Color.red;
        [SerializeField] private float returnDelay = 0.8f;

        private Grabbable grabbable;
        private bool inFlight;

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
        private void OnGrabbed(Grabbable taken) => CancelInvoke(nameof(ReturnToTable));

        private void OnReleased(Grabbable released) => inFlight = true;

        private void OnCollisionEnter(Collision collision)
        {
            if (!inFlight || grabbable.IsHeld) return;
            inFlight = false;
            if (collision.collider.TryGetComponent(out ThrowTarget target)) puzzle.TargetHit(target, color);

            var canvas = collision.collider.GetComponentInParent<PaintCanvas>();
            if (canvas != null)
            {
                ContactPoint contact = collision.GetContact(0);
                canvas.AddSplat(contact.point, contact.normal, color);
            }
            Invoke(nameof(ReturnToTable), returnDelay);
        }

        private void ReturnToTable()
        {
            if (!grabbable.IsHeld) grabbable.ReturnHome();
        }
    }
}
