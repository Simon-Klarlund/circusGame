using System;
using System.Collections.Generic;
using CircusGame.Character;
using CircusGame.Night;
using CircusGame.Player;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Show
{
    // The owner's per-frame input for holding, performing, smoking and judging. Split out of ShowParticipant.cs with no change in behaviour.
    public sealed partial class ShowParticipant
    {
        void UpdateHolding(ShowDirector director)
        {
            var holding = m_PromptHolds && m_Input.InteractHeld;
            SetHolding(holding);
            if (!holding)
            {
                return;
            }

            // Mouse right pushes the top towards the camera's right. The server subtracts this from the sway.
            m_SteadySendTimer -= Time.deltaTime;
            if (m_SteadySendTimer > 0f)
            {
                return;
            }

            m_SteadySendTimer = 0.05f;
            var ladderRight = LadderGeometry.Rotation(director.LadderYaw, 0f) * Vector3.right;
            var cameraRight = m_Player.transform.right;
            var side = Vector3.Dot(ladderRight, cameraRight) >= 0f ? 1f : -1f;
            var rate = m_Player.LastLookDegrees.x / Mathf.Max(Time.deltaTime, 0.001f);

            // Positive sway tilts the top towards the ladder's left, so pushing right (positive) steadies it.
            SteadyRpc(Mathf.Clamp(rate / 120f, -1f, 1f) * side);
        }

        void SetHolding(bool holding)
        {
            if (m_Holding.Value != holding && IsOwner && IsSpawned)
            {
                m_Holding.Value = holding;
            }

            if (m_Player != null)
            {
                m_Player.MovementLocked = holding;
                m_Player.YawLocked = holding;
            }
        }

        void UpdatePerformer(ShowDirector director)
        {
            if (!m_Player.IsGrounded && m_Tricks.CheckFlip(m_Player.AirYawDegrees))
            {
                TrickRpc(TrickType.Flip);
            }

            if (m_Input.PosePressed && m_Player.IsGrounded)
            {
                var feetY = m_Player.transform.position.y;
                if (feetY >= TrickDetector.LadderHeight)
                {
                    TrickRpc(TrickType.Pose);
                }
                else if (feetY < 1f)
                {
                    if (TrickDetector.IsFacingAudience(m_Player.transform.forward, m_Player.transform.position, ShowArena.AudienceCenter))
                    {
                        TrickRpc(TrickType.Bow);
                    }
                    else
                    {
                        FailRpc(FailType.BowedWrong);
                    }
                }
            }
        }

        void UpdateSmoking()
        {
            if (!HasCigarettes || m_PromptHolds)
            {
                m_Inhaling = false;
                return;
            }

            if (m_Input.UsePressed)
            {
                m_Inhaling = true;
                m_InhaleSeconds = 0f;
            }

            if (!m_Inhaling)
            {
                return;
            }

            if (m_Input.UseHeld)
            {
                m_InhaleSeconds += Time.deltaTime;
                if (m_InhaleSeconds > InhaleMax)
                {
                    m_Inhaling = false;
                    FailRpc(FailType.Coughed);
                }
            }
            else
            {
                m_Inhaling = false;
                if (m_InhaleSeconds >= k_InhaleMin && m_Player.ViewCamera != null)
                {
                    var view = m_Player.ViewCamera.transform;
                    SmokeRingRpc(view.position + view.forward * 0.4f - view.up * 0.1f, ShakyAim(view));
                }
            }
        }

        /// <summary>
        /// Owner: the felt side of the pack's blend once smoked (M4-5): speed, the high jump from the ladder, a wrecked
        /// wobble, and the short jolts the server sends. Returns the extra camera roll in degrees.
        /// </summary>
        float UpdateBlendFeel(ShowDirector director)
        {
            var blend = Role == PerformerRole.Performer && director.InShow && director.Phase != ShowPhase.Results
                ? ActiveBlend
                : StageBlendModifiers.None;

            m_Player.MoveSpeedMultiplier = blend.MoveSpeedFactor;
            m_Player.JumpHeightMultiplier = ShowDirector.Blends.JumpHeightFactorAt(blend, m_Player.transform.position.y);

            var roll = 0f;
            if (blend.WobbleDegrees > 0f)
            {
                roll += Mathf.Sin(Time.time * 0.9f) * blend.WobbleDegrees + Mathf.Sin(Time.time * 2.3f) * blend.WobbleDegrees * 0.3f;
            }

            var jolt = (Time.time - m_JoltStarted) / m_JoltSeconds;
            if (jolt >= 0f && jolt < 1f)
            {
                // Tips over fast, then comes back up slowly.
                roll += m_JoltDegrees * Mathf.Sin(Mathf.Min(1f, jolt * 4f) * Mathf.PI * 0.5f) * (1f - jolt);
            }

            return roll;
        }

        /// <summary>This player's AD3 sickness, as synced by the host.</summary>
        SicknessState OwnSickness => CharacterAppearanceNetwork.Current != null
            ? CharacterAppearanceNetwork.Current.GetSickness(OwnerClientId)
            : SicknessState.Healthy;

        /// <summary>
        /// How long you can hold the smoke before you cough (SY-6): a smoker's cough cuts it down to about half,
        /// so a sick performer coughs and ruins the trick more easily.
        /// </summary>
        float InhaleMax => Mathf.Max(k_InhaleMin + 0.6f, k_InhaleMax * (1f - 0.45f * OwnSickness.Get(SicknessEffect.CoughCloud)));

        /// <summary>Shaky hands (SY-6) knock the smoke ring up to 12 degrees off where you look, so Stefan is harder to hit.</summary>
        Vector3 ShakyAim(Transform view)
        {
            var shake = OwnSickness.Get(SicknessEffect.ShakyHands);
            if (shake <= 0f)
            {
                return view.forward;
            }

            var off = UnityEngine.Random.insideUnitCircle * (12f * shake);
            return Quaternion.AngleAxis(off.x, view.up) * Quaternion.AngleAxis(off.y, view.right) * view.forward;
        }

        void UpdateJudge()
        {
            var steps = m_Input.CardSteps;
            if (steps != 0)
            {
                PendingCard = Mathf.Clamp(PendingCard + steps, 1, 10);
            }

            if (m_Input.UsePressed)
            {
                JudgeCardRpc(PendingCard);
            }

            if (m_Input.ClapPressed)
            {
                JudgeReactionRpc(true);
            }

            if (m_Input.BooPressed)
            {
                JudgeReactionRpc(false);
            }

            if (m_Input.DrinkHeld)
            {
                m_DrinkProgress += Time.deltaTime;
                if (m_DrinkProgress >= k_DrinkSeconds)
                {
                    m_DrinkProgress = 0f;
                    DrinkRpc();
                }
            }
            else
            {
                m_DrinkProgress = 0f;
            }

            if (m_Input.ThrowPressed && Time.time - m_LastThrowTime >= 3f && (Tomatoes > 0 || Bottles > 0) && m_Player.ViewCamera != null)
            {
                m_LastThrowTime = Time.time;
                var view = m_Player.ViewCamera.transform;

                // Beer makes the aim wander.
                var wobble = UnityEngine.Random.insideUnitSphere * (Beers * 0.04f);
                var direction = (view.forward + view.up * 0.12f + wobble).normalized;
                ThrowRequestRpc(view.position + view.forward * 0.6f, direction * k_ThrowSpeed);
            }
        }
    }
}
