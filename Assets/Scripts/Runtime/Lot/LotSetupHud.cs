using CircusGame.UI;
using UnityEngine;

namespace CircusGame.Lot
{
    /// <summary>
    /// The lot setup's HUD (CH-6): the objective line at the top, a marker over where to go next, the small interact
    /// prompt with the raise progress, and a short banner when the tent is up and when the circus is ready.
    /// Local only; reads the synced <see cref="LotSetup"/> and the <see cref="LotSetupInteractor"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LotSetupHud : MonoBehaviour
    {
        const float k_MarkerHeight = 3f;

        LotSetupInteractor m_Interactor;
        LotSetupNetwork m_Network;
        LotStep? m_AnnouncedStep;
        bool m_AnnouncedPosters;

        void Awake()
        {
            m_Interactor = GetComponent<LotSetupInteractor>();
        }

        void Update()
        {
            // Hook up to the network once it exists, to show a banner when a step finishes.
            var network = LotSetupNetwork.Current;
            if (network == m_Network)
            {
                return;
            }

            if (m_Network != null)
            {
                m_Network.Changed -= OnChanged;
            }

            m_Network = network;
            if (m_Network != null)
            {
                m_Network.Changed += OnChanged;
            }
        }

        void OnDestroy()
        {
            if (m_Network != null)
            {
                m_Network.Changed -= OnChanged;
            }
        }

        void OnChanged(LotStep before)
        {
            var now = m_Network.Setup.Step;
            if (now == before || !m_Network.IsOnline)
            {
                return;
            }

            if (before == LotStep.RaiseTent)
            {
                ShowBanner(now == LotStep.Done ? LotSetupTexts.AllUnpacked : LotSetupTexts.TentUp);
            }
            else if (before == LotStep.UnpackGear && now == LotStep.Done)
            {
                ShowBanner(LotSetupTexts.AllUnpacked);
            }
        }

        static void ShowBanner(string text) => MissionHud.Complete(text);

        void OnGUI()
        {
            var network = LotSetupNetwork.Current;
            if (network == null || !network.IsOnline)
            {
                return;
            }

            var setup = network.Setup;
            var posters = network.Posters;
            var postersDue = !setup.IsActive && posters.Left > 0;
            if (!setup.IsActive && !postersDue)
            {
                return;
            }

            // The arrival's cutscene and drive have their own objective; the lot's comes after.
            var trip = CircusGame.Travel.RoadTripNetwork.Current;
            if (trip != null && trip.Trip != null && trip.Trip.IsRunning)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();

            if (postersDue)
            {
                DrawPosters(network);
                return;
            }

            if (!CircusGame.Hire.HireNetwork.LotOpen)
            {
                return;
            }

            // The step text counts gear ("3 of 4"), so only a change of step announces itself on the banner.
            var objective = LotSetupTexts.Objective(setup.Step, setup.GearPlaced, LotSetup.Gear.Length, setup.PegsDriven);
            MissionHud.Objective("lot", objective, false);
            if (setup.Step != m_AnnouncedStep)
            {
                m_AnnouncedStep = setup.Step;
                MissionHud.Announce(objective);
            }

            if (setup.Step == LotStep.DrivePegs && !setup.CarriedBy(network.LocalClientId).HasValue)
            {
                // One marker on every corner that still needs a peg (#451), like the poster boards.
                for (var corner = 0; corner < LotSetup.PegCorners; corner++)
                {
                    if (!setup.PegDriven(corner))
                    {
                        MissionHud.Waypoint("lotPeg" + corner, LotSpots.PegCorner(corner, setup.Tuning) + Vector3.up * k_MarkerHeight);
                    }
                }
            }
            else if (TryGetMarker(network, out var target))
            {
                MissionHud.Waypoint("lot", target + Vector3.up * k_MarkerHeight);
            }

            if (m_Interactor != null && !string.IsNullOrEmpty(m_Interactor.Prompt))
            {
                var progress = m_Interactor.PromptIsRaise ? setup.TentProgress
                    : m_Interactor.PromptIsSpread ? setup.SpreadProgress
                    : m_Interactor.PromptIsPeg ? setup.PegDepth(m_Interactor.PegCorner)
                    : -1f;
                var title = (m_Interactor.PromptIsRaise || m_Interactor.PromptIsSpread) && network.Workers > 0
                    ? $"{network.Workers} {(m_Interactor.PromptIsSpread ? "spreading" : "raising")}"
                    : null;
                InteractPrompt.Draw(m_Interactor.Prompt, title, progress, 5);
            }

            if (network.IsHost && Debug.isDebugBuild)
            {
                DevHints.Add(LotSetupTexts.DebugFinish);
            }
        }

        void DrawPosters(LotSetupNetwork network)
        {
            var posters = network.Posters;
            MissionHud.Objective("lot", LotSetupTexts.PostersObjective(posters.Hung, posters.Hung + posters.Left), false);
            if (!m_AnnouncedPosters)
            {
                m_AnnouncedPosters = true;
                MissionHud.Announce(LotSetupTexts.PostersObjective(0, posters.Hung + posters.Left));
            }

            for (var spot = 0; spot < TownPosters.SpotCount; spot++)
            {
                if (posters.CanHang(spot))
                {
                    MissionHud.Waypoint("poster" + spot, LotSpots.PosterSpots[spot] + Vector3.up * k_MarkerHeight);
                }
            }

            if (m_Interactor != null && !string.IsNullOrEmpty(m_Interactor.Prompt))
            {
                InteractPrompt.Draw(m_Interactor.Prompt, null, -1f, 5);
            }
        }

        static bool TryGetMarker(LotSetupNetwork network, out Vector3 target)
        {
            var setup = network.Setup;
            var carried = setup.CarriedBy(network.LocalClientId);
            if (carried.HasValue)
            {
                var home = LotSetup.PlaceFor(carried.Value);
                target = home == LotPlace.PrepRoom ? CircusGame.Show.ShowArena.PrepRoomCenter
                    : home == LotPlace.Entrance ? CircusGame.Show.ShowArena.TicketBoothSpot
                    : LotSpots.TentSpot;
                return true;
            }

            if (setup.Step == LotStep.SpreadTent || setup.Step == LotStep.RaiseTent)
            {
                target = LotSpots.TentSpot;
                return true;
            }

            if (setup.NextOnTruck().HasValue)
            {
                return LotSpots.TryGetTruckBed(out target);
            }

            target = default;
            return false;
        }
    }
}
