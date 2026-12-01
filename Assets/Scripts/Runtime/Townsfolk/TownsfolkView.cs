using System.Collections.Generic;
using CircusGame.DayNight;
using CircusGame.Player;
using UnityEngine;

namespace CircusGame.Townsfolk
{
    /// <summary>
    /// Shows the townsfolk on every machine: they are out by day and gone home at night (NA-4), and a townsperson turns
    /// to face the local player who comes within talking range. It only reads state.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TownsfolkView : MonoBehaviour
    {
        Dictionary<Townsperson, GameObject> m_Figures;

        /// <summary>True when the townsfolk are out (by day, or before the day/night cycle runs).</summary>
        public static bool AreOut
        {
            get
            {
                var cycle = DayNightCycle.Current;
                return cycle == null || !cycle.IsRunning || !cycle.State.IsNight;
            }
        }

        /// <summary>Takes the figures built by <see cref="TownsfolkLevel"/>.</summary>
        public void Initialize(Dictionary<Townsperson, GameObject> figures)
        {
            m_Figures = figures;
        }

        void Update()
        {
            if (m_Figures == null)
            {
                return;
            }

            var visible = AreOut;
            var local = FirstPersonPlayer.Local;
            foreach (var pair in m_Figures)
            {
                var figure = pair.Value;
                if (figure == null)
                {
                    continue;
                }

                if (figure.activeSelf != visible)
                {
                    figure.SetActive(visible);
                }

                if (!visible)
                {
                    continue;
                }

                var home = Quaternion.Euler(0f, TownsfolkCatalog.Yaw(pair.Key), 0f);
                var target = home;
                if (local != null)
                {
                    var toPlayer = local.transform.position - figure.transform.position;
                    toPlayer.y = 0f;
                    if (toPlayer.sqrMagnitude > 0.01f && toPlayer.magnitude <= TownsfolkTuning.FacePlayerRadius)
                    {
                        target = Quaternion.LookRotation(toPlayer, Vector3.up);
                    }
                }

                figure.transform.rotation = Quaternion.RotateTowards(figure.transform.rotation, target, TownsfolkTuning.TurnDegreesPerSecond * Time.deltaTime);
            }
        }
    }
}
