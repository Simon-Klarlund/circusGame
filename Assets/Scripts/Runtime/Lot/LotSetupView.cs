using System.Collections.Generic;
using CircusGame.Audio;
using CircusGame.Player;
using CircusGame.Show;
using CircusGame.Vehicles;
using CircusGame.World;
using UnityEngine;

namespace CircusGame.Lot
{
    /// <summary>
    /// Draws the lot setup (CH-6) on every machine from the synced <see cref="LotSetup"/>: while the lot is empty the
    /// big top, ring, benches, ticket booth and prep room gear built by <see cref="ShowArena"/> are hidden, the packed tent and gear
    /// ride on the truck bed, a carried item sits in the carrier's arms, stakes and a sign mark the tent spot, and the
    /// tent goes up in stages while the crew raises it (POL-29): the poles and ropes rise out of the ground, the canvas
    /// spreads out over them like an opening umbrella, and the flags pop up last. It finds the arena's parts by the names
    /// <see cref="ShowArena"/> gives them, like the art dressing does, so the arena needs no change. Local only.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LotSetupView : MonoBehaviour
    {
        const float k_SinkDepth = 10f;
        const float k_PoleRadius = 14f;

        static readonly string[] k_TentParts = { "Tent pole", "Tent flag", "Tent rope", "Centre crown", "Tent canvas" };

        // Share of the raise each stage uses (poles, canvas, flags); they overlap so the tent never stands still.
        static readonly Vector2[] k_StageWindows = { new Vector2(0f, 0.55f), new Vector2(0.35f, 0.9f), new Vector2(0.85f, 1f) };
        static readonly string[][] k_GearParts =
        {
            null,
            new[] { "Ladder rack" },
            new[] { "Cigarette table", "Cigarette pack", "Show plan paper", "lampSquareFloor", "cardboardBox" },
            new[] { "Changing rug", "Mirror frame", "Mirror glass", "bathroomMirror", "coatRackStanding", "chair" },
            new[] { "Ring floor", "Curb" },
            new[] { "Bench" },
            new[] { "Ticket booth" },
        };

        static readonly Vector3 k_BundleSize = new Vector3(2.6f, 0.6f, 0.6f);
        static readonly Color k_Canvas = new Color(0.78f, 0.30f, 0.26f);
        static readonly Color k_Crate = new Color(0.62f, 0.48f, 0.32f);
        static readonly Color k_Ladder = new Color(0.70f, 0.70f, 0.68f);
        static readonly Color k_Mirror = new Color(0.72f, 0.85f, 0.90f);
        static readonly Color k_Stake = new Color(0.45f, 0.32f, 0.22f);
        static readonly Color k_Cream = new Color(0.93f, 0.86f, 0.72f);

        static readonly Vector3[] k_BedLocal =
        {
            new Vector3(0f, 1.25f, -0.6f),
            new Vector3(-0.55f, 1.1f, -2.7f),
            new Vector3(0.55f, 1.2f, -2.6f),
            new Vector3(0f, 1.3f, -3.3f),
            new Vector3(-0.55f, 1.15f, -1.7f),
            new Vector3(0.55f, 1.15f, -1.7f),
            new Vector3(0f, 1.75f, -2.2f),
        };

        static readonly Vector3[] k_ItemSizes =
        {
            new Vector3(1.8f, 0.55f, 0.55f),
            new Vector3(0.5f, 0.3f, 1.6f),
            new Vector3(0.7f, 0.6f, 0.7f),
            new Vector3(0.9f, 0.9f, 0.15f),
            new Vector3(0.8f, 0.5f, 0.8f),
            new Vector3(0.6f, 0.5f, 1.2f),
            new Vector3(0.9f, 0.6f, 0.9f),
        };

        static readonly Color[] k_ItemColors = { k_Canvas, k_Ladder, k_Crate, k_Mirror, k_Crate, k_Crate, k_Crate };

        static readonly Vector3 k_CarryLocal = new Vector3(0f, 1.1f, 0.6f);

        // For the carrier's own camera the load sits low and further out, so only its top edge shows at the bottom of
        // the view instead of a slab covering a third of the screen (#368).
        static readonly Vector3 k_CarryLocalOwn = new Vector3(0f, 0.95f, 0.75f);

        // The tent bundle is long and low: a little higher and further out so its top edge shows in the carrier's own view (#473).
        static readonly Vector3 k_CarryLocalOwnTent = new Vector3(0f, 1.0f, 0.9f);

        readonly Dictionary<Transform, Vector3> m_RestPositions = new Dictionary<Transform, Vector3>();
        readonly Dictionary<Transform, Vector3> m_RestScales = new Dictionary<Transform, Vector3>();
        readonly List<Transform> m_Tent = new List<Transform>();
        readonly List<Transform>[] m_Gear = new List<Transform>[LotSetup.ItemCount];
        readonly List<Transform> m_Rest = new List<Transform>();
        readonly GameObject[] m_Items = new GameObject[LotSetup.ItemCount];
        readonly Bounds[] m_GearBounds = new Bounds[LotSetup.ItemCount];
        readonly LotItemState[] m_LastStates = new LotItemState[LotSetup.ItemCount];
        readonly ulong[] m_LastCarriers = new ulong[LotSetup.ItemCount];

        Material m_BaseMaterial;
        GameObject m_Arena;
        GameObject m_Marker;
        GameObject m_TentBundle;
        GameObject m_Footprint;
        GameObject m_Pegging;
        GameObject m_SpreadCanvas;
        readonly GameObject[] m_Pegs = new GameObject[LotSetup.PegCorners];
        readonly GameObject[] m_PegSpots = new GameObject[LotSetup.PegCorners];
        readonly GameObject[] m_PegRopes = new GameObject[LotSetup.PegCorners];
        bool m_HasLastStates;
        Material m_BoardMaterial;
        GameObject[] m_PosterBoards;
        GameObject[] m_Posters;
        bool m_WasShowingEverything = true;

        public void Initialize(Material baseMaterial)
        {
            m_BaseMaterial = baseMaterial;
            for (var i = 0; i < m_Gear.Length; i++)
            {
                m_Gear[i] = new List<Transform>();
            }

            BuildMarker();
            BuildPegging();
            m_TentBundle = Piece("Tent bundle on its spot", k_BundleSize, k_Canvas);
            m_TentBundle.transform.SetParent(transform, false);
            m_TentBundle.transform.position = LotSpots.TentSpot + Vector3.up * 0.3f;
        }

        void LateUpdate()
        {
            var network = LotSetupNetwork.Current;
            var setup = network != null && network.IsOnline ? network.Setup : null;
            var active = setup != null && setup.IsActive;
            UpdatePosters(network);
            if (setup != null)
            {
                // Before the early return: the last item put down also ends the setup in the same update.
                PlayPutDownSounds(setup);
            }

            if (!active)
            {
                if (!m_WasShowingEverything)
                {
                    ShowEverything();
                }

                return;
            }

            if (!FindArena())
            {
                return;
            }

            if (m_WasShowingEverything)
            {
                CollectParts();
                CacheGearBounds();
                m_WasShowingEverything = false;
                m_HasLastStates = false;
            }

            var progress = setup.TentProgress;
            var tentPlaced = setup.StateOf(LotItem.Tent) == LotItemState.Placed;
            foreach (var part in m_Tent)
            {
                if (part == null)
                {
                    continue;
                }

                var stage = StageOf(part.name);
                var window = k_StageWindows[stage];
                var t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(window.x, window.y, progress));
                SetActive(part, t > 0f);
                var rest = m_RestScales[part];
                part.localPosition = m_RestPositions[part] + (stage == 0 ? Vector3.down * ((1f - t) * k_SinkDepth) : Vector3.zero);
                part.localScale = stage == 1 ? new Vector3(rest.x * Mathf.Lerp(0.15f, 1f, t), rest.y, rest.z * Mathf.Lerp(0.15f, 1f, t))
                    : stage == 2 ? new Vector3(rest.x, rest.y * t, rest.z)
                    : rest;
            }

            SetActive(m_Rest, setup.TentUp);
            for (var i = 1; i < LotSetup.ItemCount; i++)
            {
                SetActive(m_Gear[i], setup.StateOf((LotItem)i) == LotItemState.Placed);
            }

            m_Marker.SetActive(!tentPlaced && !setup.TentUp); // gone once the tent lies on its spot (#473)
            // The bundle on the spot shrinks as the crew spreads it out (#451); the spread canvas, pegs and ropes take over.
            m_TentBundle.SetActive(tentPlaced && !setup.TentSpread);
            m_TentBundle.transform.localScale = k_BundleSize * Mathf.Lerp(1f, 0.05f, setup.SpreadProgress);
            UpdatePegging(setup, tentPlaced);
            PlaceItems(setup);
            UpdateFootprint(setup);
        }

