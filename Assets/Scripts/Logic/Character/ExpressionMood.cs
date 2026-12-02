namespace CircusGame.Character
{
    /// <summary>Per-character memory for <see cref="ExpressionRules"/>: holds a timed reaction (a fail, a big trick, the crowd) until it runs out.</summary>
    public sealed class ExpressionMood
    {
        FaceExpression m_Timed;
        float m_Until = float.NegativeInfinity;

        /// <summary>Wears <paramref name="expression"/> for <paramref name="seconds"/> from <paramref name="now"/>, unless coughing or smoking.</summary>
        public void Trigger(FaceExpression expression, float now, float seconds)
        {
            m_Timed = expression;
            m_Until = now + seconds;
        }

        public void Clear() => m_Until = float.NegativeInfinity;

        public FaceExpression Current(float now, bool coughing, bool inhaling, SicknessState sickness, int seed) =>
            Current(now, coughing, inhaling, ExpressionRules.SickSeverity(sickness), seed);

        public FaceExpression Current(float now, bool coughing, bool inhaling, float sickSeverity, int seed)
        {
            FaceExpression? timed = now < m_Until ? m_Timed : (FaceExpression?)null;
            return ExpressionRules.Pick(coughing, inhaling, timed, sickSeverity, ExpressionRules.Idle(now, seed));
        }
    }
}
