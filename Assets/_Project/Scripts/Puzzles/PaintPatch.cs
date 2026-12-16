using UnityEngine;

namespace EduGallery
{
    /// <summary>A blank area of a painting that needs one specific mixed colour.</summary>
    public class PaintPatch : MonoBehaviour, IToolTarget
    {
        public Pigment required;
        public Renderer patchRenderer;

        public bool IsPainted { get; private set; }

        public void Paint(Color color)
        {
            IsPainted = true;
            patchRenderer.material.color = color;
        }

        public string PromptFor(Grabbable tool)
        {
            return BrushTip.Of(tool) == null || IsPainted ? null : "Click: paint here";
        }

        public void UseTool(Grabbable tool) => BrushTip.Of(tool).Touch(this);
    }
}
