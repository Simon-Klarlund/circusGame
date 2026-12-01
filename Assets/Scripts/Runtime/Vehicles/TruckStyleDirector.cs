using UnityEngine;

namespace CircusGame.Vehicles
{
    /// <summary>
    /// Puts the truck's styling (<see cref="TruckStyleView"/>) and cargo area (<see cref="TruckCargoView"/>, #79) on the
    /// truck as soon as it exists, on every machine, like <c>TruckAudioDirector</c> does for sound. Keeps
    /// <c>TruckController</c> free of this work.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckStyleDirector : MonoBehaviour
    {
        const float k_CheckSeconds = 0.5f;

        float m_NextCheck;

        void Update()
        {
            if (Time.unscaledTime < m_NextCheck)
            {
                return;
            }

            m_NextCheck = Time.unscaledTime + k_CheckSeconds;
            var truck = TruckController.Current;
            if (truck == null || !truck.IsSpawned)
            {
                return;
            }

            if (!truck.TryGetComponent<TruckStyleView>(out _))
            {
                truck.gameObject.AddComponent<TruckStyleView>().Initialize(truck);
            }

            if (!truck.TryGetComponent<TruckCargoView>(out _))
            {
                truck.gameObject.AddComponent<TruckCargoView>().Initialize(truck);
            }
        }
    }
}
