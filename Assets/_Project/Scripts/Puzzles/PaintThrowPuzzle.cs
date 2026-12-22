using System.Linq;
using UnityEngine;

namespace EduGallery
{
    /// <summary>
    /// Action painting: the player throws paint balls at a canvas and has to hit every target.
    /// Throwing far and precisely in VR is hard (the hand lets go a little early or late, and a light ball flies
    /// badly), so the puzzle helps: a ball thrown towards the canvas is guided to the nearest free target (see
    /// <see cref="PaintBall"/>), and a splash close to a target counts as a hit.
    /// </summary>
    public class PaintThrowPuzzle : PuzzleBase
    {
        [Header("Paint throw puzzle")]
        public ThrowTarget[] targets;
        [Tooltip("A splash this close to the middle of a target counts as a hit (metres).")]
        [SerializeField] private float hitRadius = 0.3f;
        [Tooltip("A throw that would land this close to a free target is guided to it (metres).")]
        [SerializeField] private float aimAssistRadius = 0.9f;

        /// <summary>The surface of the canvas, where the targets are.</summary>
        public Plane CanvasPlane => new Plane(targets[0].transform.up, targets[0].transform.position);

        public Vector3 CanvasCenter
        {
            get
            {
                Vector3 sum = Vector3.zero;
                foreach (ThrowTarget target in targets) sum += target.transform.position;
                return sum / targets.Length;
            }
        }

        public float AimAssistRadius => aimAssistRadius;

        /// <summary>The nearest target to a point, not farther than "radius", or null.</summary>
        public ThrowTarget NearestTarget(Vector3 point, float radius, bool freeOnly)
        {
            ThrowTarget best = null;
            float bestDistance = radius;
            foreach (ThrowTarget target in targets)
            {
                if (freeOnly && target.IsHit) continue;
                float distance = Vector3.Distance(CanvasPlane.ClosestPointOnPlane(point), target.transform.position);
                if (distance > bestDistance) continue;
                bestDistance = distance;
                best = target;
            }
            return best;
        }

        /// <summary>A ball touched the canvas here: the nearest target close enough is hit.</summary>
        public void SplashAt(Vector3 point, Color color)
        {
            ThrowTarget target = NearestTarget(point, hitRadius, freeOnly: true);
            if (target != null) TargetHit(target, color);
            else MarkStarted();
        }

        public void TargetHit(ThrowTarget target, Color color)
        {
            MarkStarted();
            if (!IsActive || IsSolved || target.IsHit) return;
            target.MarkHit(color);
            if (targets.All(t => t.IsHit)) Solve();
            else RefreshStatus();
        }

        protected override string StatusText()
        {
            int left = targets.Count(t => !t.IsHit);
            if (IsSolved || left == targets.Length) return base.StatusText();
            string text = CurrentInstructions + "\n\n" + Localization.F("Targets left: {0}", left);
            return HintWasShown ? $"{text}\n\n{Localization.T("Hint:")} {Localization.T(Hint)}" : text;
        }
    }
}