        /// <summary>
        /// POL-32: while the local player carries a piece of gear, a pulsing yellow outline on the ground shows where it
        /// will stand (the footprint of the arena parts it becomes).
        /// </summary>
        void UpdateFootprint(LotSetup setup)
        {
            var network = LotSetupNetwork.Current;
            var carried = network != null ? setup.CarriedBy(network.LocalClientId) : null;
            var show = carried.HasValue && carried.Value != LotItem.Tent && m_GearBounds[(int)carried.Value].size != Vector3.zero;
            if (m_Footprint == null)
            {
                if (!show)
                {
                    return;
                }

                m_Footprint = new GameObject("Gear footprint");
                m_Footprint.transform.SetParent(transform, false);
                var yellow = new Color(0.95f, 0.8f, 0.2f);
                for (var i = 0; i < 4; i++)
                {
                    var side = Piece($"Side {i}", Vector3.one, yellow);
                    side.transform.SetParent(m_Footprint.transform, false);
                    side.SetActive(true);
                }
            }

            m_Footprint.SetActive(show);
            if (!show)
            {
                return;
            }

            var bounds = m_GearBounds[(int)carried.Value];
            var pulse = 1f + Mathf.Sin(Time.time * 5f) * 0.03f;
            var x = bounds.size.x * 0.5f * pulse + 0.2f;
            var z = bounds.size.z * 0.5f * pulse + 0.2f;
            const float line = 0.12f;
            m_Footprint.transform.position = new Vector3(bounds.center.x, 0.04f, bounds.center.z);
            SetSide(0, new Vector3(0f, 0f, z), new Vector3(x * 2f, 0.02f, line));
            SetSide(1, new Vector3(0f, 0f, -z), new Vector3(x * 2f, 0.02f, line));
            SetSide(2, new Vector3(x, 0f, 0f), new Vector3(line, 0.02f, z * 2f));
            SetSide(3, new Vector3(-x, 0f, 0f), new Vector3(line, 0.02f, z * 2f));
        }

