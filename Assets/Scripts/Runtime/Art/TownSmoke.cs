using System.Collections.Generic;
using CircusGame.Settings;
using CircusGame.World;
using CircusGame.UI;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// Thin chimney smoke over some of the backdrop houses (GFX-9), so the town around the yard feels lived in. Every
    /// fourth house gets a slow grey plume from the top of its roof; a fixed order means every client sees the same
    /// chimneys. Off on the Lav graphics preset. Pure decoration.
    /// </summary>
    public sealed class TownSmoke : MonoBehaviour
    {
        const int k_EveryNth = 4;
        const float k_UpdateSeconds = 1f;
        const float k_Rate = 1.4f;

        ParticleSystem[] m_Plumes = new ParticleSystem[0];
        float m_NextUpdate;
        bool? m_On;

        public void Initialize(ArtLibrary art, GameObject backdrop, IReadOnlyList<TownBuilding> town)
        {
            if (art == null || art.SmokeParticle == null || (backdrop == null && (town == null || town.Count == 0)))
            {
                enabled = false;
                return;
            }

            var plumes = new List<ParticleSystem>();
            var index = 0;
            if (backdrop != null)
            {
                foreach (Transform house in backdrop.transform)
                {
                    if (!house.name.StartsWith("House") || index++ % k_EveryNth != 1)
                    {
                        continue;
                    }

                    var renderers = house.GetComponentsInChildren<Renderer>();
                    if (renderers.Length == 0)
                    {
                        continue;
                    }

                    var bounds = renderers[0].bounds;
                    foreach (var renderer in renderers)
                    {
                        bounds.Encapsulate(renderer.bounds);
                    }

                    // A little off-centre, as chimneys usually are.
                    AddPlume(art, plumes, new Vector3(bounds.center.x + bounds.extents.x * 0.3f, bounds.max.y - 0.3f, bounds.center.z - bounds.extents.z * 0.2f));
                }
            }

            // Town houses (#406) are static-batched, so their chimneys come from the layout data; pitched-roof houses only.
            if (town != null)
            {
                var count = 0;
                foreach (var building in town)
                {
                    if (building.Kind == BuildingKind.MillChimney)
                    {
                        AddPlume(art, plumes, new Vector3(building.X, building.Height + 0.9f, building.Z)); // the old mill's tall brick chimney (#442)
                    }

                    if ((building.Kind == BuildingKind.House || building.Kind == BuildingKind.Row) && building.Roof == RoofKind.Pitched && count++ % k_EveryNth == 1)
                    {
                        // Out of the generated chimney's top (#437), turned with the house.
                        var (cx, cz, top) = BuildingFacade.Chimney(building);
                        var (fx, fz) = building.Forward;
                        AddPlume(art, plumes, new Vector3(building.X + fz * cx + fx * cz, top + 0.3f, building.Z - fx * cx + fz * cz));
                    }
                }
            }

            m_Plumes = plumes.ToArray();
            Refresh();
        }

        void AddPlume(ArtLibrary art, List<ParticleSystem> plumes, Vector3 top)
        {
            var plume = ParticleFx.Loop("Chimney smoke", transform, Vector3.zero, k_Rate, new ParticleFx.Settings
            {
                Texture = art.SmokeParticle,
                ColorA = new Color(0.86f, 0.87f, 0.9f, 0.22f),
                ColorB = new Color(0.78f, 0.8f, 0.84f, 0.16f),
                Lifetime = new Vector2(5f, 8f),
                Speed = new Vector2(0.4f, 0.8f),
                Size = new Vector2(0.6f, 1f),
                Gravity = -0.03f,
                Radius = 0.2f,
                EndSize = 5f,
            });

            if (plume != null)
            {
                plume.transform.position = top;
                plume.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
                plumes.Add(plume);
            }
        }

        void Update()
        {
            if (Time.unscaledTime >= m_NextUpdate)
            {
                m_NextUpdate = Time.unscaledTime + k_UpdateSeconds;
                Refresh();
            }
        }

        void Refresh()
        {
            var on = GraphicsOptions.Quality != GraphicsQuality.Low;
            if (m_On == on)
            {
                return;
            }

            m_On = on;
            foreach (var plume in m_Plumes)
            {
                if (on)
                {
                    plume.Play();
                }
                else
                {
                    plume.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
        }
    }
}
