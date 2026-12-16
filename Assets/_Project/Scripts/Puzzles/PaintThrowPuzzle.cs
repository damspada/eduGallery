using System.Linq;
using UnityEngine;

namespace EduGallery
{
    /// <summary>
    /// Action painting: the player throws paint balls at a canvas
    /// and has to hit every target.
    /// </summary>
    public class PaintThrowPuzzle : PuzzleBase
    {
        [Header("Paint throw puzzle")]
        public ThrowTarget[] targets;

        public void TargetHit(ThrowTarget target, Color color)
        {
            MarkStarted();
            if (!IsActive || IsSolved || target.IsHit) return;
            target.MarkHit(color);
            int left = targets.Count(t => !t.IsHit);
            if (left == 0) Solve();
            else SetStatus($"{instructions}\n\nTargets left: {left}");
        }
    }
}