        void SetSide(int index, Vector3 position, Vector3 scale)
        {
            var side = m_Footprint.transform.GetChild(index);
            side.localPosition = position;
            side.localScale = scale;
        }

        /// <summary>POL-32: a wooden clonk where an item leaves someone's arms, on the truck or at its place.</summary>
        void PlayPutDownSounds(LotSetup setup)
        {
            for (var i = 0; i < LotSetup.ItemCount; i++)
            {
                var state = setup.StateOf((LotItem)i);
                if (m_HasLastStates && m_LastStates[i] == LotItemState.Carried && state != LotItemState.Carried)
                {
                    var carrier = FirstPersonPlayer.ForClient(m_LastCarriers[i]);
                    var at = carrier != null ? carrier.transform.TransformPoint(k_CarryLocal) : m_GearBounds[i].center;
                    SpatialSound.PlayAt(FactorySounds.WorkbenchThud, at, 0.9f, 2f, 25f, Random.Range(0.8f, 0.95f));
                }

                m_LastStates[i] = state;
                m_LastCarriers[i] = setup.CarrierOf((LotItem)i);
            }

            m_HasLastStates = true;
        }

        /// <summary>Poster boards at the town's poster spots (LOT-8), with a circus poster on each one the crew has hung.</summary>
        void UpdatePosters(LotSetupNetwork network)
        {
            if (m_PosterBoards == null)
            {
                m_PosterBoards = new GameObject[TownPosters.SpotCount];
                m_Posters = new GameObject[TownPosters.SpotCount];
                for (var i = 0; i < TownPosters.SpotCount; i++)
                {
                    var spot = LotSpots.PosterSpots[i];
                    var board = Piece($"Poster board {i}", new Vector3(1.3f, 1.8f, 0.12f), k_Stake);
                    BoardMaterialOn(board);
                    board.transform.SetParent(transform, false);
                    board.transform.position = spot + Vector3.up * 1.4f;
                    // Face the street the board stands on, so people walking by read it; boards on the lot face the ring.
                    var toRing = LotSpots.TentSpot - spot;
                    var facing = new Vector3(toRing.x, 0f, toRing.z);
                    if (BrailaTownLayout.TryFaceNearestStreet(spot.x, spot.z, LotSpots.PosterStreetReach, out var fx, out var fz))
                    {
                        facing = new Vector3(fx, 0f, fz);
                    }

                    board.transform.rotation = Quaternion.LookRotation(facing);
                    m_PosterBoards[i] = board;

                    var poster = Piece($"Poster {i}", new Vector3(1.0f, 1.4f, 0.02f), k_Canvas);
                    poster.transform.SetParent(board.transform, false);
                    poster.transform.localScale = new Vector3(1.0f / 1.3f, 1.4f / 1.8f, 0.02f / 0.12f);
                    poster.transform.localPosition = new Vector3(0f, 0f, 0.6f);
                    m_Posters[i] = poster;
                }
            }

            var online = network != null && network.IsOnline;
            for (var i = 0; i < TownPosters.SpotCount; i++)
            {
                m_PosterBoards[i].SetActive(online);
                m_Posters[i].SetActive(online && network.Posters.IsHung(i));
            }
        }

