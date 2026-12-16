using System.Collections.Generic;
using UnityEngine;

namespace EduGallery
{
    /// <summary>
    /// The inside of a room: from the inner face of the walls, and from the floor to the ceiling.
    /// It is measured once from the "Floor" and "Roof" of the room, so it follows the scene when a room changes.
    /// Used to see when an object has left its room (dropped behind a wall, thrown out of a door).
    /// </summary>
    public static class RoomArea
    {
        private const float WallThickness = 0.2f;
        private static readonly Dictionary<RoomManager, Bounds> areas = new Dictionary<RoomManager, Bounds>();

        /// <summary>The room whose inside contains the point, or null.</summary>
        public static RoomManager Containing(Vector3 point)
        {
            foreach (RoomManager room in Object.FindObjectsByType<RoomManager>(FindObjectsSortMode.None))
            {
                RoomManager space = room.Space;
                if (TryGet(space, out Bounds inside) && inside.Contains(point)) return space;
            }
            return null;
        }

        /// <summary>The inside of the room, if the room has a floor.</summary>
        public static bool TryGet(RoomManager room, out Bounds inside)
        {
            if (areas.TryGetValue(room, out inside)) return inside.size != Vector3.zero;
            inside = Measure(room);
            areas[room] = inside;
            return inside.size != Vector3.zero;
        }

        private static Bounds Measure(RoomManager room)
        {
            Transform floor = room.transform.Find("Floor");
            if (floor == null || !floor.TryGetComponent(out Collider floorCollider)) return new Bounds();
            Bounds floorBounds = floorCollider.bounds;
            float bottom = floorBounds.max.y;
            float top = bottom + 4f;
            Transform roof = room.transform.Find("Roof");
            if (roof != null && roof.TryGetComponent(out Renderer roofRenderer)) top = roofRenderer.bounds.min.y;

            // The floor goes under the walls: the inside starts at the inner face of the walls.
            Vector3 size = floorBounds.size;
            size.x -= 2f * WallThickness;
            size.z -= 2f * WallThickness;
            size.y = top - bottom;
            return new Bounds(new Vector3(floorBounds.center.x, (bottom + top) / 2f, floorBounds.center.z), size);
        }

        // The rooms of a scene loaded again are new objects: measure them again.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ClearOnSceneLoad()
        {
            areas.Clear();
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (scene, mode) => areas.Clear();
        }
    }
}
