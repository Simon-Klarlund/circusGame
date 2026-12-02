using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>Extra street dressing for Braila (GFX-25): fountain, flower boxes, a handcart, bicycles, hanging laundry and a newspaper stand.</summary>
    public sealed partial class BrailaStreetLife
    {
        static readonly Color k_Stone = new Color(0.72f, 0.70f, 0.64f);
        static readonly Color k_Water = new Color(0.42f, 0.62f, 0.72f);
        static readonly Color k_Leaf = new Color(0.30f, 0.48f, 0.26f);
        static readonly Color k_Pot = new Color(0.62f, 0.34f, 0.22f);

        void StreetDetails(Transform side, System.Random random, int index, float length)
        {
            var houseZ = -k_StreetCentre - k_StreetHalfWidth - 1.2f;
            if (index % 2 == 0)
            {
                Fountain(side, new Vector3(-length * 0.5f + 40f, 0f, -k_StreetCentre + 0.2f));
            }

            Handcart(side, new Vector3(length * 0.5f - 30f, 0f, -k_StreetCentre - 1.3f), random);
            Bicycle(side, new Vector3(-8f, 0f, -k_StreetCentre - 1.6f), 8f);
            Bicycle(side, new Vector3(-7.4f, 0f, -k_StreetCentre - 1.5f), -12f);
            NewspaperStand(side, new Vector3(18f, 0f, -k_StreetCentre - 1.2f));
            for (var x = -length * 0.5f + 12f; x < length * 0.5f - 10f; x += 17f + (float)random.NextDouble() * 6f)
            {
                FlowerBox(side, new Vector3(x, 1.1f, houseZ), random);
                if (random.NextDouble() < 0.35)
                {
                    Laundry(side, new Vector3(x + 3f, 4.2f, houseZ - 0.5f), random);
                }
            }
        }

        void Fountain(Transform parent, Vector3 position)
        {
            var fountain = Group(parent, "Fountain", position);
            Shape(PrimitiveType.Cylinder, fountain, "Basin", new Vector3(0f, 0.3f, 0f), new Vector3(3.2f, 0.3f, 3.2f), k_Stone);
            Shape(PrimitiveType.Cylinder, fountain, "Water", new Vector3(0f, 0.55f, 0f), new Vector3(2.8f, 0.02f, 2.8f), k_Water);
            Shape(PrimitiveType.Cylinder, fountain, "Column", new Vector3(0f, 1f, 0f), new Vector3(0.4f, 0.8f, 0.4f), k_Stone);
            Shape(PrimitiveType.Cylinder, fountain, "Bowl", new Vector3(0f, 1.7f, 0f), new Vector3(1.3f, 0.12f, 1.3f), k_Stone);
            Shape(PrimitiveType.Sphere, fountain, "Spout", new Vector3(0f, 2.05f, 0f), new Vector3(0.3f, 0.5f, 0.3f), k_Water);
        }

        void Handcart(Transform parent, Vector3 position, System.Random random)
        {
            var cart = Group(parent, "Handcart", position);
            Box(cart, "Bed", new Vector3(0f, 0.8f, 0f), new Vector3(1.8f, 0.15f, 1f), k_Wood);
            Box(cart, "Side", new Vector3(0f, 1.05f, 0.5f), new Vector3(1.8f, 0.35f, 0.06f), k_Wood * 0.85f);
            Box(cart, "Side", new Vector3(0f, 1.05f, -0.5f), new Vector3(1.8f, 0.35f, 0.06f), k_Wood * 0.85f);
            Box(cart, "Handle", new Vector3(-1.5f, 0.9f, 0f), new Vector3(1.4f, 0.06f, 0.06f), k_Wood * 0.7f);
            foreach (var z in new[] { -0.55f, 0.55f })
            {
                Shape(PrimitiveType.Cylinder, cart, "Wheel", new Vector3(0.2f, 0.5f, z), new Vector3(1f, 0.05f, 1f), k_Metal).localRotation = Quaternion.Euler(90f, 0f, 0f);
            }

            var goods = new[] { k_Gold, new Color(0.45f, 0.62f, 0.30f), k_Red };
            for (var i = 0; i < 5; i++)
            {
                Shape(PrimitiveType.Sphere, cart, "Goods", new Vector3(-0.6f + i * 0.3f, 1.05f, (float)(random.NextDouble() - 0.5) * 0.5f), Vector3.one * 0.3f, goods[random.Next(goods.Length)]);
            }
        }

        void Bicycle(Transform parent, Vector3 position, float yaw)
        {
            var bike = Group(parent, "Bicycle", position);
            bike.localRotation = Quaternion.Euler(0f, yaw, 0f);
            foreach (var x in new[] { -0.55f, 0.55f })
            {
                Shape(PrimitiveType.Cylinder, bike, "Wheel", new Vector3(x, 0.35f, 0f), new Vector3(0.7f, 0.02f, 0.7f), k_Metal).localRotation = Quaternion.Euler(0f, 0f, 90f) * Quaternion.Euler(90f, 0f, 0f);
            }

            Box(bike, "Frame", new Vector3(0f, 0.65f, 0f), new Vector3(1.1f, 0.05f, 0.05f), k_Red);
            Box(bike, "Seat post", new Vector3(-0.3f, 0.7f, 0f), new Vector3(0.04f, 0.5f, 0.04f), k_Red);
            Box(bike, "Seat", new Vector3(-0.3f, 0.97f, 0f), new Vector3(0.25f, 0.05f, 0.12f), k_Metal);
            Box(bike, "Handlebar", new Vector3(0.55f, 0.95f, 0f), new Vector3(0.05f, 0.05f, 0.5f), k_Metal);
        }

        void NewspaperStand(Transform parent, Vector3 position)
        {
            var stand = Group(parent, "Newspaper stand", position);
            Box(stand, "Body", new Vector3(0f, 1f, 0f), new Vector3(1.6f, 2f, 1.1f), k_Blue);
            Box(stand, "Roof", new Vector3(0f, 2.1f, 0f), new Vector3(1.9f, 0.12f, 1.4f), k_Red);
            Box(stand, "Hatch", new Vector3(0f, 1.3f, 0.56f), new Vector3(1.1f, 0.6f, 0.04f), k_Lit);
            for (var i = 0; i < 4; i++)
            {
                Box(stand, "Paper", new Vector3(-0.45f + i * 0.3f, 1.65f, 0.58f), new Vector3(0.25f, 0.3f, 0.02f), i % 2 == 0 ? k_Cream : k_Gold);
            }

            CashModels.BuildBundle(Group(stand, "Cash", new Vector3(0.3f, 1.02f, 0.52f)), m_Base, 50);
        }

        static readonly Color k_Lit = new Color(1f, 0.82f, 0.50f);

        void FlowerBox(Transform parent, Vector3 position, System.Random random)
        {
            var box = Group(parent, "Flower box", position);
            Box(box, "Box", Vector3.zero, new Vector3(1.4f, 0.25f, 0.3f), k_Pot);
            var colours = new[] { k_Red, k_Gold, k_Cream, new Color(0.75f, 0.35f, 0.55f) };
            for (var i = 0; i < 6; i++)
            {
                Shape(PrimitiveType.Sphere, box, "Leaves", new Vector3(-0.55f + i * 0.22f, 0.2f, 0f), Vector3.one * 0.2f, k_Leaf);
                Shape(PrimitiveType.Sphere, box, "Flower", new Vector3(-0.55f + i * 0.22f, 0.32f, 0f), Vector3.one * 0.12f, colours[random.Next(colours.Length)]);
            }
        }

        void Laundry(Transform parent, Vector3 position, System.Random random)
        {
            var line = Group(parent, "Laundry", position);
            Box(line, "Line", Vector3.zero, new Vector3(3f, 0.02f, 0.02f), k_Metal);
            var colours = new[] { k_Cream, k_Blue, k_Red, k_Gold };
            for (var i = 0; i < 4; i++)
            {
                Box(line, "Cloth", new Vector3(-1.1f + i * 0.75f, -0.35f, 0f), new Vector3(0.5f, 0.6f, 0.03f), colours[random.Next(colours.Length)]);
            }
        }
    }
}