        bool FindArena()
        {
            if (m_Arena == null)
            {
                m_Arena = GameObject.Find("Show Arena");
                m_WasShowingEverything = true;
            }

            return m_Arena != null;
        }

        void CollectParts()
        {
            m_Tent.Clear();
            m_Rest.Clear();
            foreach (var list in m_Gear)
            {
                list.Clear();
            }

            foreach (Transform child in m_Arena.transform)
            {
                if (StartsWithAny(child.name, k_TentParts))
                {
                    m_Tent.Add(child);
                    if (!m_RestPositions.ContainsKey(child))
                    {
                        m_RestPositions[child] = child.localPosition;
                        m_RestScales[child] = child.localScale;
                    }
                }
                else if (GearOf(child.name) > 0)
                {
                    // The ring, benches and ticket booth come off the truck like the prep room gear (LOT-6).
                    m_Gear[GearOf(child.name)].Add(child);
                }
                else if (child.name == "Prep room")
                {
                    // The room's walls come with the tent; its gear comes off the truck one item at a time.
                    foreach (Transform piece in child)
                    {
                        var gear = GearOf(piece.name);
                        if (gear > 0)
                        {
                            m_Gear[gear].Add(piece);
                        }
                    }

                    m_Rest.Add(child);
                }
                else
                {
                    m_Rest.Add(child);
                }
            }
        }

        /// <summary>Where each gear item's arena parts stand. Called while they are still shown, so their renderers have bounds.</summary>
        void CacheGearBounds()
        {
            for (var i = 1; i < LotSetup.ItemCount; i++)
            {
                var has = false;
                var bounds = new Bounds();
                foreach (var part in m_Gear[i])
                {
                    foreach (var renderer in part.GetComponentsInChildren<Renderer>())
                    {
                        if (has)
                        {
                            bounds.Encapsulate(renderer.bounds);
                        }
                        else
                        {
                            bounds = renderer.bounds;
                            has = true;
                        }
                    }
                }

                m_GearBounds[i] = has ? bounds : new Bounds();
            }
        }

        void ShowEverything()
        {
            m_WasShowingEverything = true;
            foreach (var part in m_Tent)
            {
                if (part != null)
                {
                    part.gameObject.SetActive(true);
                    part.localPosition = m_RestPositions[part];
                    part.localScale = m_RestScales[part];
                }
            }

            SetActive(m_Rest, true);
            foreach (var list in m_Gear)
            {
                SetActive(list, true);
            }

            m_Marker.SetActive(false);
            m_TentBundle.SetActive(false);
            m_Pegging.SetActive(false);
            if (m_Footprint != null)
            {
                m_Footprint.SetActive(false);
            }

            for (var i = 0; i < m_Items.Length; i++)
            {
                if (m_Items[i] != null)
                {
                    m_Items[i].transform.SetParent(transform, false);
                    m_Items[i].SetActive(false);
                }
            }
        }

        void PlaceItems(LotSetup setup)
        {
            var truck = TruckController.Current;
            for (var i = 0; i < LotSetup.ItemCount; i++)
            {
                var item = (LotItem)i;
                var piece = Item(i);
                Transform parent = null;
                var local = Vector3.zero;

                switch (setup.StateOf(item))
                {
                    case LotItemState.OnTruck when truck != null:
                        parent = truck.transform;
                        local = k_BedLocal[i];
                        break;
                    case LotItemState.Carried:
                        var carrier = FirstPersonPlayer.ForClient(setup.CarrierOf(item));
                        if (carrier != null)
                        {
                            parent = carrier.transform;
                            local = carrier != FirstPersonPlayer.Local ? k_CarryLocal : item == LotItem.Tent ? k_CarryLocalOwnTent : k_CarryLocalOwn;
                        }

                        break;
                }

                if (parent == null)
                {
                    piece.SetActive(false);
                    continue;
                }

                if (piece.transform.parent != parent)
                {
                    piece.transform.SetParent(parent, false);
                    piece.transform.localRotation = Quaternion.identity;
                }

                piece.transform.localPosition = local;
                piece.SetActive(true);
            }
        }

