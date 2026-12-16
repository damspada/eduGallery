using UnityEngine;
using UnityEngine.UI;

namespace EduGallery
{
    /// <summary>A text that is invisible until the UV flashlight points at it.</summary>
    public class UVHidden : MonoBehaviour
    {
        public Text label;
        public UVFlashlight flashlight;
        [SerializeField] private float revealAngle = 14f;
        [SerializeField] private float revealDistance = 5f;
        [SerializeField] private float fadeSpeed = 4f;

        private float visibility;

        private void Update()
        {
            float target = IsLit() ? 1f : 0f;
            visibility = Mathf.MoveTowards(visibility, target, fadeSpeed * Time.deltaTime);
            Color color = label.color;
            color.a = visibility;
            label.color = color;
        }

        private bool IsLit()
        {
            if (flashlight == null || !flashlight.IsOn) return false;
            Vector3 toLabel = transform.position - flashlight.transform.position;
            return toLabel.magnitude <= revealDistance
                   && Vector3.Angle(flashlight.transform.forward, toLabel) <= revealAngle;
        }
    }
}
