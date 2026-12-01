using UnityEngine;

namespace CircusGame.Townsfolk
{
    /// <summary>
    /// Turns the townsfolk's x/z spots from <see cref="TownsfolkCatalog"/> into world positions and finds who is near a
    /// player. The spots themselves live in Logic so a dotnet test keeps them clear of the other E spots.
    /// </summary>
    public static class TownsfolkLocations
    {
        /// <summary>Where a townsperson stands, on the ground.</summary>
        public static Vector3 PositionOf(Townsperson npc) => new Vector3(TownsfolkCatalog.X(npc), 0f, TownsfolkCatalog.Z(npc));

        /// <summary>Distance on the ground plane, ignoring height.</summary>
        public static float FlatDistance(Vector3 a, Vector3 b) => TownsfolkCatalog.FlatDistance(a.x, a.z, b.x, b.z);

        /// <summary>The townsperson within <paramref name="radius"/> of a position, nearest first, if any.</summary>
        public static bool TryFindNear(Vector3 position, float radius, out Townsperson npc) =>
            TownsfolkCatalog.TryFindNear(position.x, position.z, radius, out npc);
    }
}
