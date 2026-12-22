using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EduGallery
{
    /// <summary>
    /// An object the player can pick up. It does not know who holds it:
    /// the desktop player and the VR bridge both call <see cref="NotifyGrabbed"/> and <see cref="NotifyReleased"/>.
    ///
    /// Lost objects come back by themselves. In VR the hands can go through a wall: an object let go there, thrown
    /// out of a door, or carried into another room cannot be reached any more. When an object lies outside its room
    /// (or too high to reach) for a moment, it appears again where it started.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Grabbable : MonoBehaviour
    {
        [Tooltip("Used by sockets and puzzles to recognise this object.")]
        public string id;
        [Tooltip("Desktop only: the object is thrown forward when released.")]
        public bool throwOnRelease;
        [Tooltip("Desktop only: the object points where the player looks while held (flashlight).")]
        public bool alignWithViewWhenHeld;
        [Tooltip("Goes back to its start position when it is left outside its room or out of reach.")]
        public bool returnWhenLost = true;

        public event Action<Grabbable> Grabbed;
        public event Action<Grabbable> Released;

        /// <summary>Raised when <see cref="CanBeGrabbed"/> changes.</summary>
        public event Action<Grabbable> GrabAllowedChanged;

        public bool IsHeld { get; private set; }

        /// <summary>True while the object sits in a socket: no other socket may take it.</summary>
        public bool IsInSocket
        {
            get => isInSocket;
            set
            {
                isInSocket = value;
                if (value) StopInterpolation();
            }
        }

        /// <summary>
        /// Desktop: the player points at the place where the object goes. The places it touches on the way, in the
        /// hand or while it falls, do not take it: it would end up somewhere else than where the player points.
        /// </summary>
        public bool PlacedByPointing { get; set; }

        /// <summary>Of the places the object touches, the one that needs the shortest move (see <see cref="Touch"/>).</summary>
        public SnapSocket NearestPlace { get; private set; }

        /// <summary>False when the object is fixed in place (a piece of a solved puzzle).</summary>
        public bool CanBeGrabbed
        {
            get => canBeGrabbed;
            set
            {
                if (canBeGrabbed == value) return;
                canBeGrabbed = value;
                GrabAllowedChanged?.Invoke(this);
            }
        }

        /// <summary>The room the object belongs to (where it starts), or null.</summary>
        public RoomManager HomeRoom { get; private set; }

        private bool canBeGrabbed = true;
        private bool isInSocket;
        private float nearestDistance;
        private float touchStep = -1f;
        private RigidbodyInterpolation looseInterpolation;
        public Rigidbody Body { get; private set; }

        private static readonly List<Grabbable> all = new List<Grabbable>();

        private Vector3 homePosition;
        private Quaternion homeRotation;
        private Transform homeParent;
        private bool homeKinematic;
        private Vector3 homeScale;
        private Vector3 homeCenter;
        private Renderer[] renderers;
        private float lostSeconds;
        private float nextCheck;
        private Coroutine appearing;

        private const float FallLimit = -5f;
        private const float SecondsBeforeReturn = 1.5f;
        private const float CheckEvery = 0.25f;
        // Higher than this above the floor, an object on a cupboard or a frame is out of reach.
        private const float ReachHeight = 2.3f;
        // An object may lean against a wall: this much outside the inside of the room is still fine.
        private const float WallTolerance = 0.1f;

        private void Awake()
        {
            Body = GetComponent<Rigidbody>();
            homePosition = transform.position;
            homeRotation = transform.rotation;
            homeParent = transform.parent;
            homeKinematic = Body.isKinematic;
            looseInterpolation = Body.interpolation;
            homeScale = transform.localScale;
        }

        private void OnEnable() => all.Add(this);

        private void OnDisable() => all.Remove(this);

        private void Start()
        {
            homeCenter = Center;
            HomeRoom = RoomArea.Containing(homeCenter);
        }

        /// <summary>
        /// The middle of the object as it is seen. Not the pivot: the pieces of a statue cut in slices keep the pivot
        /// of the whole statue, which can be under the floor.
        /// </summary>
        private Vector3 Center
        {
            get
            {
                if (renderers == null) renderers = GetComponentsInChildren<Renderer>();
                bool found = false;
                var bounds = new Bounds();
                foreach (Renderer part in renderers)
                {
                    if (part == null || !part.enabled) continue;
                    if (!found) bounds = part.bounds;
                    else bounds.Encapsulate(part.bounds);
                    found = true;
                }
                return found ? bounds.center : transform.position;
            }
        }

        private void Update()
        {
            // Safety net: an object that falls out of the room goes back to its start position.
            if (transform.position.y < homePosition.y + FallLimit)
            {
                Recover();
                return;
            }

            if (!returnWhenLost || Time.time < nextCheck) return;
            nextCheck = Time.time + CheckEvery;
            lostSeconds = IsLost() ? lostSeconds + CheckEvery : 0f;
            if (lostSeconds >= SecondsBeforeReturn) Recover();
        }

        /// <summary>Lying outside its room, or too high to be reached (not while held or in a socket).</summary>
        public bool IsLost()
        {
            if (IsHeld || IsInSocket || HomeRoom == null || !RoomArea.TryGet(HomeRoom, out Bounds inside)) return false;
            Vector3 position = Center;
            inside.Expand(new Vector3(2f * WallTolerance, 0.5f, 2f * WallTolerance));
            if (!inside.Contains(position)) return true;
            float floor = inside.min.y + 0.25f;
            return position.y > floor + ReachHeight && position.y > homeCenter.y + 0.5f;
        }

        /// <summary>True when the object is not where it started (and not in a socket or a hand).</summary>
        public bool IsAwayFromHome =>
            !IsHeld && !IsInSocket && Vector3.Distance(transform.position, homePosition) > 0.3f;

        public void NotifyGrabbed()
        {
            IsHeld = true;
            PlacedByPointing = false;
            Body.interpolation = looseInterpolation;
            lostSeconds = 0f;
            Grabbed?.Invoke(this);
            GameEvents.RaiseObjectGrabbed(this);
        }

        public void NotifyReleased()
        {
            IsHeld = false;
            Released?.Invoke(this);
        }

        /// <summary>
        /// Interpolation makes a loose object move smoothly between two physics steps. On an object that is moved by a
        /// script it does harm: it puts it back a little behind, and a piece stayed crooked in front of its place.
        /// It is on again when the object is taken.
        /// </summary>
        private void StopInterpolation() => Body.interpolation = RigidbodyInterpolation.None;

        /// <summary>A place says that the object touches it in this physics step. The nearest one is remembered.</summary>
        public void Touch(SnapSocket place)
        {
            float distance = Vector3.Distance(transform.position, place.transform.position);
            if (touchStep == Time.fixedTime && distance >= nearestDistance) return;
            touchStep = Time.fixedTime;
            nearestDistance = distance;
            NearestPlace = place;
        }

        public void ReturnHome()
        {
            StopInterpolation();
            transform.SetParent(homeParent, true);
            if (!Body.isKinematic)
            {
                Body.linearVelocity = Vector3.zero;
                Body.angularVelocity = Vector3.zero;
            }
            Body.isKinematic = homeKinematic;
            transform.SetPositionAndRotation(homePosition, homeRotation);
        }

        /// <summary>Brings a lost object back to its place, with a small "pop" so the player sees it come back.</summary>
        public void Recover()
        {
            if (IsHeld || IsInSocket) return;
            lostSeconds = 0f;
            ReturnHome();
            if (appearing != null) StopCoroutine(appearing);
            appearing = StartCoroutine(Appear());
            GameEvents.RaiseObjectRecovered(this);
        }

        /// <summary>Every object of the room that is not in its place goes back (pause menu).</summary>
        public static int RecoverAllIn(RoomManager room)
        {
            int count = 0;
            foreach (Grabbable grabbable in all.ToArray())
            {
                if (grabbable.HomeRoom != room.Space || !grabbable.CanBeGrabbed || !grabbable.IsAwayFromHome) continue;
                grabbable.Recover();
                count++;
            }
            return count;
        }

        private IEnumerator Appear()
        {
            const float seconds = 0.35f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                // Grows a little past its size, then settles (ease out back).
                float s = 1f + 2.2f * Mathf.Pow(t - 1f, 3f) + 1.2f * Mathf.Pow(t - 1f, 2f);
                transform.localScale = homeScale * Mathf.Max(0.01f, s);
                yield return null;
            }
            transform.localScale = homeScale;
            appearing = null;
        }
    }
}
