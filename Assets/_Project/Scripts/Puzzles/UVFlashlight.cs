using UnityEngine;

namespace EduGallery
{
    /// <summary>The UV flashlight is on only while the player holds it. It clicks and hums softly while on.</summary>
    [RequireComponent(typeof(Grabbable))]
    public class UVFlashlight : MonoBehaviour
    {
        public Light beam;
        [SerializeField, Range(0f, 1f)] private float humVolume = 0.25f;

        private Grabbable grabbable;
        private AudioSource hum;
        private bool wasOn;

        public bool IsOn => grabbable.IsHeld;

        private void Awake()
        {
            grabbable = GetComponent<Grabbable>();
            AudioClip humClip = Sounds.Effect(Sounds.UVHum);
            if (humClip == null) return;
            hum = gameObject.AddComponent<AudioSource>();
            hum.clip = humClip;
            hum.loop = true;
            hum.playOnAwake = false;
            hum.spatialBlend = 1f;
            hum.minDistance = 0.3f;
            hum.maxDistance = 4f;
            hum.dopplerLevel = 0f;
        }

        private void Update()
        {
            beam.enabled = IsOn;
            if (IsOn == wasOn) return;
            wasOn = IsOn;
            GameEvents.RaiseSound(Sounds.Flashlight, transform.position);
            if (hum == null) return;
            hum.volume = humVolume * GameSettings.EffectsVolume;
            if (IsOn) hum.Play();
            else hum.Stop();
        }
    }
}
