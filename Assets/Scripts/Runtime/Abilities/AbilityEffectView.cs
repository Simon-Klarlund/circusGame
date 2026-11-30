using CircusGame.Art;
using CircusGame.Player;
using CircusGame.UI;
using UnityEngine;

namespace CircusGame.Abilities
{
    /// <summary>
    /// Plays the visible side of an ability on every machine: a burst of coloured puffs above the user (grey smoke for
    /// the rings and the vanish, warm yellow for the rest, more for rarer abilities) and a Danish line under the
    /// crosshair ("Du jonglerer ..." / "Spiller 2 jonglerer ..."). Simple on purpose; real animations come later.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AbilityEffectView : MonoBehaviour
    {
        AbilityNetwork m_Network;

        public void Initialize(AbilityNetwork network)
        {
            m_Network = network;
            m_Network.AbilityUsed += OnUsed;
            m_Network.Notice += OnNotice;
        }

        void OnDestroy()
        {
            if (m_Network != null)
            {
                m_Network.AbilityUsed -= OnUsed;
                m_Network.Notice -= OnNotice;
            }
        }

        static void OnNotice(string text) => PickupFeedback.Toast(text);

        void OnUsed(ulong clientId, AbilityDefinition ability)
        {
            FirstPersonPlayer user = null;
            foreach (var player in FirstPersonPlayer.Players)
            {
                if (player != null && player.OwnerClientId == clientId)
                {
                    user = player;
                    break;
                }
            }

            var isMe = clientId == m_Network.LocalClientId;
            var who = isMe ? "Du" : user != null ? user.DisplayName : "En spiller";
            // The text starts with a verb in the third person; for "Du" the same form reads fine in Danish.
            PickupFeedback.Toast($"{who} {ability.UseText}");
            UiTheme.PlayConfirm();

            if (user == null)
            {
                return;
            }

            var smoky = ability.Id == AbilityCatalog.SmokeRing || ability.Id == AbilityCatalog.SmokeVanish;
            var tint = smoky ? new Color(0.85f, 0.85f, 0.88f) : ability.Rarity == AbilityRarity.Legendary
                ? UiTheme.PosterRed
                : ability.Rarity == AbilityRarity.Rare ? UiTheme.PrintYellow : UiTheme.Tobacco;
            var count = ability.Rarity == AbilityRarity.Common ? 14 : ability.Rarity == AbilityRarity.Rare ? 26 : 44;
            var position = user.transform.position + Vector3.up * (isMe ? 1.2f : 2.2f);

            ParticleFx.Burst("Ability effect", position, Quaternion.identity, count, new ParticleFx.Settings
            {
                Texture = UiTheme.SoftDot,
                ColorA = tint,
                ColorB = new Color(tint.r, tint.g, tint.b, 0.6f),
                Lifetime = new Vector2(0.8f, 1.6f),
                Speed = new Vector2(0.6f, 2.2f),
                Size = new Vector2(0.25f, 0.6f),
                Gravity = smoky ? -0.05f : 0.1f,
                Radius = 0.35f,
                EndSize = smoky ? 2.5f : 1f,
            });
        }
    }
}
