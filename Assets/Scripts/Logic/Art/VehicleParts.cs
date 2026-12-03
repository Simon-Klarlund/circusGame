using CircusGame.Character;
using CircusGame.World;

namespace CircusGame.Art
{
    /// <summary>
    /// A vehicle or item as two meshes (#450): <see cref="Paint"/> is the body, drawn with a material that takes the paint colour (so the
    /// shop's paint jobs and the traffic colours still work), and the trim mesh carries its own colour per vertex (chrome, glass, tyres,
    /// lamps, logos). Both carry hand-painted shade, so one vertex-shade material draws them.
    /// </summary>
    public sealed class VehicleParts
    {
        readonly MeshData m_Trim = new MeshData();

        /// <summary>The painted body. White vertex tint; the material colour is the paint.</summary>
        public MeshData Paint { get; } = new MeshData();

        /// <summary>Everything that is not paint, with its own vertex colours.</summary>
        public MeshData TrimData => m_Trim;

        /// <summary>The trim mesh with the vertex tint set to <paramref name="colour"/>, ready for a shape call.</summary>
        public MeshData Trim(Rgb colour) => m_Trim.SetTint(colour.R, colour.G, colour.B);

        public int TriangleCount => Paint.TriangleCount + m_Trim.TriangleCount;

        /// <summary>Computes the normals of both meshes; call once when the shapes are in.</summary>
        public VehicleParts Finish()
        {
            Paint.RecalculateNormals();
            m_Trim.RecalculateNormals();
            return this;
        }
    }
}

namespace CircusGame.Art
{
    /// <summary>Wall frames for mounting parts on a vehicle (#450): the front or back face at a z, or a side face at |x|.</summary>
    public static class Frames
    {
        static readonly Pt s_Up = new Pt(0f, 1f, 0f);

        /// <summary>The face looking along +z at height z; u runs along +x.</summary>
        public static WallFrame FrontAt(float z) => new WallFrame(new Pt(0f, 0f, z), new Pt(1f, 0f, 0f), s_Up, new Pt(0f, 0f, 1f));

        /// <summary>The face looking along -z at z; u runs along -x (right as seen from behind).</summary>
        public static WallFrame BackAt(float z) => new WallFrame(new Pt(0f, 0f, z), new Pt(-1f, 0f, 0f), s_Up, new Pt(0f, 0f, -1f));

        /// <summary>
        /// The side face at |x| = <paramref name="x"/> on <paramref name="side"/> (-1 left, 1 right); u runs along -z on the right and +z on
        /// the left, like a person walking round the vehicle sees it, so a point at z is u = -side * z.
        /// </summary>
        public static WallFrame SideAt(int side, float x) => side > 0
            ? new WallFrame(new Pt(x, 0f, 0f), new Pt(0f, 0f, -1f), s_Up, new Pt(1f, 0f, 0f))
            : new WallFrame(new Pt(-x, 0f, 0f), new Pt(0f, 0f, 1f), s_Up, new Pt(-1f, 0f, 0f));
    }
}
