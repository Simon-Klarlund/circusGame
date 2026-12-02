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
        const float k_BannerSeconds = 4f;
        const float k_EdgeMargin = 40f;
        const float k_MarkerHeight = 3f;

        LotSetupInteractor m_Interactor;
        LotSetupNetwork m_Network;
        GUIStyle m_ObjectiveStyle;
        GUIStyle m_MarkerStyle;
        string m_Banner;
        float m_BannerUntil;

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

        void ShowBanner(string text)
        {
            m_Banner = text;
            m_BannerUntil = Time.unscaledTime + k_BannerSeconds;
        }

        void OnGUI()
        {
            var network = LotSetupNetwork.Current;
            if (network == null || !network.IsOnline)
            {
                return;
            }

            var setup = network.Setup;
            var showBanner = !string.IsNullOrEmpty(m_Banner) && Time.unscaledTime < m_BannerUntil;
            var posters = network.Posters;
            var postersDue = !setup.IsActive && posters.Left > 0;
            if (!setup.IsActive && !showBanner && !postersDue)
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
            m_ObjectiveStyle ??= new GUIStyle(UiTheme.Heading) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
            m_MarkerStyle ??= new GUIStyle(UiTheme.Heading) { alignment = TextAnchor.MiddleCenter, wordWrap = false };

            if (showBanner)
            {
                UiTheme.Shadowed(new Rect(0f, UiTheme.Height * 0.28f, UiTheme.Width, 40f), m_Banner, UiTheme.Title);
            }

            if (postersDue)
            {
                DrawPosters(network);
                return;
            }

            if (!setup.IsActive || !CircusGame.Hire.HireNetwork.LotOpen)
            {
                return;
            }

            var objective = LotSetupTexts.Objective(setup.Step, setup.GearPlaced, LotSetup.Gear.Length);
            if (!string.IsNullOrEmpty(objective))
            {
                // Under the intro's line (y 14), so both fit while the old intro still runs.
                UiTheme.Shadowed(new Rect(0f, 46f, UiTheme.Width, 30f), objective, m_ObjectiveStyle);
            }

            if (TryGetMarker(network, out var target))
            {
                DrawMarker(target);
            }

            if (m_Interactor != null && !string.IsNullOrEmpty(m_Interactor.Prompt))
            {
                var progress = m_Interactor.PromptIsRaise ? setup.TentProgress : -1f;
                var title = m_Interactor.PromptIsRaise && network.Workers > 0 ? $"{network.Workers} raising" : null;
                InteractPrompt.Draw(m_Interactor.Prompt, title, progress);
            }

            if (network.IsHost && Debug.isDebugBuild)
            {
                UiTheme.Shadowed(new Rect(12f, UiTheme.Height - 48f, 360f, 20f), LotSetupTexts.DebugFinish, UiTheme.Hint, 1f);
            }
        }

        void DrawPosters(LotSetupNetwork network)
        {
            var posters = network.Posters;
            UiTheme.Shadowed(new Rect(0f, 46f, UiTheme.Width, 30f), LotSetupTexts.PostersObjective(posters.Hung, posters.Hung + posters.Left), m_ObjectiveStyle);
            for (var spot = 0; spot < TownPosters.SpotCount; spot++)
            {
                if (posters.CanHang(spot))
                {
                    DrawMarker(LotSpots.PosterSpots[spot]);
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

        void DrawMarker(Vector3 position)
        {
            var camera = Camera.main;
            if (camera == null)
            {
                return;
            }

            var world = position + Vector3.up * k_MarkerHeight;
            var screen = camera.WorldToScreenPoint(world);
            var scale = UiTheme.ScaleFactor;
            var x = screen.x / scale;
            var y = (Screen.height - screen.y) / scale;
            if (screen.z < 0f)
            {
                // Behind the camera the screen position is mirrored, so pin the marker to the bottom edge.
                x = UiTheme.Width - x;
                y = UiTheme.Height - k_EdgeMargin;
            }

            x = Mathf.Clamp(x, k_EdgeMargin, UiTheme.Width - k_EdgeMargin);
            y = Mathf.Clamp(y, k_EdgeMargin + 70f, UiTheme.Height - k_EdgeMargin);

            var distance = Mathf.RoundToInt(Vector3.Distance(camera.transform.position, world));
            var previous = GUI.color;
            GUI.color = UiTheme.PrintYellow;
            UiTheme.Shadowed(new Rect(x - 60f, y - 22f, 120f, 24f), "◆", m_MarkerStyle, 1f);
            UiTheme.Shadowed(new Rect(x - 60f, y - 2f, 120f, 20f), $"{distance} m", m_MarkerStyle, 1f);
            GUI.color = previous;
        }
    }
}
