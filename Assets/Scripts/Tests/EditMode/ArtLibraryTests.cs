using System.Linq;
using System.Reflection;
using CircusGame.Art;
using NUnit.Framework;
using UnityEngine;

namespace CircusGame.Tests
{
    /// <summary>
    /// Checks that the hand-written ArtLibrary asset really points at the imported CC0 art, and that the decoration code
    /// fits the models where the grey-box expects them. These run in CI, which is the first place the asset is opened.
    /// </summary>
    public sealed class ArtLibraryTests
    {
        static ArtLibrary Library()
        {
            var art = Resources.Load<ArtLibrary>("ArtLibrary");
            Assert.IsNotNull(art, "Assets/Resources/ArtLibrary.asset is missing or isn't an ArtLibrary");
            return art;
        }

        [Test]
        public void EveryTextureIsAssigned()
        {
            var art = Library();
            var textures = typeof(ArtLibrary).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.PropertyType == typeof(Texture2D)).ToList();
            Assert.That(textures, Is.Not.Empty);
            foreach (var property in textures)
            {
                Assert.IsNotNull(property.GetValue(art), property.Name);
            }
        }

        [Test]
        public void EverySoundListHasClips()
        {
            var art = Library();
            var lists = typeof(ArtLibrary).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.PropertyType == typeof(AudioClip[])).ToList();
            Assert.That(lists, Is.Not.Empty);
            foreach (var property in lists)
            {
                var clips = (AudioClip[])property.GetValue(art);
                Assert.That(clips, Is.Not.Empty, property.Name);
                Assert.That(clips, Has.None.Null, property.Name);
            }
        }

        [Test]
        public void ParticlesHaveAMaterial()
        {
            Assert.IsNotNull(ParticleFx.MaterialFor(Library().SmokeParticle), "the Sprites/Default shader is missing");
        }

        [Test]
        public void SkiesUseTheRightShaders()
        {
            var art = Library();
            // The day sky is procedural on purpose (#346: the HDRI showed a lagoon and Venice); the night sky stays a cubemap HDRI.
            Assert.IsNotNull(art.DaySky);
            Assert.AreEqual("Skybox/Procedural", art.DaySky.shader.name, art.DaySky.name);
            Assert.IsNotNull(art.NightSky);
            // Procedural: the rooftop_night HDRI showed a building floating above the hills (#479).
            Assert.AreEqual("Skybox/Procedural", art.NightSky.shader.name, art.NightSky.name);
            Assert.IsNotNull(art.NightSky.GetTexture("_Tex"), art.NightSky.name);
        }

        [Test]
        public void EveryModelIsAssignedAndHasMeshes()
        {
            var art = Library();
            var models = new[] { art.Truck, art.TruckWheel }.Concat(art.Buildings).Concat(art.Trees).Concat(art.StreetCars)
                .Concat(art.Props.Select(p => p.Model)).ToList();
            Assert.That(art.Buildings.Length, Is.GreaterThan(4));
            Assert.That(art.Trees.Length, Is.GreaterThan(2));
            foreach (var model in models)
            {
                Assert.IsNotNull(model);
                Assert.That(model.GetComponentsInChildren<Renderer>(true), Is.Not.Empty, model.name);
                Assert.That(ModelPlacer.LocalBounds(model.transform).size.y, Is.GreaterThan(0f), model.name);
            }
        }

        [Test]
        public void EveryPropNameIsInTheLibrary()
        {
            var art = Library();
            foreach (var name in PropNames.All)
            {
                Assert.IsNotNull(art.Prop(name), name);
            }

            Assert.IsNull(art.Prop("no such prop"));
        }

        [Test]
        public void TruckModelFacesForward()
        {
            var truck = Library().Truck;
            var front = truck.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("wheel-front"));
            var back = truck.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("wheel-back"));
            Assert.IsNotNull(front);
            Assert.IsNotNull(back);
            var root = truck.transform;
            Assert.That(root.InverseTransformPoint(front.position).z, Is.GreaterThan(root.InverseTransformPoint(back.position).z));
        }

        [Test]
        public void PlacedModelHasTheWantedHeightAndStandsOnTheGround()
        {
            var parent = new GameObject("Parent");
            try
            {
                var placed = ModelPlacer.Place(Library().Buildings[0], parent.transform, "House", new Vector3(3f, 0f, 4f), 90f, 8f);
                var bounds = ModelPlacer.LocalBounds(placed.transform);
                Assert.AreEqual(8f, bounds.size.y, 0.01f);
                Assert.AreEqual(0f, bounds.min.y, 0.01f);
                Assert.AreEqual(0f, bounds.center.x, 0.01f);
                Assert.AreEqual(0f, bounds.center.z, 0.01f);
                Assert.That(placed.GetComponentsInChildren<Collider>(true), Is.Empty);
            }
            finally
            {
                Object.DestroyImmediate(parent);
            }
        }

        [Test]
        public void TruckSkinFitsTheModelToTheGreyboxCab()
        {
            var truck = new GameObject("Truck");
            try
            {
                var body = new GameObject("Body").transform;
                body.SetParent(truck.transform, false);
                var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
                roof.name = "Cab Roof";
                roof.transform.SetParent(body, false);
                var bed = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bed.name = "Bed";
                bed.transform.SetParent(body, false);

                var skin = truck.AddComponent<TruckSkin>();
                skin.Dress(Library());

                Assert.IsTrue(skin.Dressed);
                Assert.IsTrue(roof.GetComponent<Renderer>().enabled, "the grey-box roof stays just inside the model: it is what the driver sees (#422)");
                Assert.IsTrue(bed.GetComponent<Renderer>().enabled, "the bed stays as the wooden deck");
                Assert.IsNotNull(roof.GetComponent<Collider>(), "colliders are untouched");

                var model = body.Find("Truck model");
                Assert.IsNotNull(model);
                var bounds = ModelPlacer.LocalBounds(model);
                Assert.AreEqual(TruckSkin.ModelHeight, bounds.size.y, 0.02f);
                // The generated truck (#450) is built in the body's frame, so it sits at the origin; only the front bumper (a chrome bar and plate)
                // stands up to 0.2 m ahead of the grey-box front, where the lamps' lens quads (FrontZ + 0.03) sit on the fascia behind it.
                Assert.AreEqual(0f, model.localPosition.z, 0.001f);
                Assert.That(model.localPosition.z + bounds.max.z, Is.InRange(TruckSkin.FrontZ, TruckSkin.FrontZ + 0.2f));
                Assert.That(bounds.size.x, Is.InRange(2.0f, 3.0f), "about as wide as the grey-box truck");
            }
            finally
            {
                Object.DestroyImmediate(truck);
            }
        }

        [Test]
        public void TilingKeepsTexturesAtTheSameWorldSize()
        {
            Assert.AreEqual(new Vector2(15f, 15f), SurfaceSkin.Tiling(new Vector3(60f, 1f, 60f), 4f));
            Assert.AreEqual(new Vector2(30f, 1.5f), SurfaceSkin.Tiling(new Vector3(60f, 3f, 1f), 2f));
            Assert.AreEqual(new Vector2(1f, 1f), SurfaceSkin.Tiling(new Vector3(0.2f, 0.1f, 0.3f), 2f), "never below one repeat");
        }

        [Test]
        public void BrailaHasAPalette()
        {
            var braila = CityPalette.Braila;
            Assert.That(braila.Facades.Length, Is.GreaterThanOrEqualTo(4));
            Assert.That(braila.FogEnd, Is.GreaterThan(braila.FogStart));
        }
    }
}
