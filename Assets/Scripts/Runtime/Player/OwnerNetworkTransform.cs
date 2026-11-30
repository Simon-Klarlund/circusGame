using Unity.Netcode.Components;
using UnityEngine;

namespace CircusGame.Player
{
    /// <summary>
    /// Owner-authoritative <see cref="NetworkTransform"/>: each player moves their own body locally (no input lag),
    /// and everyone else sees it interpolated. Fine for co-op between friends; cheat protection is not a goal.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OwnerNetworkTransform : NetworkTransform
    {
        protected override void Awake()
        {
            base.Awake();

            // A walking player only turns around the Y axis and never changes scale.
            SyncRotAngleX = false;
            SyncRotAngleZ = false;
            SyncScaleX = false;
            SyncScaleY = false;
            SyncScaleZ = false;
        }

        protected override bool OnIsServerAuthoritative() => false;
    }
}
