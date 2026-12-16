using UnityEngine;

namespace EduGallery
{
    /// <summary>A pot of paint. A pot with no pigment is the water that cleans the brush.</summary>
    public class PaintPot : MonoBehaviour, IToolTarget
    {
        public Pigment pigment;

        public string PromptFor(Grabbable tool)
        {
            if (BrushTip.Of(tool) == null) return null;
            return pigment == Pigment.None ? "Click: wash the brush" : "Click: dip the brush";
        }

        public void UseTool(Grabbable tool) => BrushTip.Of(tool).Touch(this);
    }
}