        /// <summary>The item's piece. It rides on the truck or a player, so it is built again if they were destroyed.</summary>
        GameObject Item(int index)
        {
            if (m_Items[index] == null)
            {
                m_Items[index] = Piece($"Packed {LotSetupTexts.ItemName((LotItem)index)}", k_ItemSizes[index], k_ItemColors[index]);
                m_Items[index].transform.SetParent(transform, false);
            }

            return m_Items[index];
        }

        /// <summary>The spread canvas, a peg and a rope at each of the four corners, and a pulsing spot where a peg is still missing (#451).</summary>
        void BuildPegging()
        {
            var tuning = LotSetupTuning.Default;
            m_Pegging = new GameObject("Tent pegging");
            m_Pegging.transform.SetParent(transform, false);

            m_SpreadCanvas = Piece("Spread canvas", Vector3.one, k_Canvas);
            m_SpreadCanvas.transform.SetParent(m_Pegging.transform, false);
            m_SpreadCanvas.transform.position = LotSpots.TentSpot + Vector3.up * 0.05f;

            for (var i = 0; i < LotSetup.PegCorners; i++)
            {
                var corner = LotSpots.PegCorner(i, tuning);
                var toCentre = (LotSpots.TentSpot - corner).normalized;

                m_Pegs[i] = Piece($"Tent peg {i}", new Vector3(0.18f, 0.6f, 0.18f), k_Stake);
                m_Pegs[i].transform.SetParent(m_Pegging.transform, false);
                m_Pegs[i].transform.position = corner;

                m_PegSpots[i] = Piece($"Peg spot {i}", new Vector3(1.2f, 0.02f, 1.2f), new Color(0.95f, 0.8f, 0.2f));
                m_PegSpots[i].transform.SetParent(m_Pegging.transform, false);
                m_PegSpots[i].transform.position = corner + Vector3.up * 0.06f;

                m_PegRopes[i] = Piece($"Peg rope {i}", new Vector3(0.06f, 0.06f, 3f), k_Cream);
                m_PegRopes[i].transform.SetParent(m_Pegging.transform, false);
                m_PegRopes[i].transform.position = corner + toCentre * 1.5f + Vector3.up * 0.2f;
                m_PegRopes[i].transform.rotation = Quaternion.LookRotation(toCentre);
            }

            // Piece() builds hidden; the root is what gets shown and hidden, and the update toggles the children.
            m_Pegging.SetActive(false);
        }

        void UpdatePegging(LotSetup setup, bool tentPlaced)
        {
            var show = tentPlaced && !setup.TentUp;
            m_Pegging.SetActive(show);
            if (!show)
            {
                return;
            }

            // The canvas lies flat until the raise lifts the real one out of it.
            var side = setup.Tuning.PegCornerOffset * 2f * Mathf.Lerp(0.08f, 1f, Mathf.SmoothStep(0f, 1f, setup.SpreadProgress));
            m_SpreadCanvas.transform.localScale = new Vector3(side, 0.04f, side);
            SetActive(m_SpreadCanvas.transform, setup.SpreadProgress > 0f && setup.TentProgress < 0.3f);

            var pulse = 1f + Mathf.Sin(Time.time * 5f) * 0.12f;
            for (var i = 0; i < LotSetup.PegCorners; i++)
            {
                var spread = setup.TentSpread;
                var driven = setup.PegDriven(i);
                SetActive(m_Pegs[i].transform, spread);
                SetActive(m_PegSpots[i].transform, spread && !driven);
                SetActive(m_PegRopes[i].transform, driven);
                // The peg stands proud at first and sinks with each good knock until its head is flush.
                var corner = LotSpots.PegCorner(i, setup.Tuning);
                m_Pegs[i].transform.position = corner + Vector3.up * Mathf.Lerp(0.3f, -0.25f, setup.PegDepth(i));
                m_PegSpots[i].transform.localScale = new Vector3(1.2f * pulse, 0.02f, 1.2f * pulse);
            }
        }

