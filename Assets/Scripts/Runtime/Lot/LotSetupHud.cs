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
            var objective = LotSetupTexts.Objective(setup.Step, setup.GearPlaced, LotSetup.Gear.Length);
            MissionHud.Objective("lot", objective, false);
            if (setup.Step != m_AnnouncedStep)
            {
                m_AnnouncedStep = setup.Step;
                MissionHud.Announce(objective);
            }

            if (TryGetMarker(network, out var target))
            {
                MissionHud.Waypoint("lot", target + Vector3.up * k_MarkerHeight);
            }

            if (m_Interactor != null && !string.IsNullOrEmpty(m_Interactor.Prompt))
            {
                var progress = m_Interactor.PromptIsRaise ? setup.TentProgress : -1f;
                var title = m_Interactor.PromptIsRaise && network.Workers > 0 ? $"{network.Workers} raising" : null;
                InteractPrompt.Draw(m_Interactor.Prompt, title, progress);
                if (m_Interactor.PromptIsRaise)
                {
                    DrawPegBeat(network);
                }
            }

            if (network.IsHost && Debug.isDebugBuild)
            {
                UiTheme.Shadowed(new Rect(12f, UiTheme.Height - 48f, 360f, 20f), LotSetupTexts.DebugFinish, UiTheme.Hint, 1f);
            }
        }

        /// <summary>The peg minigame's beat (#260): a square closes in on a fixed one, click when they meet.</summary>
        void DrawPegBeat(LotSetupNetwork network)
        {
            var phase = PegHammering.BeatPhase(network.BeatClock);
            // Closes in during the second half of the beat, snaps open right after it.
            var closing = phase < 0.5f ? 1f : Mathf.InverseLerp(1f, 0.5f, phase);
            var size = Mathf.Lerp(34f, 96f, closing);
            var centre = new Vector2(UiTheme.Width * 0.5f, UiTheme.Height * 0.5f + 96f);
            var flash = Time.unscaledTime - m_Interactor.LastHammerTime < 0.3f;
            var colour = flash ? (m_Interactor.LastHammerGood ? new Color(0.45f, 0.9f, 0.4f) : new Color(0.9f, 0.35f, 0.3f)) : new Color(1f, 0.92f, 0.7f);
            DrawFrame(centre, 34f, new Color(1f, 1f, 1f, 0.8f));
            DrawFrame(centre, size, colour);
            UiTheme.Shadowed(new Rect(centre.x - 160f, centre.y + 62f, 320f, 20f), LotSetupTexts.HammerHint, UiTheme.Hint, 1f);
        }

        static void DrawFrame(Vector2 centre, float size, Color colour)
        {
            const float line = 3f;
            var left = centre.x - size * 0.5f;
            var top = centre.y - size * 0.5f;
            var previous = GUI.color;
            GUI.color = colour;
            GUI.DrawTexture(new Rect(left, top, size, line), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(left, top + size - line, size, line), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(left, top, line, size), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(left + size - line, top, line, size), Texture2D.whiteTexture);
            GUI.color = previous;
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
                InteractPrompt.Draw(m_Interactor.Prompt, null, -1f);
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

            if (setup.Step == LotStep.RaiseTent)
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
