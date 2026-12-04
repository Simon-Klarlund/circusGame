using CircusGame.Night;
using CircusGame.Player;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Vehicles
{
    // Driving, collision, ground finding and the riders on the bed. Split out of TruckController.cs with no change in behaviour.
    public sealed partial class TruckController
    {
        /// <summary>Runs on the owner: the driver while someone drives, otherwise the server, which lets it roll to a stop.</summary>
        void Drive(float deltaTime)
        {
            var throttle = 0f;
            var steer = 0f;
            var driverId = m_SeatOccupants.Count > 0 ? m_SeatOccupants[TruckSeats.DriverSeat] : TruckSeats.Empty;
            var handbrake = driverId == TruckSeats.Empty;

            if (DriveLocked)
            {
                handbrake = true;
            }
            else if (driverId != TruckSeats.Empty && driverId == NetworkManager.LocalClientId && m_Input != null)
            {
                // A menu that has the cursor must not keep the truck driving.
                var drive = Cursor.lockState == CursorLockMode.Locked ? m_Input.Drive : Vector2.zero;
                throttle = drive.y;
                steer = drive.x;
                handbrake = m_Input.Handbrake;
            }

            var distance = m_Model.Step(throttle, steer, handbrake, deltaTime, out var yawDegrees);
            if (Mathf.Approximately(distance, 0f) && Mathf.Approximately(yawDegrees, 0f))
            {
                return;
            }

            var rotation = transform.rotation * Quaternion.Euler(0f, yawDegrees, 0f);
            var move = rotation * Vector3.forward * distance;

            if (IsBlocked(rotation, move))
            {
                // Bonk. No damage in the grey box; the truck just stops dead.
                m_Model.Stop();
                return;
            }

            var position = transform.position + move;
            if (TryFindGround(position, out var groundY))
            {
                position.y = groundY;
            }

            transform.SetPositionAndRotation(position, rotation);
        }

        bool IsBlocked(Quaternion rotation, Vector3 move)
        {
            // The sweep below only translates the box, so turning in place could swing the cab into a wall (#511): refuse a pose that newly overlaps.
            if (OverlapsSolid(transform.position + move, rotation) && !OverlapsSolid(transform.position, transform.rotation))
            {
                return true;
            }

            var length = move.magnitude;
            if (length < 1e-5f)
            {
                return false;
            }

            var center = transform.position + rotation * TruckLayout.BodyCenter;
            var count = Physics.BoxCastNonAlloc(center, TruckLayout.BodyHalfExtents, move / length, m_Hits, rotation,
                length + k_SkinWidth, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            for (var i = 0; i < count; i++)
            {
                var hit = m_Hits[i];

                // Distance 0 means the box already overlapped it at the start; let the truck drive out of it.
                if (hit.collider == null || IsOwnCollider(hit.collider) || hit.distance <= 0f)
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        bool OverlapsSolid(Vector3 position, Quaternion rotation)
        {
            // Ground-level slabs sit under the body box's bottom face, so shrink it a little to ignore the road.
            var half = TruckLayout.BodyHalfExtents - new Vector3(0.02f, 0.02f, 0.02f);
            var count = Physics.OverlapBoxNonAlloc(position + rotation * TruckLayout.BodyCenter, half, m_Colliders, rotation,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                var other = m_Colliders[i];
                if (other != null && !IsOwnCollider(other) && !(other is CharacterController))
                {
                    return true;
                }
            }

            return false;
        }

        bool TryFindGround(Vector3 position, out float groundY)
        {
            groundY = position.y;
            var origin = position + Vector3.up * k_GroundProbeHeight;
            var count = Physics.RaycastNonAlloc(origin, Vector3.down, m_Hits, k_GroundProbeDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            var found = false;
            for (var i = 0; i < count; i++)
            {
                var hit = m_Hits[i];

                // Don't climb onto our own bed or onto someone's head.
                if (hit.collider == null || IsOwnCollider(hit.collider) || hit.collider is CharacterController)
                {
                    continue;
                }

                if (!found || hit.point.y > groundY)
                {
                    groundY = hit.point.y;
                    found = true;
                }
            }

            return found;
        }

        bool IsOwnCollider(Collider collider) => collider.transform.IsChildOf(transform);

        /// <summary>Pins seated players to their seat and lets go of the ones who left. Runs every frame on every machine.</summary>
        void SyncRiders()
        {
            for (var seat = 0; seat < m_SeatedPlayers.Length; seat++)
            {
                var occupant = seat < m_SeatOccupants.Count ? m_SeatOccupants[seat] : TruckSeats.Empty;
                var seated = m_SeatedPlayers[seat];

                if (seated != null && (!seated.IsSpawned || seated.OwnerClientId != occupant))
                {
                    StandUp(seat, seated);
                    m_SeatedPlayers[seat] = null;
                }
                else if (seated == null && !ReferenceEquals(seated, null))
                {
                    // The player object was destroyed (they left the game).
                    m_SeatedPlayers[seat] = null;
                }

                if (m_SeatedPlayers[seat] == null && occupant != TruckSeats.Empty)
                {
                    var player = FirstPersonPlayer.ForClient(occupant);
                    if (player != null && player.IsSpawned)
                    {
                        player.Sit(m_Body.Seats[seat]);
                        m_SeatedPlayers[seat] = player;
                    }
                }
            }
        }

        void StandUp(int seat, FirstPersonPlayer player)
        {
            if (player.IsOwner)
            {
                var exit = FindExit(seat);
                player.StandUp(exit, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            }
            else
            {
                player.StandUp(player.transform.position, player.transform.rotation);
            }
        }

        /// <summary>Picks the first exit spot next to the truck that has room for a player.</summary>
        Vector3 FindExit(int seat)
        {
            var candidates = TruckLayout.ExitPositions(seat);
            foreach (var candidate in candidates)
            {
                var position = transform.TransformPoint(candidate);
                var bottom = position + Vector3.up * (k_ExitCheckRadius + 0.1f);
                var top = position + Vector3.up * 1.45f;
                if (!Physics.CheckCapsule(bottom, top, k_ExitCheckRadius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    return position;
                }
            }

            // Boxed in on every side: climb out on the roof of the cab and jump down.
            return transform.TransformPoint(new Vector3(0f, 2.6f, 3.1f));
        }

        void ReleaseAllRiders()
        {
            for (var seat = 0; seat < m_SeatedPlayers.Length; seat++)
            {
                var player = m_SeatedPlayers[seat];
                if (player != null)
                {
                    StandUp(seat, player);
                }

                m_SeatedPlayers[seat] = null;
            }
        }
    }
}