        void BuildMarker()
        {
            m_Marker = new GameObject("Tent spot marker");
            m_Marker.transform.SetParent(transform, false);
            m_Marker.transform.position = LotSpots.TentSpot;

            // A stake where each tent pole will stand, and a sign in the middle.
            const int stakes = 12;
            for (var i = 0; i < stakes; i++)
            {
                var angle = i * Mathf.PI * 2f / stakes;
                var stake = Piece($"Stake {i}", new Vector3(0.12f, 0.6f, 0.12f), k_Stake);
                stake.transform.SetParent(m_Marker.transform, false);
                stake.transform.localPosition = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * k_PoleRadius + Vector3.up * 0.3f;
            }

            // Circus paint on the ground (POL-33): a red and cream dashed ring where the canvas will stand, a star in the middle.
            const int dashes = 48;
            for (var i = 0; i < dashes; i++)
            {
                var angle = (i + 0.5f) * Mathf.PI * 2f / dashes;
                var dash = Piece($"Paint dash {i}", new Vector3(0.35f, 0.02f, 1.3f), i % 2 == 0 ? k_Canvas : k_Cream);
                dash.transform.SetParent(m_Marker.transform, false);
                dash.transform.localPosition = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * k_PoleRadius + Vector3.up * 0.03f;
                dash.transform.localRotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle)));
            }

            for (var i = 0; i < 3; i++)
            {
                var ray = Piece($"Paint star {i}", new Vector3(0.3f, 0.02f, 3f), k_Cream);
                ray.transform.SetParent(m_Marker.transform, false);
                ray.transform.localPosition = Vector3.up * 0.03f;
                ray.transform.localRotation = Quaternion.Euler(0f, i * 60f, 0f);
            }

            var post = Piece("Sign post", new Vector3(0.1f, 1.6f, 0.1f), k_Stake);
            post.transform.SetParent(m_Marker.transform, false);
            post.transform.localPosition = new Vector3(0f, 0.8f, -2f);
            var board = Piece("Sign board", new Vector3(2.2f, 0.5f, 0.06f), k_Crate);
            board.transform.SetParent(m_Marker.transform, false);
            board.transform.localPosition = new Vector3(0f, 1.5f, -2f);
            // Faces south, towards the yard and the truck.
            ShowArena.Label(m_Marker, LotSetupTexts.TentSpotSign, new Vector3(0f, 1.5f, -2.05f), 0.06f, Quaternion.identity);

            // Piece() builds hidden; the marker itself is what gets shown and hidden.
            foreach (Transform child in m_Marker.transform)
            {
                child.gameObject.SetActive(true);
            }

            m_Marker.SetActive(false);
        }

        GameObject Piece(string name, Vector3 size, Color color)
        {
            var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = name;
            DestroyImmediate(piece.GetComponent<Collider>());
            piece.transform.localScale = size;
            var material = GreyboxShapes.Tinted(m_BaseMaterial, color, name);
            if (material != null)
            {
                piece.GetComponent<Renderer>().sharedMaterial = material;
            }

            piece.SetActive(false);
            return piece;
        }

        // #397: the board shared the stakes' greybox material and read solid black from behind; it gets its own plain lit wood material.
        void BoardMaterialOn(GameObject board)
        {
            if (m_BoardMaterial == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    return;
                }

                m_BoardMaterial = new Material(shader) { name = "Poster board wood" };
                m_BoardMaterial.SetColor("_BaseColor", new Color(0.55f, 0.40f, 0.27f));
                m_BoardMaterial.SetFloat("_Smoothness", 0.1f);
            }

            board.GetComponent<Renderer>().sharedMaterial = m_BoardMaterial;
        }

        /// <summary>0 for the poles, ropes and crown, 1 for the canvas, 2 for the flags.</summary>
        static int StageOf(string name) =>
            name.StartsWith("Tent flag", System.StringComparison.Ordinal) ? 2
            : name.StartsWith("Tent canvas", System.StringComparison.Ordinal) ? 1
            : 0;

        static int GearOf(string name)
        {
            for (var i = 1; i < k_GearParts.Length; i++)
            {
                if (StartsWithAny(name, k_GearParts[i]))
                {
                    return i;
                }
            }

            return 0;
        }

        static bool StartsWithAny(string name, string[] prefixes)
        {
            foreach (var prefix in prefixes)
            {
                if (name.StartsWith(prefix, System.StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        static void SetActive(List<Transform> parts, bool active)
        {
            foreach (var part in parts)
            {
                if (part != null)
                {
                    SetActive(part, active);
                }
            }
        }

        static void SetActive(Transform part, bool active)
        {
            if (part.gameObject.activeSelf != active)
            {
                part.gameObject.SetActive(active);
            }
        }
    }
}
