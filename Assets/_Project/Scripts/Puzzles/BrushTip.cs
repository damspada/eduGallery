using UnityEngine;

namespace EduGallery
{
    /// <summary>The tip of the brush: it reacts when it touches a pot or a patch.</summary>
    public class BrushTip : MonoBehaviour
    {
        public ColorMixPuzzle puzzle;

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent(out PaintPot pot)) Touch(pot);
            else if (other.TryGetComponent(out PaintPatch patch)) Touch(patch);
        }

        public void Touch(PaintPot pot)
        {
            GameEvents.RaiseSound(pot.pigment == Pigment.None ? Sounds.BrushWash : Sounds.BrushDip, pot.transform.position);
            if (pot.pigment == Pigment.None) puzzle.CleanBrush();
            else puzzle.Dip(pot.pigment);
        }

        public void Touch(PaintPatch patch) => puzzle.PaintOn(patch);

        /// <summary>The brush tip of a held object, or null if the object is not a brush.</summary>
        public static BrushTip Of(Grabbable tool) => tool != null ? tool.GetComponentInChildren<BrushTip>() : null;
    }
}
