using CircusGame.Player;
using CircusGame.UI;
using UnityEngine;

namespace CircusGame.Abilities
{
    /// <summary>
    /// The felt side of pranks (#73) on the local player, and the line everyone sees when one lands. It only reads the
    /// running effects every machine already keeps in <see cref="AbilityNetwork.Effects"/>, so it sends nothing:
    /// upside down flips the camera, jelly legs slow and sway the player, and smoke in the eyes clouds the screen.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PrankEffectView : MonoBehaviour
    {
        AbilityNetwork m_Network;
        FirstPersonPlayer m_Touched;
        float m_Flip;
        float m_Smoke;
        float m_SmokeSeed;

        public void Initialize(AbilityNetwork network)
        {
            m_Network = network;
            m_Network.PrankLanded += OnPrankLanded;
        }

        void OnDestroy()
        {
            if (m_Network != null)
            {
                m_Network.PrankLanded -= OnPrankLanded;
            }

            Release();
        }

        void OnPrankLanded(ulong userId, ulong targetId, AbilityDefinition prank)
        {
            var me = m_Network.LocalClientId;
            var user = userId == me ? "Du" : NameOf(userId);
            var target = targetId == me ? "dig" : NameOf(targetId);
            PickupFeedback.Toast(PrankTexts.LandedLine(user, prank.UseText, target));
            if (userId == me || targetId == me)
            {
                UiTheme.PlayConfirm();
            }

            if (targetId == me && prank.Effect == AbilityEffectKind.PrankSmokeEyes)
            {
                m_SmokeSeed = Random.value * 10f;
            }
        }

        static string NameOf(ulong clientId)
        {
            var player = FirstPersonPlayer.ForClient(clientId);
            return player != null ? player.DisplayName : "en spiller";
        }

        void Update()
        {
            var local = FirstPersonPlayer.Local;
            if (local != m_Touched)
            {
                Release();
                m_Touched = local;
            }

            if (local == null || m_Network == null || !m_Network.IsReady)
            {
                m_Flip = 0f;
                m_Smoke = 0f;
                return;
            }

            var id = m_Network.LocalClientId;
            var now = Time.timeAsDouble;
            var effects = m_Network.Effects;

            var flipTarget = effects.IsActive(id, AbilityEffectKind.PrankUpsideDown, now) ? 1f : 0f;
            m_Flip = Mathf.MoveTowards(m_Flip, flipTarget, Time.deltaTime / PrankTuning.FlipSeconds);
            var roll = Mathf.SmoothStep(0f, 180f, m_Flip);

            var jelly = effects.Magnitude(id, AbilityEffectKind.PrankJellyLegs, now);
            if (jelly > 0f)
            {
                local.PrankSpeedMultiplier = Mathf.Clamp(jelly, 0.1f, 1f);
                var t = Time.time;
                roll += (Mathf.Sin(t * 2.1f) + 0.4f * Mathf.Sin(t * 5.3f)) * PrankTuning.JellyLegsWobbleDegrees;
            }
            else
            {
                local.PrankSpeedMultiplier = 1f;
            }

            local.PrankRoll = roll;

            var smokeTarget = effects.IsActive(id, AbilityEffectKind.PrankSmokeEyes, now) ? 1f : 0f;
            // Quick to cloud over, slow to clear, like real smoke.
            m_Smoke = Mathf.MoveTowards(m_Smoke, smokeTarget, Time.deltaTime * (smokeTarget > m_Smoke ? 4f : 0.8f));
        }

        void Release()
        {
            if (m_Touched != null)
            {
                m_Touched.PrankRoll = 0f;
                m_Touched.PrankSpeedMultiplier = 1f;
            }

            m_Touched = null;
            m_Flip = 0f;
            m_Smoke = 0f;
        }

        void OnGUI()
        {
            if (m_Smoke <= 0.01f || Event.current.type != EventType.Repaint)
            {
                return;
            }

            UiTheme.BeginScaled();
            var width = UiTheme.Width;
            var height = UiTheme.Height;
            var previous = GUI.color;

            // A grey veil over everything, with soft drifting puffs that leave the edges a little clearer.
            GUI.color = new Color(0.78f, 0.78f, 0.8f, 0.55f * m_Smoke);
            GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);

            var dot = UiTheme.SoftDot;
            var t = Time.time * 0.35f + m_SmokeSeed;
            for (var i = 0; i < 9; i++)
            {
                var x = width * (0.5f + 0.32f * Mathf.Sin(t + i * 1.7f));
                var y = height * (0.5f + 0.26f * Mathf.Cos(t * 0.8f + i * 2.3f));
                var size = height * (0.55f + 0.15f * Mathf.Sin(t * 1.3f + i));
                GUI.color = new Color(0.86f, 0.86f, 0.88f, 0.85f * m_Smoke);
                GUI.DrawTexture(new Rect(x - size * 0.5f, y - size * 0.5f, size, size), dot);
            }

            GUI.color = previous;
        }
    }
}
