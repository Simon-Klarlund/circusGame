using System;
using System.Collections.Generic;

namespace CircusGame.World
{
    /// <summary>A label's box in panel pixels with how much it matters.</summary>
    public readonly struct MapLabelBox
    {
        public MapLabelBox(float left, float top, float width, float height, int priority)
        {
            Left = left;
            Top = top;
            Width = width;
            Height = height;
            Priority = priority;
        }

        public float Left { get; }
        public float Top { get; }
        public float Width { get; }
        public float Height { get; }
        public int Priority { get; }
    }

    /// <summary>Which map labels are drawn: the most important first, none that overlap or run off the panel (#492).</summary>
    public static class MapLabels
    {
        public const int PriorityYou = 100;
        public const int PriorityDistrict = 10;

        /// <summary>Districts are big words for the zoomed-out map; zoomed in they only get in the way (pixels per metre).</summary>
        public const float DistrictMaxScale = 1.2f;

        const float Padding = 2f;

        public static int PriorityFor(MapPlaceKind kind)
        {
            switch (kind)
            {
                case MapPlaceKind.Lot: return 80;
                case MapPlaceKind.DropOff: return 70;
                case MapPlaceKind.Police: return 60;
                case MapPlaceKind.Landmark: return 50;
                default: return 40;
            }
        }

        /// <summary>The smallest zoom (pixels per metre) at which a place's name is a candidate.</summary>
        public static float MinScaleFor(MapPlaceKind kind)
        {
            switch (kind)
            {
                case MapPlaceKind.Landmark: return 0.5f;
                case MapPlaceKind.Folk: return 0.9f;
                default: return 0f;
            }
        }

        /// <summary>Fills <paramref name="visible"/> (same length as <paramref name="boxes"/>) with the labels to draw.</summary>
        public static void Pick(IReadOnlyList<MapLabelBox> boxes, float viewWidth, float viewHeight, bool[] visible)
        {
            var order = new List<int>(boxes.Count);
            for (var i = 0; i < boxes.Count; i++)
            {
                visible[i] = false;
                order.Add(i);
            }

            order.Sort((a, b) => boxes[a].Priority != boxes[b].Priority ? boxes[b].Priority.CompareTo(boxes[a].Priority) : a.CompareTo(b));
            var taken = new List<int>();
            foreach (var i in order)
            {
                var box = boxes[i];
                if (box.Left < 0f || box.Top < 0f || box.Left + box.Width > viewWidth || box.Top + box.Height > viewHeight)
                {
                    continue;
                }

                var clash = false;
                foreach (var j in taken)
                {
                    var other = boxes[j];
                    if (box.Left < other.Left + other.Width + Padding && other.Left < box.Left + box.Width + Padding &&
                        box.Top < other.Top + other.Height + Padding && other.Top < box.Top + box.Height + Padding)
                    {
                        clash = true;
                        break;
                    }
                }

                if (!clash)
                {
                    visible[i] = true;
                    taken.Add(i);
                }
            }
        }
    }
}
