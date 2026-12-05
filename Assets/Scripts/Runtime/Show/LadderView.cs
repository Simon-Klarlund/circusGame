using CircusGame.Player;
using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>
    /// Draws the ladder on every machine from the state <see cref="ShowDirector"/> replicates, and gives it
    /// colliders while it stands: a top platform to stand on and a thin wall so climbers don't walk through it.
    /// Also answers <see cref="FirstPersonPlayer.ClimbZoneQuery"/> so the local player can climb it.
    /// </summary>
    public sealed class LadderView : MonoBehaviour
    {
        static readonly Color k_Wood = new Color(0.72f, 0.56f, 0.34f);
        static readonly Color k_Top = new Color(0.60f, 0.45f, 0.28f);

        Transform m_Visual;
        Collider m_Platform;
        Collider m_Wall;

        /// <summary>The drawn ladder (inactive while there is no show). The show replay records its pose (#20).</summary>
        public Transform Visual => m_Visual;

        public void Initialize(Material baseMaterial)
        {
            var wood = GreyboxShapes.Tinted(baseMaterial, k_Wood, "Ladder wood");
            var top = GreyboxShapes.Tinted(baseMaterial, k_Top, "Ladder top");

            m_Visual = new GameObject("Ladder").transform;
            m_Visual.SetParent(transform, false);

            var height = LadderGeometry.Height;
            var halfWidth = LadderGeometry.Width * 0.5f;
            GreyboxShapes.Part(PrimitiveType.Cube, "Rail L", m_Visual, new Vector3(-halfWidth, height * 0.5f, 0f), new Vector3(0.07f, height, 0.07f), wood);
            GreyboxShapes.Part(PrimitiveType.Cube, "Rail R", m_Visual, new Vector3(halfWidth, height * 0.5f, 0f), new Vector3(0.07f, height, 0.07f), wood);
            for (var y = 0.35f; y < height - 0.1f; y += 0.4f)
            {
                GreyboxShapes.Part(PrimitiveType.Cube, "Rung", m_Visual, new Vector3(0f, y, 0f), new Vector3(LadderGeometry.Width, 0.05f, 0.05f), wood);
            }

            // Back legs, so it reads as a stepladder that can stand on its own.
            var leg = GreyboxShapes.Part(PrimitiveType.Cube, "Back leg L", m_Visual, new Vector3(-halfWidth, height * 0.5f, 0.45f), new Vector3(0.06f, height, 0.06f), wood);
            leg.transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            leg = GreyboxShapes.Part(PrimitiveType.Cube, "Back leg R", m_Visual, new Vector3(halfWidth, height * 0.5f, 0.45f), new Vector3(0.06f, height, 0.06f), wood);
            leg.transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);

            var platform = GreyboxShapes.Part(PrimitiveType.Cube, "Top platform", m_Visual, LadderGeometry.PlatformCenterLocal,
                LadderGeometry.PlatformSize, top, keepCollider: true);
            m_Platform = platform.GetComponent<Collider>();

            var wall = GreyboxShapes.Part(PrimitiveType.Cube, "Climb wall", m_Visual, new Vector3(0f, 1.7f, 0.08f),
                new Vector3(0.8f, 3.4f, 0.1f), null, keepCollider: true);
            Destroy(wall.GetComponent<MeshRenderer>()); // collider only; a disabled renderer with no material still tripped MaterialGuard
            m_Wall = wall.GetComponent<Collider>();

            FirstPersonPlayer.ClimbZoneQuery = IsInClimbZone;
            SetColliders(false);
            m_Visual.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (FirstPersonPlayer.ClimbZoneQuery == (System.Func<Vector3, bool>)IsInClimbZone)
            {
                FirstPersonPlayer.ClimbZoneQuery = null;
            }
        }

        static bool IsInClimbZone(Vector3 feet)
        {
            var director = ShowDirector.Instance;
            return director != null && director.LadderMode == LadderMode.Standing && Mathf.Abs(director.LadderSway) < 15f &&
                   LadderGeometry.IsInClimbZone(feet, director.LadderPosition, director.LadderYaw, director.LadderSway);
        }

        void LateUpdate()
        {
            var director = ShowDirector.Instance;
            if (m_Visual == null)
            {
                return;
            }

            if (director == null)
            {
                m_Visual.gameObject.SetActive(false);
                SetColliders(false);
                return;
            }

            m_Visual.gameObject.SetActive(true);
            switch (director.LadderMode)
            {
                case LadderMode.InRack:
                    // #354: the ladder stays on the truck until the crew has set the ladders down.
                    var lot = CircusGame.Lot.LotSetupNetwork.Current;
                    m_Visual.gameObject.SetActive(lot == null || !lot.IsOnline || !lot.Setup.IsActive
                        || lot.Setup.StateOf(CircusGame.Lot.LotItem.Ladders) == CircusGame.Lot.LotItemState.Placed);
                    m_Visual.SetPositionAndRotation(ShowArena.LadderRack + new Vector3(0.45f, 0f, 0f),
                        Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(-10f, 0f, 0f));
                    SetColliders(false);
                    break;

                case LadderMode.Carried:
                    var carrier = FirstPersonPlayer.ForClient(director.LadderCarrier);
                    if (carrier != null)
                    {
                        var body = carrier.transform;
                        var forward = body.forward;
                        m_Visual.SetPositionAndRotation(body.position + body.right * 0.5f + Vector3.up * 0.9f - forward * 1.4f,
                            body.rotation * Quaternion.Euler(90f, 0f, 0f));
                    }

                    SetColliders(false);
                    break;

                case LadderMode.Standing:
                    m_Visual.SetPositionAndRotation(director.LadderPosition, LadderGeometry.Rotation(director.LadderYaw, director.LadderSway));
                    SetColliders(true);
                    break;

                case LadderMode.Fallen:
                    var side = director.LadderSway >= 0f ? 1f : -1f;
                    m_Visual.SetPositionAndRotation(director.LadderPosition + Vector3.up * 0.05f,
                        LadderGeometry.Rotation(director.LadderYaw, side * 88f));
                    SetColliders(false);
                    break;
            }
        }

        void SetColliders(bool enabled)
        {
            if (m_Platform != null && m_Platform.enabled != enabled) m_Platform.enabled = enabled;
            if (m_Wall != null && m_Wall.enabled != enabled) m_Wall.enabled = enabled;
        }
    }
}
