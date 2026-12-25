using System;
using UnityEngine;

namespace HorrorGame.Map
{
    /// <summary>Floor plans of all levels, measured from the real walls by the map builder (editor).</summary>
    public class MapData : ScriptableObject
    {
        public const byte Empty = 0, Wall = 255, Opening = 254, Furniture = 128;

        [Serializable]
        public class Room
        {
            public string name;
            public Vector2 centre;
            public float area;
        }

        [Serializable]
        public class Level
        {
            public string name;
            [Tooltip("World x and z of the plan's lower left corner.")]
            public Vector2 origin;
            public int width, height;
            [Tooltip("Per cell: 0 nothing, 1-100 room number, +128 furniture in it, 254 doorway, 255 wall.")]
            [HideInInspector] public byte[] cells;
            public Room[] rooms;

            public bool Contains(Vector3 world, float cell) =>
                world.x >= origin.x && world.z >= origin.y && world.x < origin.x + width * cell && world.z < origin.y + height * cell;
        }

        public float cellSize = 0.1f;
        public Level[] levels;

        public int LevelAt(Vector3 world)
        {
            for (int i = 0; i < levels.Length; i++) if (levels[i].Contains(world, cellSize)) return i;
            return -1;
        }

        /// <summary>Room number (1..) at a place, 0 if it isn't inside a room.</summary>
        public int RoomAt(int level, Vector3 world)
        {
            Level l = levels[level];
            int x = (int)((world.x - l.origin.x) / cellSize), y = (int)((world.z - l.origin.y) / cellSize);
            if (x < 0 || y < 0 || x >= l.width || y >= l.height) return 0;
            byte c = l.cells[y * l.width + x];
            return c >= Opening ? 0 : c & 127;
        }
    }
}
