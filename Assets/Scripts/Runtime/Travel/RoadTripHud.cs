using CircusGame.UI;
using CircusGame.Vehicles;
using UnityEngine;

namespace CircusGame.Travel
{
    /// <summary>
    /// Placeholder screen for the road trip (#80): the objective and distance bar while driving, and in the cutscene a
    /// second camera that circles the truck, letterbox bars and a few English caption cards about the road and the
    /// tobacco baron. At the gate the arrival card says the next town comes after the demo. No art, only boxes and text.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RoadTripHud : MonoBehaviour
    {
        const float k_BarFraction = 0.12f;
        const float k_BarFadeSeconds = 1.2f;
        const float k_CardFadeSeconds = 0.6f;
        const float k_OpeningBlackSeconds = 4f;
        const float k_OrbitRadius = 13f;
        const float k_OrbitHeight = 3.2f;
        const float k_OrbitStartDegrees = 110f;
        const float k_OrbitEndDegrees = 250f;

        GameObject m_CameraObject;
        GUIStyle m_ObjectiveStyle;
        GUIStyle m_CardStyle;
        GUIStyle m_BigStyle;
        GUIStyle m_HintCenter;
        readonly ArrivalCall m_Call = new ArrivalCall();
        CircusGame.Audio.CallVoice m_Voice;

        void OnDisable()
        {
            DestroyCamera();
        }

        void LateUpdate()
        {
            var network = RoadTripNetwork.Current;
            var truck = TruckController.Current;
            if (network == null || truck == null || network.Trip.Phase != RoadTripPhase.Cutscene)
            {
                DestroyCamera();
                return;
            }

            if (m_CameraObject == null)
            {
                m_CameraObject = new GameObject("Road trip cutscene camera");
                var camera = m_CameraObject.AddComponent<Camera>();
                camera.depth = 100f;
                camera.fieldOfView = 55f;
                camera.nearClipPlane = 0.3f;
                camera.farClipPlane = 1500f;
                camera.clearFlags = CameraClearFlags.Skybox;
            }

            var t = network.Trip.PhaseSeconds / RoadTripTuning.CutsceneSeconds;
            if (network.Trip.IsArrival)
            {
                PlaceCityFlyover(Mathf.Clamp01(t));
                return;
            }

            var angle = truck.transform.eulerAngles.y + Mathf.Lerp(k_OrbitStartDegrees, k_OrbitEndDegrees, Mathf.SmoothStep(0f, 1f, t));
            // Eased so the orbit starts and stops softly (POL-18); the cut in and out is LoadingScreen.Flash in RoadTripNetwork.
            var focus = truck.transform.position + Vector3.up * 1.6f;
            var offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * k_OrbitRadius + Vector3.up * k_OrbitHeight;
            m_CameraObject.transform.SetPositionAndRotation(focus + offset, Quaternion.LookRotation(-offset));
        }

        /// <summary>
        /// The arrival cutscene (CH-3) shows the town, not the truck: it starts high over the lot ("this is where you're going"), then
        /// swings south-east and comes down behind the truck on the port square, looking west over the square, the fan and the Boulevard
        /// with the river behind (#510).
        /// </summary>
        void PlaceCityFlyover(float t)
        {
            var eased = Mathf.SmoothStep(0f, 1f, t);
            var lot = World.GreyboxLevel.OverviewCameraTarget;
            var square = RoadTripLevel.ArriveStart;
            var start = lot + new Vector3(-70f, 55f, -70f);
            var end = square + new Vector3(32f, 14f, 0f);
            var position = Vector3.Lerp(start, end, eased);
            var look = Vector3.Lerp(lot, square + new Vector3(-70f, 2f, 0f), eased);
            m_CameraObject.transform.SetPositionAndRotation(position, Quaternion.LookRotation(look - position));
        }

        void DestroyCamera()
        {
            if (m_CameraObject != null)
            {
                Destroy(m_CameraObject);
                m_CameraObject = null;
            }
        }

        void OnGUI()
        {
            var network = RoadTripNetwork.Current;
            if (network == null)
            {
                return;
            }

            var trip = network.Trip;
            if (Event.current.type == EventType.Repaint)
            {
                m_Call.Tick(trip.IsArrival && trip.Phase == RoadTripPhase.Arriving, trip.Progress01, Time.unscaledDeltaTime);
                if (m_Voice == null)
                {
                    m_Voice = gameObject.AddComponent<CircusGame.Audio.CallVoice>();
                }

                // The ring and his mumble follow the call; outside it this keeps the speaker quiet.
                m_Voice.Show(m_Call.IsRinging, m_Call.CurrentLine, ArrivalCall.LineSeconds, m_Call.LineIndex);
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            m_ObjectiveStyle ??= new GUIStyle(UiTheme.Heading) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
            m_CardStyle ??= new GUIStyle(UiTheme.Center) { fontSize = 20, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            m_BigStyle ??= new GUIStyle(UiTheme.Title) { fontSize = 34, alignment = TextAnchor.MiddleCenter, wordWrap = false };

            switch (trip.Phase)
            {
                case RoadTripPhase.Leaving:
                case RoadTripPhase.Arriving:
                    DrawDriving(trip);
                    DrawCall();
                    break;
                case RoadTripPhase.Cutscene:
                    DrawCutscene(network, trip);
                    break;
                case RoadTripPhase.Arrived:
                    DrawArrived(trip.IsArrival);
                    break;
            }

            var notice = network.Notice;
            if (!string.IsNullOrEmpty(notice))
            {
                var area = new Rect((UiTheme.Width - 640f) * 0.5f, UiTheme.Height - 150f, 640f, 44f);
                UiTheme.Panel(area);
                GUI.Label(area, notice, UiTheme.Center);
            }
        }

        void DrawDriving(RoadTrip trip)
        {
            if (trip.IsArrival)
            {
                MissionHud.Objective("trip", ArrivalCaptions.Objective);
                UiTheme.Shadowed(new Rect(0f, 62f, UiTheme.Width, 20f), ArrivalCaptions.ObjectiveHint, m_HintCenter ??= new GUIStyle(UiTheme.Hint) { alignment = TextAnchor.MiddleCenter }, 1f);
            }
            else
            {
                MissionHud.Objective("trip", RoadTripCaptions.Objective(trip.Phase));
            }

            var bar = new Rect((UiTheme.Width - 320f) * 0.5f, 48f, 320f, 10f);
            UiTheme.Bar(bar, trip.Progress01, UiTheme.Tobacco);
        }

        void DrawCall()
        {
            if (!m_Call.IsActive)
            {
                return;
            }

            // His poster portrait pops up top right on every machine (AR-5), with the subtitle under it.
            CallCard.Draw(ArrivalCall.Portrait, ArrivalCall.Caller, m_Call.CurrentLine, m_Call.LineProgress01, m_Call.IsRinging, m_Call.SecondsIn);
        }

        void DrawCutscene(RoadTripNetwork network, RoadTrip trip)
        {
            var seconds = trip.PhaseSeconds;
            var fade = Mathf.Clamp01(Mathf.Min(seconds, RoadTripTuning.CutsceneSeconds - seconds) / k_BarFadeSeconds);
            // Eased, so the letterbox glides in and out instead of moving at a constant speed (POL-17).
            var barHeight = UiTheme.Height * k_BarFraction * (fade * fade * (3f - 2f * fade));

            var previous = GUI.color;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0f, 0f, UiTheme.Width, barHeight), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0f, UiTheme.Height - barHeight, UiTheme.Width, barHeight), Texture2D.whiteTexture);
            GUI.color = previous;

            var arrival = trip.IsArrival;
            if (arrival && seconds < k_OpeningBlackSeconds)
            {
                // AR-1: the arrival opens on black (engine and radio only) and fades into the cab.
                var black = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((seconds - 1f) / (k_OpeningBlackSeconds - 1f)));
                GUI.color = new Color(0f, 0f, 0f, black);
                GUI.DrawTexture(new Rect(0f, 0f, UiTheme.Width, UiTheme.Height), Texture2D.whiteTexture);
                GUI.color = previous;
            }

