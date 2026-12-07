using System.Linq;
using CircusGame.Night;
using CircusGame.Player;
using CircusGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Show
{
    /// <summary>
    /// The paper on the planning bench (SP-2), local IMGUI: one lane per freak across the 30 seconds, their energy left, and their cards below.
    /// Pick a lane, pick a card, click a second to put it there; click a placed card to take it off. Every change goes to the server through
    /// <see cref="ShowPlanNetwork"/>. Opened with E at the bench, closed with E or Esc.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShowPlanBoard : MonoBehaviour
    {
        const float k_Width = 900f;
        const float k_LabelWidth = 150f;
        const float k_LaneHeight = 34f;

        static readonly Color k_Ink = new Color(0.16f, 0.12f, 0.09f);

        ShowPlanNetwork m_Network;
        InputAction m_Close;
        InputAction m_Interact;
        bool m_Open;
        CrewId m_Lane = CrewId.Stefan;
        string m_MoveId;
        string m_Error;
        GUIStyle m_Text;
        GUIStyle m_Cell;
        Texture2D m_Pixel;

        void Awake()
        {
            m_Network = GetComponent<ShowPlanNetwork>();
            m_Close = new InputAction("PlanClose", InputActionType.Button, "<Keyboard>/escape");
            m_Interact = new InputAction("PlanInteract", InputActionType.Button, "<Keyboard>/e");
            m_Close.Enable();
            m_Interact.Enable();
            m_Pixel = Texture2D.whiteTexture;
        }

        void OnDestroy()
        {
            m_Close.Dispose();
            m_Interact.Dispose();
            if (m_Open)
            {
                UiMenus.PlanOpen = false;
            }
        }

        void Update()
        {
            if (m_Open)
            {
                if (FirstPersonPlayer.Local == null || !m_Network.LocalInReach || m_Close.WasPressedThisFrame() || m_Interact.WasPressedThisFrame())
                {
                    SetOpen(false);
                }

                return;
            }

            if (m_Network.OpenPressed && UiMenus.CanOpenPanel)
            {
                SetOpen(true);
            }
        }

        internal void SetOpen(bool open)
        {
            m_Open = open;
            UiMenus.PlanOpen = open;
            m_Error = null;
            if (open)
            {
                UiTheme.PlayOpen();
                UiMenus.FreeCursor();
            }
            else
            {
                UiTheme.PlayClose();
                UiMenus.RelockCursor();
            }
        }

        void OnGUI()
        {
            if (!m_Open)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            m_Text ??= new GUIStyle(GUI.skin.label) { fontSize = 13, richText = true, normal = { textColor = k_Ink }, wordWrap = true };
            m_Cell ??= new GUIStyle(GUI.skin.label) { fontSize = 10, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip, normal = { textColor = Color.white } };

            var plan = m_Network.Plan;
            if (!plan.Freaks.Contains(m_Lane) && plan.Freaks.Count > 0)
            {
                m_Lane = plan.Freaks[0];
            }

            var hand = ShowMoves.For(m_Lane);
            var height = 150f + plan.Freaks.Count * k_LaneHeight + 30f * ((hand.Count + 2) / 3);
            var paper = new Rect((UiTheme.Width - k_Width) * 0.5f, Mathf.Max(20f, (UiTheme.Height - height) * 0.5f), k_Width, height);
            Fill(paper, UiTheme.Paper);

            var y = paper.y + 10f;
            GUI.Label(new Rect(paper.x + 16f, y, k_Width - 32f, 22f), $"<b>Tonight's show: {ShowPlanTuning.ShowSeconds} seconds</b>   pick a freak, pick a card, click a second. Click a card on the paper to take it off.", m_Text);
            y += 30f;

            var gridX = paper.x + 16f + k_LabelWidth;
            var cell = (k_Width - 32f - k_LabelWidth) / ShowPlanTuning.ShowSeconds;
            for (var s = 0; s < ShowPlanTuning.ShowSeconds; s += 5)
            {
                GUI.Label(new Rect(gridX + s * cell, y, 30f, 16f), s + "s", m_Text);
            }

            y += 18f;
            foreach (var freak in plan.Freaks)
            {
                DrawLane(plan, freak, new Rect(paper.x + 16f, y, k_Width - 32f, k_LaneHeight - 4f), gridX, cell);
                y += k_LaneHeight;
            }

            y += 6f;
            GUI.Label(new Rect(paper.x + 16f, y, k_Width - 32f, 20f), $"<b>{CrewDefinition.Get(m_Lane).Name}'s cards</b> (seconds · energy · hype)", m_Text);
            y += 22f;
            for (var i = 0; i < hand.Count; i++)
            {
                var move = hand[i];
                var rect = new Rect(paper.x + 16f + (i % 3) * 290f, y + (i / 3) * 30f, 282f, 26f);
                var selected = move.Id == m_MoveId;
                if (GUI.Toggle(rect, selected, $"{move.Name}   {move.Seconds}s · {move.Energy} · +{move.Hype:0}", GUI.skin.button) != selected)
                {
                    m_MoveId = selected ? null : move.Id;
                    UiTheme.PlayClick();
                }
            }

            y += 30f * ((hand.Count + 2) / 3) + 4f;
            var result = ShowPlanScore.Run(plan);
            var footer = $"Hype from the plan: <b>{result.Hype:+0;-0}</b>   empty stage: {result.IdleSeconds}s";
            if (!string.IsNullOrEmpty(m_Error))
            {
                footer += $"   <color=#A4502A>{m_Error}</color>";
            }

            GUI.Label(new Rect(paper.x + 16f, y, k_Width - 200f, 22f), footer, m_Text);
            if (GUI.Button(new Rect(paper.xMax - 176f, y - 2f, 160f, 24f), "Clear the paper"))
            {
                m_Network.RequestClear();
            }
        }

        void DrawLane(ShowPlan plan, CrewId freak, Rect row, float gridX, float cell)
        {
            var label = $"{CrewDefinition.Get(freak).Name}  {plan.EnergyLeft(freak)}/{plan.EnergyOf(freak)}";
            if (GUI.Toggle(new Rect(row.x, row.y, k_LabelWidth - 8f, row.height), freak == m_Lane, label, GUI.skin.button) && freak != m_Lane)
            {
                m_Lane = freak;
                m_MoveId = null;
            }

            Fill(new Rect(gridX, row.y, cell * ShowPlanTuning.ShowSeconds, row.height), new Color(0f, 0f, 0f, 0.08f));
            for (var s = 0; s < ShowPlanTuning.ShowSeconds; s++)
            {
                var rect = new Rect(gridX + s * cell + 1f, row.y + 1f, cell - 2f, row.height - 2f);
                if (plan.TryGetAt(freak, s, out _) || !GUI.Button(rect, GUIContent.none, GUIStyle.none))
                {
                    continue;
                }

                if (freak != m_Lane || m_MoveId == null)
                {
                    m_Lane = freak;
                    m_Error = "Pick one of the cards below first.";
                    continue;
                }

                m_Error = m_Network.Check(freak, m_MoveId, s);
                if (m_Error == null)
                {
                    m_Network.RequestPlace(freak, m_MoveId, s);
                    UiTheme.PlayConfirm();
                }
                else
                {
                    UiTheme.PlayError();
                }
            }

            foreach (var placed in plan.Moves)
            {
                if (placed.Freak != freak)
                {
                    continue;
                }

                var rect = new Rect(gridX + placed.Start * cell + 1f, row.y + 1f, placed.Move.Seconds * cell - 2f, row.height - 2f);
                Fill(rect, placed.Move.IsSmoke ? UiTheme.SmokeBlue : placed.Move.Energy == 0 ? UiTheme.PrintGreen : UiTheme.PosterRed);
                if (GUI.Button(rect, placed.Move.Name, m_Cell) && !ShowPlanNetwork.Locked)
                {
                    m_Network.RequestRemove(freak, placed.Start);
                    UiTheme.PlayDrop();
                }
            }
        }

        void Fill(Rect rect, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, m_Pixel);
            GUI.color = previous;
        }
    }
}
