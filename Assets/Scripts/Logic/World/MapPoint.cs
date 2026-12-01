namespace CircusGame.World
{
    /// <summary>A spot on the phone map, as shares of the map's width and height (0 to 1, y grows downwards, north is up).</summary>
    public readonly struct MapPoint
    {
        public MapPoint(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float X { get; }

        public float Y { get; }
    }
}
