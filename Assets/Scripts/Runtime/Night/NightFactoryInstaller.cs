using CircusGame.UI;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Night
{
    /// <summary>
    /// Adds the night factory to the game: builds the back room and adds its network sync, interactor, held-item view
    /// and HUD. One call from <c>GameBootstrap</c>, so the night needs only one line in that shared file.
    /// </summary>
    public static class NightFactoryInstaller
    {
        public static void Install(GameObject host, NetworkManager networkManager, Material greyboxMaterial)
        {
            BackRoomLevel.Build(greyboxMaterial);
            DropOffLevel.Build(greyboxMaterial);
            host.AddComponent<BackRoomNetwork>().Initialize(networkManager);
            host.AddComponent<NightDirector>();
            host.AddComponent<FactoryInteractor>();
            host.AddComponent<RollingMinigame>();
            host.AddComponent<HeldItemView>().Initialize(greyboxMaterial);
            host.AddComponent<WorkbenchItemView>().Initialize(greyboxMaterial);
            host.AddComponent<GardenView>().Initialize(greyboxMaterial);
            host.AddComponent<ExpansionView>();
            host.AddComponent<CaravanLayout>();
            host.AddComponent<CigarBenchView>().Initialize(greyboxMaterial);
            host.AddComponent<CrewView>().Initialize(greyboxMaterial);
            host.AddComponent<BackRoomHud>();
            host.AddComponent<WagePanel>();
        }
    }
}
