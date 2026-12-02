using CircusGame.Night;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// The back room's interact prompt: when the local player looks at a station it draws a small "[E] verb" with
    /// the station's name under the crosshair through <see cref="InteractPrompt"/> (UI-9). What is in the hands,
    /// the drop key and the next-step hint live on the <see cref="HotbarHud"/> now.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BackRoomHud : MonoBehaviour
    {
        // The text is rebuilt only when what is looked at changes, or a few times a second so counters in the prompt
        // (stock, papers, hooks) stay current. OnGUI runs several times per frame; this avoids a string build each.
        const float k_RebuildSeconds = 0.1f;

        string m_Prompt = string.Empty;
        string m_Title = string.Empty;
        FactoryTarget m_TextTarget;
        NightItem m_TextHeld;
        float m_TextBuiltAt = float.NegativeInfinity;

        void OnGUI()
        {
            var network = BackRoomNetwork.Current;
            var interactor = FactoryInteractor.Current;
            var factory = network != null ? network.Factory : null;
            if (factory == null || interactor == null || UiMenus.AnyOpen)
            {
                return;
            }

            var target = interactor.LookedAt;
            if (target == FactoryTarget.None)
            {
                return;
            }

            var held = factory.GetHeld(network.LocalClientId);
            var now = Time.unscaledTime;
            if (target != m_TextTarget || !held.Equals(m_TextHeld) || now - m_TextBuiltAt >= k_RebuildSeconds || now < m_TextBuiltAt)
            {
                m_TextTarget = target;
                m_TextHeld = held;
                m_TextBuiltAt = now;
                // Same slot fallback as the interact key (BAG-2), so the prompt says what E really does.
                var prompt = factory.PromptAnySlot(network.LocalClientId, target);
                var canAct = factory.PlanAnySlot(network.LocalClientId, target, out _) != FactoryAction.None;
                m_Prompt = canAct && !InteractPrompt.HasKey(prompt) ? $"E: {prompt}" : prompt;
                m_Title = BackRoomFactory.TargetName(target);
                if (factory.ForcedOpen && !factory.IsNight && Debug.isDebugBuild)
                {
                    m_Title = $"{m_Title} (dev: open by day, F9 on the host)";
                }
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            InteractPrompt.Draw(m_Prompt, m_Title);
        }
    }
}
