using System.Collections.Generic;
using UnityEngine;

namespace CircusGame.Stage
{
    /// <summary>
    /// Shows the shared layout on this machine: builds a view per part, makes tall structures sway, and turns
    /// parts that fell or toppled into loose physics debris for a few seconds. Everything here is local and
    /// cosmetic; the layout itself comes from <see cref="StageBuildNetwork"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StageBuildWorld : MonoBehaviour
    {
        const float k_LeanDegrees = 2.5f;
        const float k_SwayDegrees = 2f;
        const float k_DebrisSeconds = 6f;
        const float k_MinAngleStep = 0.05f;

        readonly Dictionary<int, PartView> m_Views = new Dictionary<int, PartView>();
        StageBuildNetwork m_Network;
        StagePalette m_Palette;
        Transform m_Root;

        /// <summary>Raised on this machine when parts fall or topple, with an English line for the HUD.</summary>
        public event System.Action<string> Announced;

        public void Initialize(StageBuildNetwork network, StagePalette palette)
        {
            m_Network = network;
            m_Palette = palette;
            m_Root = new GameObject("Stage parts").transform;
            m_Network.PartAdded += OnPartAdded;
            m_Network.PartsRemoving += OnPartsRemoving;
            m_Network.LayoutReset += OnLayoutReset;
        }

        void OnDestroy()
        {
            if (m_Network != null)
            {
                m_Network.PartAdded -= OnPartAdded;
                m_Network.PartsRemoving -= OnPartsRemoving;
                m_Network.LayoutReset -= OnLayoutReset;
            }
        }

        void OnPartAdded(StagePart part)
        {
            RemoveView(part.Id);
            var root = StagePartVisuals.Build(part, m_Palette, null, true);
            root.transform.SetParent(m_Root, true);
            root.AddComponent<StagePartTag>().Setup(part.Id);
            m_Views.Add(part.Id, new PartView
            {
                Root = root,
                Part = part,
                RestPosition = root.transform.position,
                RestRotation = root.transform.rotation,
            });
        }

        void OnPartsRemoving(IReadOnlyList<int> ids, RemovalReason reason, Vector2 direction)
        {
            var count = 0;
            foreach (var id in ids)
            {
                if (!m_Views.TryGetValue(id, out var view))
                {
                    continue;
                }

                m_Views.Remove(id);
                count++;
                if (reason == RemovalReason.Removed)
                {
                    Destroy(view.Root);
                }
                else
                {
                    MakeDebris(view, reason == RemovalReason.Toppled ? direction : Vector2.zero);
                }
            }

            var line = StageTexts.ForRemoval(reason, count);
            if (count > 0 && line.Length > 0)
            {
                Announced?.Invoke(line);
            }
        }

        void OnLayoutReset()
        {
            foreach (var view in m_Views.Values)
            {
                Destroy(view.Root);
            }

            m_Views.Clear();
            foreach (var part in m_Network.Layout.Parts)
            {
                OnPartAdded(part);
            }
        }

        void RemoveView(int id)
        {
            if (m_Views.TryGetValue(id, out var view))
            {
                Destroy(view.Root);
                m_Views.Remove(id);
            }
        }

        void LateUpdate()
        {
            if (m_Network == null)
            {
                return;
            }

            var deltaTime = Time.deltaTime;
            var smoothing = 1f - Mathf.Exp(-5f * deltaTime);
            foreach (var structure in m_Network.Structures)
            {
                // Lean towards where the weight is, plus a slow wobble for tall, narrow builds.
                var lean = Mathf.Min(structure.Lean, 1.2f) * k_LeanDegrees;
                var frequency = 0.7f / Mathf.Sqrt(Mathf.Max(1f, structure.HeightMeters));
                var wobble = structure.Sway * k_SwayDegrees * Mathf.Sin((Time.time * frequency + structure.Key * 0.37f) * 2f * Mathf.PI);
                var direction = new Vector3(structure.LeanDirection.x, 0f, structure.LeanDirection.y);
                var axis = Vector3.Cross(Vector3.up, direction);
                var pivot = StageGrid.ToWorld(new Vector3(structure.BaseCenter.x, 0f, structure.BaseCenter.y));

                foreach (var id in structure.PartIds)
                {
                    if (!m_Views.TryGetValue(id, out var view) || view.Root == null)
                    {
                        continue;
                    }

                    view.Lean = Mathf.Lerp(view.Lean, lean, smoothing);
                    var angle = view.Lean + wobble;
                    var atRest = Mathf.Abs(angle) < 0.01f || axis.sqrMagnitude < 1e-6f;
                    var appliedAngle = atRest ? 0f : angle;
                    var appliedAxis = atRest ? Vector3.zero : axis;
                    var appliedPivot = atRest ? Vector3.zero : pivot;
                    if (Mathf.Abs(appliedAngle - view.AppliedAngle) < k_MinAngleStep &&
                        (appliedAxis - view.AppliedAxis).sqrMagnitude < 1e-6f &&
                        (appliedPivot - view.AppliedPivot).sqrMagnitude < 1e-6f)
                    {
                        continue;
                    }

                    view.AppliedAngle = appliedAngle;
                    view.AppliedAxis = appliedAxis;
                    view.AppliedPivot = appliedPivot;
                    if (atRest)
                    {
                        view.Root.transform.SetPositionAndRotation(view.RestPosition, view.RestRotation);
                        continue;
                    }

                    var tilt = Quaternion.AngleAxis(angle, axis.normalized);
                    view.Root.transform.SetPositionAndRotation(
                        pivot + tilt * (view.RestPosition - pivot),
                        tilt * view.RestRotation);
                }
            }
        }

        void MakeDebris(PartView view, Vector2 toppleDirection)
        {
            var root = view.Root;
            if (root == null)
            {
                return;
            }

            Destroy(root.GetComponent<StagePartTag>());
            root.AddComponent<StageDebris>();
            var animator = root.GetComponent<StagePartAnimator>();
            if (animator != null)
            {
                animator.enabled = false;
            }

            var body = root.AddComponent<Rigidbody>();
            body.mass = Mathf.Max(1f, view.Part.Definition.MassFor(view.Part.Length));
            body.interpolation = RigidbodyInterpolation.Interpolate;
            if (toppleDirection.sqrMagnitude > 0f)
            {
                var direction = new Vector3(toppleDirection.x, 0f, toppleDirection.y).normalized;
                body.angularVelocity = Vector3.Cross(Vector3.up, direction) * 1.2f;
                body.linearVelocity = direction * 0.8f;
            }

            Destroy(root, k_DebrisSeconds);
        }

        sealed class PartView
        {
            public GameObject Root;
            public StagePart Part;
            public Vector3 RestPosition;
            public Quaternion RestRotation;
            public float Lean;

            // What was last written to the transform, so unchanged parts aren't touched every frame.
            public float AppliedAngle;
            public Vector3 AppliedAxis;
            public Vector3 AppliedPivot;
        }
    }
}
