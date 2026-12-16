using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace EduGallery
{
    /// <summary>
    /// "Look closely": the player finds details of a painting.
    /// Desktop: look at the detail (the centre of the screen) for a moment.
    /// VR: point at the detail with a controller and hold the trigger for a few seconds. A ring around the
    /// detail fills while the trigger is held, so the player knows it is working. (Staring with the headset was
    /// hard: the head is never perfectly still.)
    /// </summary>
    public class GazeSearchPuzzle : PuzzleBase
    {
        [Header("Gaze search puzzle")]
        public Transform[] details;
        public string[] clues;
        [Tooltip("One marker per detail, shown when the detail is found.")]
        public GameObject[] markers;
        [SerializeField] private float dwellSeconds = 1.2f;
        [SerializeField] private float gazeAngle = 4f;
        [SerializeField] private float maxDistance = 6f;

        [Header("VR: point and hold")]
        [SerializeField] private float holdSeconds = 3f;
        [Tooltip("How close to the detail the controller ray must pass (metres).")]
        [SerializeField] private float pointRadius = 0.2f;
        [Tooltip("Holding the trigger this long far from the detail counts as a wrong try.")]
        [SerializeField] private float wrongHoldSeconds = 3f;

        private int current;
        private float gazeTime;
        private float holdTime;
        private float wrongHoldTime;
        private bool vr;
        private NearFarInteractor[] pointers;
        private InputAction leftTrigger, rightTrigger;
        private Vector3[] markerScales;

        private void Awake()
        {
            leftTrigger = new InputAction("FindLeft", InputActionType.Button, "<XRController>{LeftHand}/{TriggerButton}");
            rightTrigger = new InputAction("FindRight", InputActionType.Button, "<XRController>{RightHand}/{TriggerButton}");
            markerScales = new Vector3[markers.Length];
            for (int i = 0; i < markers.Length; i++) markerScales[i] = markers[i].transform.localScale;
        }

        private void OnEnable()
        {
            leftTrigger.Enable();
            rightTrigger.Enable();
        }

        private void OnDisable()
        {
            leftTrigger.Disable();
            rightTrigger.Disable();
        }

        private void OnDestroy()
        {
            leftTrigger.Dispose();
            rightTrigger.Dispose();
        }

        protected override void OnActivated()
        {
            vr = PlayerRig.Current is VRPlayer;
            if (vr)
            {
                pointers = PlayerRig.Current.GetComponentsInChildren<NearFarInteractor>(true);
                hint = "Point at the detail with a controller and hold the trigger until the ring is full. " +
                       "The signature is in the bottom left corner.";
            }
            ShowCurrentClue();
        }

        protected override void Tick()
        {
            if (PlayerRig.Current == null) return;
            if (vr) PointAndHold();
            else Gaze();
        }

        private void Gaze()
        {
            Transform head = PlayerRig.Current.Head;
            Vector3 toDetail = details[current].position - head.position;
            bool looking = toDetail.magnitude <= maxDistance
                           && Vector3.Angle(head.forward, toDetail) <= gazeAngle;
            if (looking) MarkStarted();
            gazeTime = looking ? gazeTime + Time.deltaTime : 0f;
            if (gazeTime >= dwellSeconds) DetailFound();
        }

        private void PointAndHold()
        {
            bool holdingOnDetail = false, holdingElsewhere = false;
            foreach (NearFarInteractor pointer in pointers)
            {
                if (pointer == null || !pointer.isActiveAndEnabled) continue;
                InputAction trigger = pointer.handedness == InteractorHandedness.Left ? leftTrigger : rightTrigger;
                if (!trigger.IsPressed()) continue;
                Transform origin = pointer.curveOrigin != null ? pointer.curveOrigin : pointer.transform;
                if (PointsAt(origin, details[current].position)) holdingOnDetail = true;
                else if (PointsNear(origin, details[current].position)) holdingElsewhere = true;
            }

            if (holdingOnDetail || holdingElsewhere) MarkStarted();
            holdTime = holdingOnDetail ? holdTime + Time.deltaTime : Mathf.Max(0f, holdTime - 2f * Time.deltaTime);
            wrongHoldTime = holdingElsewhere && !holdingOnDetail ? wrongHoldTime + Time.deltaTime : 0f;

            // The ring of the detail grows while the trigger is held on it.
            GameObject marker = markers[current];
            marker.SetActive(holdTime > 0f);
            marker.transform.localScale = new Vector3(markerScales[current].x * Mathf.Clamp01(holdTime / holdSeconds),
                markerScales[current].y, markerScales[current].z * Mathf.Clamp01(holdTime / holdSeconds));

            if (holdTime >= holdSeconds)
            {
                marker.transform.localScale = markerScales[current];
                holdTime = 0f;
                DetailFound();
            }
            else if (wrongHoldTime >= wrongHoldSeconds)
            {
                wrongHoldTime = 0f;
                Fail();   // "not there": wrong sound, and after a few tries the hint
            }
        }

        /// <summary>The ray of the controller passes close to the point.</summary>
        private bool PointsAt(Transform origin, Vector3 point) => DistanceFromRay(origin, point) <= pointRadius;

        /// <summary>The ray points at the painting, but not at the detail.</summary>
        private bool PointsNear(Transform origin, Vector3 point) => DistanceFromRay(origin, point) <= 1.2f;

        private float DistanceFromRay(Transform origin, Vector3 point)
        {
            Vector3 toPoint = point - origin.position;
            float along = Vector3.Dot(toPoint, origin.forward);
            if (along <= 0f || along > maxDistance) return float.MaxValue;
            return Vector3.Cross(origin.forward, toPoint).magnitude;
        }

        private void DetailFound()
        {
            markers[current].SetActive(true);
            markers[current].transform.localScale = markerScales[current];
            gazeTime = 0f;
            current++;
            if (current >= details.Length) Solve();
            else ShowCurrentClue();
        }

        private void ShowCurrentClue()
        {
            instructions = vr
                ? $"Find on the painting ({current + 1}/{details.Length}):\n{clues[current]}\n" +
                  "Point at it and hold the trigger."
                : $"Look at the painting and find ({current + 1}/{details.Length}):\n{clues[current]}";
            // A hint that was already shown stays visible for the next details.
            SetStatus(HintWasShown ? $"{instructions}\n\nHint: {hint}" : instructions);
        }
    }
}
