using System.Collections.Generic;
using UnityEngine;

namespace CircusGame.PreShow
{
    /// <summary>
    /// The people in the ticket line (SH-1, SH-3): grey-box figures that walk up the street, wait in the line the host
    /// counts, shuffle forward and walk into the tent when let in, or run off when scared. Local only and without
    /// colliders; every machine builds the same picture from the synced <see cref="PreShowCrowd"/> numbers, and the
    /// host's pickpocket check uses the same slots (<see cref="PreShowSpots.QueueSlot"/>).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PreShowQueueView : MonoBehaviour
    {
        const float k_WalkSpeed = 2.2f;
        const float k_RunSpeed = 4.5f;

        sealed class Person
        {
            public Transform Root;
            public Vector3 Goal;
            public bool Leaving;
            public float Speed = k_WalkSpeed;
        }

        readonly List<Person> m_Waiting = new List<Person>();
        readonly List<Person> m_Leaving = new List<Person>();
        int m_LastInside;
        int m_Made;

        void Update()
        {
            var network = PreShowNetwork.Current;
            if (network == null || !network.IsOnline || !network.IsActive)
            {
                Clear();
                m_LastInside = 0;
                return;
            }

            var crowd = network.Crowd;
            var tuning = crowd.Tuning;
            Reconcile(crowd, tuning);
            for (var i = 0; i < m_Waiting.Count; i++)
            {
                m_Waiting[i].Goal = PreShowSpots.QueueSlot(i, tuning);
                Move(m_Waiting[i]);
            }

            for (var i = m_Leaving.Count - 1; i >= 0; i--)
            {
                Move(m_Leaving[i]);
                if ((m_Leaving[i].Root.position - m_Leaving[i].Goal).sqrMagnitude < 0.04f)
                {
                    Destroy(m_Leaving[i].Root.gameObject);
                    m_Leaving.RemoveAt(i);
                }
            }
        }

        void OnDestroy() => Clear();

        void Reconcile(PreShowCrowd crowd, PreShowTuning tuning)
        {
            var admitted = Mathf.Max(0, crowd.Inside - m_LastInside);
            m_LastInside = crowd.Inside;

            // The first time we look the line may already be there: put people straight in their places.
            while (m_Waiting.Count < crowd.Queue)
            {
                var person = Make(PreShowSpots.QueueArrival(tuning));
                m_Waiting.Add(person);
            }

            while (m_Waiting.Count > crowd.Queue)
            {
                var front = m_Waiting[0];
                m_Waiting.RemoveAt(0);
                front.Leaving = true;
                if (admitted > 0)
                {
                    admitted--;
                    front.Goal = PreShowSpots.Entrance;
                }
                else
                {
                    front.Goal = PreShowSpots.QueueArrival(tuning);
                    front.Speed = k_RunSpeed;
                }

                m_Leaving.Add(front);
            }
        }

        static void Move(Person person)
        {
            var position = person.Root.position;
            var to = person.Goal - position;
            to.y = 0f;
            var step = person.Speed * Time.deltaTime;
            if (to.sqrMagnitude <= step * step)
            {
                person.Root.position = new Vector3(person.Goal.x, position.y, person.Goal.z);
                if (!person.Leaving)
                {
                    // Waiting people face the booth.
                    person.Root.rotation = Quaternion.Slerp(person.Root.rotation, Quaternion.identity, 8f * Time.deltaTime);
                }

                return;
            }

            var direction = to.normalized;
            person.Root.position = position + direction * step;
            person.Root.rotation = Quaternion.Slerp(person.Root.rotation, Quaternion.LookRotation(direction, Vector3.up), 10f * Time.deltaTime);
        }

        Person Make(Vector3 at)
        {
            var root = new GameObject("Queue person").transform;
            root.SetParent(transform, false);
            root.position = at;
            var hue = Mathf.Repeat(m_Made++ * 0.173f, 1f);
            var coat = Color.HSVToRGB(hue, 0.45f, 0.65f);
            AddPart(root, PrimitiveType.Capsule, new Vector3(0f, 0.9f, 0f), new Vector3(0.55f, 0.85f, 0.55f), coat);
            AddPart(root, PrimitiveType.Sphere, new Vector3(0f, 1.78f, 0f), new Vector3(0.38f, 0.38f, 0.38f), new Color(0.86f, 0.70f, 0.58f));
            return new Person { Root = root };
        }

        static void AddPart(Transform parent, PrimitiveType type, Vector3 localPosition, Vector3 scale, Color color)
        {
            var part = GameObject.CreatePrimitive(type);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = scale;
            Destroy(part.GetComponent<Collider>());
            part.GetComponent<Renderer>().material.color = color;
        }

        void Clear()
        {
            foreach (var person in m_Waiting)
            {
                if (person.Root != null)
                {
                    Destroy(person.Root.gameObject);
                }
            }

            foreach (var person in m_Leaving)
            {
                if (person.Root != null)
                {
                    Destroy(person.Root.gameObject);
                }
            }

            m_Waiting.Clear();
            m_Leaving.Clear();
        }
    }
}
