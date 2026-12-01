using System;
using UnityEngine;

namespace CircusGame.Player
{
    /// <summary>
    /// Places players on a circle around a centre point, facing the centre, so everyone sees each other when
    /// they spawn. Slot 0 (the host) stands south of the centre and looks north (+Z).
    /// </summary>
    public static class SpawnPoints
    {
        public const float DefaultRadius = 3f;

        public static Vector3 GetPosition(int slot, int slotCount, Vector3 center, float radius = DefaultRadius)
        {
            var direction = DirectionFromCenter(slot, slotCount);
            return center + direction * radius;
        }

        public static Quaternion GetRotation(int slot, int slotCount)
        {
            return Quaternion.LookRotation(-DirectionFromCenter(slot, slotCount), Vector3.up);
        }

        static Vector3 DirectionFromCenter(int slot, int slotCount)
        {
            if (slotCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(slotCount), slotCount, "There must be at least one slot.");
            }

            var wrapped = ((slot % slotCount) + slotCount) % slotCount;
            var angle = wrapped * (2f * Mathf.PI / slotCount);
            return new Vector3(Mathf.Sin(angle), 0f, -Mathf.Cos(angle));
        }
    }
}
