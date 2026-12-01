using System;
using System.Collections.Generic;
using CircusGame.Character;
using CircusGame.Night;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CircusGame.Show
{
    // Blends smoked in the show (#40, #42, docs/milestone-4.md section 7, M4-5, SC-1 to SC-5), on the server. The rules
    // are in StageBlendEffects; this part of the director applies them to hype, the ladder and the performers. It lives
    // in its own file so ShowDirector.cs only has small hooks (other M4 work adds hooks there too).
    public sealed partial class ShowDirector
    {
        const float k_BadBatchPush = 3.2f;
        const float k_StumblePush = 2.2f;

        static readonly StageBlendEffects s_Blends = new StageBlendEffects();
        static readonly WizardDust s_Wizard = new WizardDust(s_Blends.Tuning.Wizard);

        readonly Dictionary<ulong, float> m_BlendCoughAt = new Dictionary<ulong, float>();
        readonly Dictionary<ulong, float> m_BlendStumbleAt = new Dictionary<ulong, float>();
        readonly List<StageBlendModifiers> m_LadderBlends = new List<StageBlendModifiers>();

        /// <summary>The rules for blends on stage, shared by every machine (they hold no state).</summary>
        public static StageBlendEffects Blends => s_Blends;

        /// <summary>The rules for the wizard-dust effects (Q33, TS-1 to TS-6), shared by every machine.</summary>
        public static WizardDust Wizard => s_Wizard;

        /// <summary>
        /// Raised on every machine when a smoke ring is blown, with the pack's blend and quality, so the ring can be
        /// tinted (raised just before <see cref="SmokeRingBlown"/>).
        /// </summary>
        public static event Action<Vector3, Vector3, Additive, int> SmokeRingBlended;

        /// <summary>
        /// Server: one cigarette from the sender's pack is smoked. Reports it to the sickness rules with the pack's
        /// quality (a bad batch hits hard, SY-3), and the first one starts the blend for the rest of the show.
        /// </summary>
        void OnPackSmoked(ShowParticipant sender, StageBlendModifiers blend)
        {
            SicknessDirector.ReportSmoked(sender.OwnerClientId, blend.Quality);
            ReportTalentSmoke(blend);
            if (sender.HasSmoked)
            {
                return;
            }

            sender.MarkSmokedServer();
            m_BlendCoughAt.Remove(sender.OwnerClientId);
            m_BlendStumbleAt.Remove(sender.OwnerClientId);

            // Wizard dust rolls one of four effects on the host and lasts a while (TS-1, TS-2); a bad batch wrecks you instead.
            var line = StageBlendTexts.KickedIn(sender.DisplayName, blend);
            if (blend.Additive == Additive.WizardDust && !blend.IsBadBatch)
            {
                var wizard = s_Wizard.Roll(Random.value);
                sender.StartWizardEffectServer(wizard, Now);
                line = WizardDustTexts.KickedIn(sender.DisplayName, wizard);
            }

            if (!string.IsNullOrEmpty(line))
            {
                AnnounceRpc(line);
            }

            if (blend.IsBadBatch)
            {
                // Wrecked (K6): the audience loses hype at once and the performer topples. Falls that follow are
                // judged by the normal rules, so the first one still makes the audience laugh.
                m_Model.ApplyBonus(-blend.BadBatchHypeLoss);
                ReactionRpc(CrowdReaction.Gasp);
                sender.BlendJoltRpc(SidePush(sender, k_BadBatchPush), 40f, 2f);
            }
        }

        /// <summary>Server: a chili or bad cigarette can end the smoke ring in a cough, which is a fail. True if it did.</summary>
        bool RingCoughed(ShowParticipant sender, StageBlendModifiers blend)
        {
            if (blend.RingCoughChance <= 0f || Random.value >= blend.RingCoughChance)
            {
                return false;
            }

            ReactionRpc(CrowdReaction.Cough);
            SicknessDirector.ReportShowMishap(sender.OwnerClientId, FailType.Coughed);
            ApplyFail(FailType.Coughed, StageBlendTexts.Cough(sender.DisplayName), sender);
            return true;
        }

        /// <summary>Server: wizard dust doubles the points for the jump from the ladder.</summary>
        static float BlendTrickFactor(ShowParticipant sender, TrickType trick) =>
            trick == TrickType.JumpFromLadder ? sender.ActiveBlend.JumpPointsFactor : 1f;

        /// <summary>Server: the sway factor of every smoker standing on the ladder or holding it (cherry calms, a bad batch shakes).</summary>
        float LadderBlendSwayFactor()
        {
            m_LadderBlends.Clear();
            foreach (var participant in ShowParticipant.All)
            {
                if (participant.HasSmoked && (IsHolding(participant) || IsOnTop(participant)))
                {
                    m_LadderBlends.Add(participant.ActiveBlend);
                }
            }

            return s_Blends.CombinedSwayFactor(m_LadderBlends);
        }

        /// <summary>Server: chili coughs and bad-batch stumbles during the act.</summary>
        void UpdateStageBlends()
        {
            ExpireWizardEffects();

            if (m_Phase.Value != ShowPhase.Act)
            {
                m_BlendCoughAt.Clear();
                m_BlendStumbleAt.Clear();
                return;
            }

            var now = (float)Now;
            foreach (var participant in ShowParticipant.All)
            {
                if (participant.Role != PerformerRole.Performer)
                {
                    continue;
                }

                var blend = participant.ActiveBlend;
                var id = participant.OwnerClientId;

                if (blend.CoughIntervalSeconds > 0f && Due(m_BlendCoughAt, id, now, blend.CoughIntervalSeconds))
                {
                    // A chili cough on (or at) the ladder kicks it (milestone 4, section 7). Not a fail by itself.
                    ReactionRpc(CrowdReaction.Cough);
                    if (IsOnTop(participant) || IsHolding(participant))
                    {
                        m_SwayVelocity += (Random.value < 0.5f ? -1f : 1f) * s_Blends.Tuning.ChiliCoughSwayKick;
                    }

                    participant.BlendJoltRpc(Vector3.zero, 5f, 0.5f);
                }

                if (blend.StumbleIntervalSeconds > 0f && Due(m_BlendStumbleAt, id, now, blend.StumbleIntervalSeconds))
                {
                    participant.BlendJoltRpc(SidePush(participant, k_StumblePush), 15f, 1.2f);
                    if (IsOnTop(participant))
                    {
                        m_SwayVelocity += (Random.value < 0.5f ? -1f : 1f) * s_Blends.Tuning.ChiliCoughSwayKick;
                    }
                }
            }
        }

        /// <summary>Server: wizard effects end after their duration, or when the show is over.</summary>
        void ExpireWizardEffects()
        {
            foreach (var participant in ShowParticipant.All)
            {
                var effect = participant.ActiveWizardEffect;
                if (effect == WizardEffect.None)
                {
                    continue;
                }

                if (InShow && s_Wizard.IsActive(effect, participant.WizardStartedAtServer, Now))
                {
                    continue;
                }

                participant.ClearWizardEffectServer();
                var line = WizardDustTexts.WoreOff(participant.DisplayName, effect);
                if (!string.IsNullOrEmpty(line) && InShow)
                {
                    AnnounceRpc(line);
                }
            }
        }

        /// <summary>True when the timer for <paramref name="id"/> has run out; starts or restarts it.</summary>
        static bool Due(Dictionary<ulong, float> timers, ulong id, float now, float interval)
        {
            if (!timers.TryGetValue(id, out var at))
            {
                // The first one comes a little early or late, so two smokers don't cough in step.
                timers[id] = now + interval * Random.Range(0.5f, 1f);
                return false;
            }

            if (now < at)
            {
                return false;
            }

            timers[id] = now + interval;
            return true;
        }

        static Vector3 SidePush(ShowParticipant participant, float speed)
        {
            var side = participant.transform.right * (Random.value < 0.5f ? -1f : 1f);
            return (side - participant.transform.forward * 0.3f).normalized * speed;
        }
    }
}
