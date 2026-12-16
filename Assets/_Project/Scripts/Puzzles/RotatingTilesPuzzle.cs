using System.Linq;
using UnityEngine;

namespace EduGallery
{
    /// <summary>
    /// A painting cut in square tiles, each one rotated. The player turns the tiles
    /// until the image is whole again.
    /// </summary>
    public class RotatingTilesPuzzle : PuzzleBase
    {
        [Header("Rotating tiles puzzle")]
        public Clickable[] tiles;
        [SerializeField] private int scrambleSeed = 7;

        // Number of quarter turns of each tile (0 = correct).
        private int[] turns;

        private void OnEnable()
        {
            foreach (var tile in tiles) tile.Clicked += OnTileClicked;
        }

        private void OnDisable()
        {
            foreach (var tile in tiles) tile.Clicked -= OnTileClicked;
        }

        private void Start()
        {
            // A tile turns with a wooden click instead of the sound of a button.
            foreach (var tile in tiles) tile.Sound = Sounds.TileTurn;
            Scramble();
        }

        private void Scramble()
        {
            var random = new System.Random(scrambleSeed);
            turns = new int[tiles.Length];
            for (int i = 0; i < tiles.Length; i++)
            {
                turns[i] = random.Next(1, 4);
                ApplyRotation(i);
            }
        }

        private void OnTileClicked(Clickable tile)
        {
            MarkStarted();
            if (!IsActive || IsSolved) return;
            int index = System.Array.IndexOf(tiles, tile);
            turns[index] = (turns[index] + 1) % 4;
            ApplyRotation(index);
            if (turns.All(t => t == 0)) Solve();
        }

        private void ApplyRotation(int index)
        {
            tiles[index].transform.localRotation = Quaternion.Euler(0f, 0f, 90f * turns[index]);
        }
    }
}
