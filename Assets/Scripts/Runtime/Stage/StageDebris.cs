using UnityEngine;

namespace CircusGame.Stage
{
    /// <summary>
    /// Marks a part that fell or toppled and is now loose physics debris. Debris is local to each machine
    /// (cosmetic, not synced) and is ignored by the builder's aiming.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StageDebris : MonoBehaviour
    {
    }
}
