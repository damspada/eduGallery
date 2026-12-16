using UnityEngine;

namespace EduGallery
{
    /// <summary>The UV flashlight is on only while the player holds it.</summary>
    [RequireComponent(typeof(Grabbable))]
    public class UVFlashlight : MonoBehaviour
    {
        public Light beam;

        private Grabbable grabbable;

        public bool IsOn => grabbable.IsHeld;

        private void Awake() => grabbable = GetComponent<Grabbable>();

        private void Update() => beam.enabled = IsOn;
    }
}
