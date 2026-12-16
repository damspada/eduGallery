using System.Linq;
using UnityEngine;

namespace EduGallery
{
    /// <summary>The three primary colours. Flags, so two of them can be combined.</summary>
    [System.Flags]
    public enum Pigment
    {
        None = 0,
        Red = 1,
        Yellow = 2,
        Blue = 4
    }

    /// <summary>
    /// The player dips a brush in pots of primary colours to mix a secondary colour,
    /// then paints the missing patches of a painting.
    /// </summary>
    public class ColorMixPuzzle : PuzzleBase
    {
        [Header("Colour mix puzzle")]
        public PaintPatch[] patches;
        [Tooltip("The renderer of the brush tip: it shows the colour on the brush.")]
        public Renderer brushTipRenderer;

        private Pigment onBrush = Pigment.None;

        public void Dip(Pigment pigment)
        {
            MarkStarted();
            if (!IsActive || IsSolved) return;
            onBrush |= pigment;
            ShowBrushColor();
        }

        public void CleanBrush()
        {
            onBrush = Pigment.None;
            ShowBrushColor();
        }

        public void PaintOn(PaintPatch patch)
        {
            if (!IsActive || IsSolved || patch.IsPainted || onBrush == Pigment.None) return;

            if (onBrush == patch.required)
            {
                patch.Paint(ColorOf(onBrush));
                if (patches.All(p => p.IsPainted)) Solve();
            }
            else
            {
                Fail();
            }
            CleanBrush();
        }

        private void ShowBrushColor() => brushTipRenderer.material.color = ColorOf(onBrush);

        public static Color ColorOf(Pigment mix)
        {
            switch (mix)
            {
                case Pigment.Red: return new Color(0.85f, 0.1f, 0.1f);
                case Pigment.Yellow: return new Color(1f, 0.85f, 0.1f);
                case Pigment.Blue: return new Color(0.1f, 0.25f, 0.85f);
                case Pigment.Red | Pigment.Yellow: return new Color(1f, 0.5f, 0.05f);
                case Pigment.Yellow | Pigment.Blue: return new Color(0.15f, 0.65f, 0.2f);
                case Pigment.Red | Pigment.Blue: return new Color(0.5f, 0.15f, 0.7f);
                case Pigment.Red | Pigment.Yellow | Pigment.Blue: return new Color(0.35f, 0.25f, 0.15f);
                default: return new Color(0.9f, 0.9f, 0.85f);
            }
        }
    }
}
