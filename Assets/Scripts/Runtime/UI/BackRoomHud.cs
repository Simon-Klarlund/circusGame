using CircusGame.Night;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// Small IMGUI prompt at the bottom centre while the local player looks at a back room station, plus what they
    /// carry. Placeholder until the real HUD is designed; help text is on by default as in milestone 2 (M2-7).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BackRoomHud : MonoBehaviour
    {
        const float k_Width = 460f;

        // The text is rebuilt only when what is looked at or held changes, or a few times a second so counters in the
        // prompt (stock, papers, hooks) stay current. OnGUI runs several times per frame; this avoids a string build each.
        const float k_RebuildSeconds = 0.1f;

        GUIStyle m_Style;
        string m_Text = string.Empty;
        int m_Lines;
        FactoryTarget m_TextTarget;
        NightItem m_TextHeld;
        bool m_TextForced;
        bool m_TextNight;
        float m_TextBuiltAt = float.NegativeInfinity;

        void OnGUI()
        {
            var network = BackRoomNetwork.Current;
            var interactor = FactoryInteractor.Current;
            var factory = network != null ? network.Factory : null;
            if (factory == null || interactor == null)
            {
                return;
            }

            var held = factory.GetHeld(network.LocalClientId);
            var target = interactor.LookedAt;
            if (held.IsEmpty && target == FactoryTarget.None)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            m_Style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = true };

            var forced = factory.ForcedOpen && !factory.IsNight;
            var now = Time.unscaledTime;
            if (target != m_TextTarget || !held.Equals(m_TextHeld) || forced != m_TextForced
                || now - m_TextBuiltAt >= k_RebuildSeconds || now < m_TextBuiltAt)
            {
                m_TextTarget = target;
                m_TextHeld = held;
                m_TextForced = forced;
                m_TextBuiltAt = now;
                Rebuild(factory, network.LocalClientId, target, held);
            }

            var height = 18f + 22f * m_Lines;
            var area = new Rect((UiTheme.Width - k_Width) * 0.5f, UiTheme.Height - height - 90f, k_Width, height);
            GUI.Box(area, GUIContent.none);
            GUI.Label(area, m_Text, m_Style);
        }

        void Rebuild(BackRoomFactory factory, ulong localClientId, FactoryTarget target, NightItem held)
        {
            var lines = 0;
            var text = string.Empty;
            if (target != FactoryTarget.None)
            {
                var plan = factory.Plan(localClientId, target);
                var prompt = factory.Prompt(localClientId, target);
                text = plan == FactoryAction.None
                    ? $"{BackRoomFactory.TargetName(target)}: {prompt}"
                    : $"<b>{BackRoomFactory.TargetName(target)}</b> · <color=#F2C14E>[E]</color> {prompt}";
                lines++;

                if (factory.ForcedOpen && !factory.IsNight)
                {
                    text = $"{text}\nUdvikler: fabrikken er åben om dagen (F9 på værten)";
                    lines++;
                }
            }

            if (!held.IsEmpty)
            {
                var holding = $"I hænderne: {held.DisplayName} · <color=#F2C14E>[G]</color> smid";
                text = lines > 0 ? $"{text}\n{holding}" : holding;
                lines++;

                // Playtest: after picking up tobacco there was no hint what to do next.
                var hint = BackRoomFactory.NextStepHint(held);
                if (!string.IsNullOrEmpty(hint))
                {
                    text = $"{text}\n{hint}";
                    lines += 2;
                }
            }

            m_Text = text;
            m_Lines = lines;
        }
    }
}
