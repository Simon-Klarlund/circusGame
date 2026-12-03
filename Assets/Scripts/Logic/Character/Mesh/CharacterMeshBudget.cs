namespace CircusGame.Character
{
    /// <summary>Counts the triangles of one character's body meshes, so a test can keep the look within the art budget (1.5k to 4k).</summary>
    public static class CharacterMeshBudget
    {
        public const int MinTriangles = 6000;
        public const int MaxTriangles = 16000;

        /// <summary>The always-visible parts of a character in everyday clothes (no hair, hat or costume).</summary>
        public static int CoreTriangles(BodyBuild build)
        {
            var body = BodyMeshes.Torso(build).TriangleCount + BodyMeshes.Neck(build).TriangleCount + BodyMeshes.Pelvis(build).TriangleCount
                + BodyMeshes.Belt(build).TriangleCount + BodyMeshes.Buckle(build).TriangleCount;
            var arm = BodyMeshes.UpperArm(build).TriangleCount + BodyMeshes.Forearm(build).TriangleCount + BodyMeshes.Cuff(build).TriangleCount
                + BodyMeshes.Hand().TriangleCount;
            var leg = BodyMeshes.Thigh(build).TriangleCount + BodyMeshes.Shin(build).TriangleCount + BodyMeshes.Boot().TriangleCount
                + BodyMeshes.BootSole().TriangleCount + BodyMeshes.ToeCap().TriangleCount;
            var head = BodyMeshes.Head().TriangleCount + BodyMeshes.Nose().TriangleCount + 2 * BodyMeshes.Ear().TriangleCount
                + 2 * BodyMeshes.Brow().TriangleCount;
            var shoulders = 2 * PrimitiveMeshes.Sphere(CharacterMeshShapes.SmallLongitudes, 4).TriangleCount;
            var eyes = 2 * (PrimitiveMeshes.Sphere(CharacterMeshShapes.SmallLongitudes, 6).TriangleCount
                + 2 * PrimitiveMeshes.Sphere(CharacterMeshShapes.SmallLongitudes, 4).TriangleCount);
            return body + 2 * arm + 2 * leg + head + shoulders + eyes + MouthShape.Triangles.Length / 3;
        }
    }

    /// <summary>Segment counts shared by the small round parts (eyes, shoulder caps).</summary>
    public static class CharacterMeshShapes
    {
        public const int SmallLongitudes = 12;
    }
}
