using UnityEngine;

namespace EduGallery
{
    /// <summary>A target on the canvas of the paint throw puzzle.</summary>
    public class ThrowTarget : MonoBehaviour
    {
        public Renderer targetRenderer;

        public bool IsHit { get; private set; }

        public void MarkHit(Color color)
        {
            IsHit = true;
            targetRenderer.material.color = color;
        }
    }
}