            var index = arrival ? ArrivalCaptions.CardIndexAt(seconds) : RoadTripCaptions.CardIndexAt(seconds);
            if (index >= 0)
            {
                var cardLength = RoadTripTuning.CutsceneSeconds / (arrival ? ArrivalCaptions.CardCount : RoadTripCaptions.CardCount);
                var into = seconds - index * cardLength;
                var alpha = Mathf.Clamp01(Mathf.Min(into, cardLength - into) / k_CardFadeSeconds);
                GUI.color = new Color(1f, 1f, 1f, alpha);
                if (arrival && index == 0)
                {
                    // The chapter title gets the big poster lettering in the middle of the screen.
                    UiTheme.Shadowed(new Rect(0f, UiTheme.Height * 0.4f, UiTheme.Width, 60f), ArrivalCaptions.Card(0), m_BigStyle);
                }
                else
                {
                    // The card sits on a dark poster plate and slides up a little as it fades in.
                    var slide = (1f - alpha) * 16f;
                    var area = new Rect((UiTheme.Width - 760f) * 0.5f, UiTheme.Height - barHeight - 90f + slide, 760f, 80f);
                    GUI.color = new Color(0.08f, 0.07f, 0.06f, 0.55f * alpha);
                    GUI.DrawTexture(new Rect(area.x - 16f, area.y - 4f, area.width + 32f, area.height + 8f), Texture2D.whiteTexture);
                    GUI.color = new Color(UiTheme.PrintYellow.r, UiTheme.PrintYellow.g, UiTheme.PrintYellow.b, alpha);
                    GUI.DrawTexture(new Rect(area.x - 16f, area.y - 4f, 4f, area.height + 8f), Texture2D.whiteTexture);
                    GUI.color = new Color(1f, 1f, 1f, alpha);
                    UiTheme.Shadowed(area, arrival ? ArrivalCaptions.Card(index) : RoadTripCaptions.Card(index), m_CardStyle);
                }

                GUI.color = previous;
            }

            if (network.IsHost)
            {
                UiTheme.Shadowed(new Rect(12f, UiTheme.Height - 28f, 360f, 20f), "Enter: skip the cutscene (host)", UiTheme.Hint, 1f);
            }
        }

        void DrawArrived(bool arrival)
        {
            UiTheme.Shadowed(new Rect(0f, UiTheme.Height * 0.3f, UiTheme.Width, 50f), arrival ? ArrivalCaptions.ArrivedTitle : RoadTripCaptions.ArrivedTitle, m_BigStyle);
            // On a dark band: the bunting and wires behind it broke up the bare text (#363).
            UiTheme.Backed(new Rect(UiTheme.Width * 0.5f - 300f, UiTheme.Height * 0.3f + 56f, 600f, 34f), arrival ? ArrivalCaptions.ArrivedBody : RoadTripCaptions.ArrivedBody, m_ObjectiveStyle);
        }
    }
}
