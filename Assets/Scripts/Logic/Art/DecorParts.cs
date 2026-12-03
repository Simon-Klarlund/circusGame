using CircusGame.Character;

namespace CircusGame.Art
{
    /// <summary>A decor piece as two meshes (#502): the body, and the lit parts (bulbs, flames) that glow at night. Local space: ground at y = 0, front towards +z.</summary>
    public sealed class DecorParts
    {
        public MeshData Body { get; } = new MeshData();

        public MeshData Glow { get; } = new MeshData();

        public int TriangleCount => Body.TriangleCount + Glow.TriangleCount;

        /// <summary>Computes the normals of both meshes; call once when the shapes are in.</summary>
        public DecorParts Finish()
        {
            Body.RecalculateNormals();
            Glow.RecalculateNormals();
            return this;
        }
    }
}
