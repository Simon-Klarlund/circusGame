using System.Collections.Generic;
using CircusGame.Character;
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
        readonly Dictionary<Townsperson, float> m_Base = new Dictionary<Townsperson, float>();
        readonly Dictionary<Townsperson, float> m_Greet = new Dictionary<Townsperson, float>();
        Townsperson? m_Reacting;
        float m_ReactStart;
        TownsfolkNetwork m_Network;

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

        void OnDestroy()
        {
            if (m_Network != null)
            {
                m_Network.Message -= OnMessage;
            }
        }

        /// <summary>Whoever the local player is closest to nods and hops when an answer comes in (GFX-29).</summary>
        void OnMessage(string text)
        {
            var local = FirstPersonPlayer.Local;
            if (local == null || m_Figures == null)
            {
                return;
            }

            var best = float.MaxValue;
            foreach (var pair in m_Figures)
            {
                if (pair.Value == null)
                {
                    continue;
                }

                var distance = (pair.Value.transform.position - local.transform.position).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    m_Reacting = pair.Key;
                    m_ReactStart = Time.time;
                }
            }
        }

        void Update()
        {
            if (m_Figures == null)
            {
                return;
            }

            if (m_Network == null && TownsfolkNetwork.Current != null)
            {
                m_Network = TownsfolkNetwork.Current;
                m_Network.Message += OnMessage;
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

                // Life: a slow breath, and a little hop of greeting the moment the player walks up (GFX-27).
                var breath = 1f + Mathf.Sin(Time.time * 1.6f + (int)pair.Key * 1.9f) * 0.012f;
                var near = local != null && (local.transform.position - figure.transform.position).magnitude <= TownsfolkTuning.FacePlayerRadius;
                m_Greet.TryGetValue(pair.Key, out var greet);
                if (near && greet <= 0f && !m_Greet.ContainsKey(pair.Key))
                {
                    greet = 1f;
                }

                greet = Mathf.MoveTowards(greet, 0f, Time.deltaTime * 2.5f);
                m_Greet[pair.Key] = greet; // the key stays while the player is near, so it greets once per visit
                if (!near)
                {
                    m_Greet.Remove(pair.Key);
                }

                figure.transform.localScale = new Vector3(1f, breath, 1f);
                var age = Time.time - m_ReactStart;
                var reacting = m_Reacting == pair.Key && age < InteractionMotion.NodSeconds;
                var hop = Mathf.Abs(Mathf.Sin(greet * Mathf.PI * 2f)) * 0.12f * greet + (reacting ? InteractionMotion.NodHop(age) : 0f);
                var position = figure.transform.position;
                if (!m_Base.TryGetValue(pair.Key, out var baseY))
                {
                    baseY = position.y;
                    m_Base[pair.Key] = baseY;
                }

                figure.transform.position = new Vector3(position.x, baseY + hop, position.z);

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

                // Yaw turns toward the target; the nod is applied on top as pitch and a small hop, so it never feeds back (GFX-29).
                var yaw = Quaternion.RotateTowards(Quaternion.Euler(0f, figure.transform.eulerAngles.y, 0f), target, TownsfolkTuning.TurnDegreesPerSecond * Time.deltaTime);
                figure.transform.rotation = yaw * Quaternion.Euler(reacting ? InteractionMotion.NodPitch(age) : 0f, 0f, 0f);
            }
        }
    }
}
