using System.Collections.Generic;
using CircusGame.Night;
using CircusGame.Player;
using CircusGame.UI;
using CircusGame.Art;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Vehicles
{
    /// <summary>
    /// The open cargo area on the truck's bed (#79) as every machine sees it: grey-box crates and ladders lying on the
    /// bed, plus the local player's Y key (load or take back a carried rolling paper) and a small hint. The state comes
    /// from <see cref="TruckCargoNetwork"/>. The goods have no colliders, so riders and the hidden crate are unaffected.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckCargoView : MonoBehaviour
    {
        const float k_PollSeconds = 0.25f;
        const int k_Columns = 2;
        const float k_FirstZ = -3.45f;
        const float k_RowStep = 0.75f;
        const float k_ColumnX = 0.75f;
        const float k_FloorY = 0.9f;

        static readonly int s_BaseColorId = Shader.PropertyToID("_BaseColor");

        readonly List<Material> m_Materials = new List<Material>();
        TruckController m_Truck;
        Transform m_Root;
        InputAction m_Use;
        int m_ShownPaper = -1;
        int m_ShownLadders = -1;
        int m_ShownCapacity = -1;
        float m_NextPoll;

        public void Initialize(TruckController truck)
        {
            m_Truck = truck;
        }

        void OnEnable()
        {
            m_Use = new InputAction("TruckCargo", InputActionType.Button, "<Keyboard>/y");
            m_Use.Enable();
        }

        void OnDisable()
        {
            m_Use?.Dispose();
            m_Use = null;
        }

        void OnDestroy()
        {
            foreach (var material in m_Materials)
            {
                if (material != null)
                {
                    Destroy(material);
                }
            }

            m_Materials.Clear();
        }

        void Update()
        {
            var network = TruckCargoNetwork.Current;
            if (m_Truck == null || network == null)
            {
                return;
            }

            if (m_Use != null && m_Use.WasPressedThisFrame() && Cursor.lockState == CursorLockMode.Locked && IsLocalNearBed())
            {
                network.RequestToggle();
            }

            if (Time.unscaledTime < m_NextPoll)
            {
                return;
            }

            m_NextPoll = Time.unscaledTime + k_PollSeconds;
            var cargo = network.Cargo;
            var paper = cargo.CountOf(CargoGood.PaperCrate);
            var ladders = cargo.CountOf(CargoGood.Ladder);
            if (paper != m_ShownPaper || ladders != m_ShownLadders || cargo.Capacity != m_ShownCapacity)
            {
                m_ShownPaper = paper;
                m_ShownLadders = ladders;
                m_ShownCapacity = cargo.Capacity;
                Rebuild(paper, ladders);
            }
        }

        bool IsLocalNearBed()
        {
            var local = FirstPersonPlayer.Local;
            if (local == null || local.IsSeated)
            {
                return false;
            }

            var spot = m_Truck.transform.InverseTransformPoint(local.transform.position);
            return TruckCargo.IsNearBed(spot.x, spot.y, spot.z);
        }

        void Rebuild(int paper, int ladders)
        {
            if (m_Root != null)
            {
                Destroy(m_Root.gameObject);
            }

            var body = m_Truck.transform.Find("Body");
            if (body == null)
            {
                return;
            }

            m_Root = new GameObject("Cargo").transform;
            m_Root.SetParent(m_Truck.transform, false);

            var baseMaterial = FindBaseMaterial(body);
            var crate = MakeMaterial(baseMaterial, new Color(0.85f, 0.78f, 0.6f));
            var ladder = MakeMaterial(baseMaterial, new Color(0.45f, 0.3f, 0.16f));

            // Ladders first, then paper crates, filling the slots from the back of the bed forwards.
            var slot = 0;
            for (var i = 0; i < ladders; i++, slot++)
            {
                Box("Ladder", SlotPosition(slot, 0.2f), new Vector3(0.22f, 0.12f, 0.65f), ladder);
            }

            // The crate is a generated model with its HARTIE stencil (#450); the box is only the fallback without a material.
            var shaded = GeneratedMeshes.Shaded(baseMaterial, Color.white, "Vehicle vertex shade");
            for (var i = 0; i < paper; i++, slot++)
            {
                if (shaded == null)
                {
                    Box("Paper crate", SlotPosition(slot, 0.25f), new Vector3(0.6f, 0.4f, 0.6f), crate);
                    continue;
                }

                var model = GeneratedMeshes.Part("Paper crate", m_Root, GeneratedMeshes.Get("item paper crate", () => ItemMeshes.Crate(Brands.PaperStencil)), shaded);
                model.transform.localPosition = SlotPosition(slot, 0.25f);
            }
        }

        static Vector3 SlotPosition(int slot, float halfHeight)
        {
            var row = slot / k_Columns;
            var column = slot % k_Columns;
            return new Vector3(column == 0 ? -k_ColumnX : k_ColumnX, k_FloorY + halfHeight, k_FirstZ + row * k_RowStep);
        }

        void Box(string name, Vector3 localPosition, Vector3 size, Material material) =>
            CircusGame.Show.GreyboxShapes.Part(PrimitiveType.Cube, name, m_Root, localPosition, size, material);

        Material MakeMaterial(Material baseMaterial, Color color)
        {
            if (baseMaterial == null)
            {
                return null;
            }

            var material = new Material(baseMaterial) { name = "Truck cargo (instance)" };
            if (material.HasProperty(s_BaseColorId))
            {
                material.SetColor(s_BaseColorId, color);
            }
            else
            {
                material.color = color;
            }

            m_Materials.Add(material);
            return material;
        }

        static Material FindBaseMaterial(Transform body)
        {
            var seat = body.Find("Driver Seat");
            if (seat != null && seat.TryGetComponent<Renderer>(out var renderer) && renderer.sharedMaterial != null)
            {
                return renderer.sharedMaterial;
            }

            return null;
        }

        void OnGUI()
        {
            var network = TruckCargoNetwork.Current;
            if (m_Truck == null || network == null || !network.IsReady || !IsLocalNearBed() || Cursor.lockState != CursorLockMode.Locked)
            {
                return;
            }

            var cargo = network.Cargo;
            var held = HeldKind();
            string hint;
            if (held == NightItemKind.RollingPaper)
            {
                hint = cargo.IsFull ? "The truck bed is full." : "Y: put the rolling paper on the bed";
            }
            else if (held == NightItemKind.None && cargo.CountOf(CargoGood.PaperCrate) > 0)
            {
                hint = "Y: take rolling paper from the bed";
            }
            else
            {
                hint = null;
            }

            // No ": " in it, or the prompt reads "Bed" as a key chip.
            var status = $"{cargo.Count}/{cargo.Capacity} slots, legal cargo";
            UiTheme.Apply();
            UiTheme.BeginScaled();
            // A full bed has no action, so the status line is the prompt; otherwise "Y: verb (bed 2/4)".
            var text = hint == null || !InteractPrompt.HasKey(hint) ? (hint ?? status) : $"{hint} ({status})";
            InteractPrompt.Draw(text, "Truck bed", -1f, -5);
        }

        static NightItemKind HeldKind()
        {
            var backRoom = BackRoomNetwork.Current;
            var local = FirstPersonPlayer.Local;
            if (backRoom == null || local == null || backRoom.Factory == null)
            {
                return NightItemKind.None;
            }

            return backRoom.Factory.HeldFor(local.OwnerClientId, NightItemKind.RollingPaper).Kind;
        }
    }
}
