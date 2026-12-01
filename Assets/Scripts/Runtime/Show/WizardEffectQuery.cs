using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>
    /// Static questions other systems can ask about wizard-dust effects (#41, TS-4), like <c>AbilityEffectQuery</c>. Every
    /// machine can answer, because the effect is replicated on <see cref="ShowParticipant"/>. Answers "no" outside a session.
    /// </summary>
    public static class WizardEffectQuery
    {
        /// <summary>True while this player is a wizard-dust bear. The police bear takes them for a colleague.</summary>
        public static bool IsBear(ulong clientId)
        {
            var participant = ShowParticipant.ForClient(clientId);
            return participant != null && participant.ActiveWizardEffect == WizardEffect.Bear;
        }
    }
}
