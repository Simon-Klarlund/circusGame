using UnityEngine;

namespace CircusGame.Stage
{
    /// <summary>Sits on the root of a placed part so a raycast hit can be traced back to the part id.</summary>
    [DisallowMultipleComponent]
    public sealed class StagePartTag : MonoBehaviour
    {
        public int PartId { get; private set; }

        public void Setup(int partId) => PartId = partId;
    }
}
