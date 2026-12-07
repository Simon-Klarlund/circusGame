using System;
using System.Collections;
using System.IO;
using CircusGame.Art;
using CircusGame.DayNight;
using CircusGame.Night;
using CircusGame.Player;
using CircusGame.UI;
using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>
    /// The <c>-showtest</c> launch switch, for playtest screenshots of the planned show (SP-1 to SP-6): on the host (<c>-host -skipintro</c>)
    /// it hires two more freaks, fills the paper at the planning bench, opens the board, starts the show and saves full screenshots (HUD
    /// included) every few seconds into a <c>ShowTest</c> folder next to the build's data folder, logging every announcement, then quits.
    /// </summary>
    sealed class ShowTest : MonoBehaviour
    {
        string m_Folder;
        int m_Shot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (Array.Exists(Environment.GetCommandLineArgs(), a => string.Equals(a, "-showtest", StringComparison.OrdinalIgnoreCase)))
            {
                DontDestroyOnLoad(new GameObject("Show test").AddComponent<ShowTest>().gameObject);
            }
        }

        IEnumerator Start()
        {
            while (ArtDressing.Building || FirstPersonPlayer.Local == null || ShowDirector.Instance == null || ShowPlanNetwork.Current == null ||
                   BackRoomNetwork.Current == null || BackRoomNetwork.Current.Factory == null)
            {
                yield return null;
            }

            yield return new WaitForSeconds(4f);
            m_Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "ShowTest"));
            Directory.CreateDirectory(m_Folder);
            ShowDirector.Announced += line => Debug.Log($"Show test feed: {line}");
            DayNightCycle.Current?.JumpToDayOne(0.35);

            var factory = BackRoomNetwork.Current.Factory;
            Debug.Log($"Show test: hire snake man {factory.HireCrew(CrewId.SnakeMan)}, bear {factory.HireCrew(CrewId.Bear)}");
            var player = FirstPersonPlayer.Local;
            player.TeleportTo(ShowPlanNetwork.Spot + new Vector3(0f, 0.1f, -1.2f), 0f);
            yield return new WaitForSeconds(2f);
            Shot("bench");

            var bench = ShowPlanNetwork.Current;
            Place(bench, CrewId.Stefan, "tug", 0);
            Place(bench, CrewId.Stefan, "ladder", 8);
            Place(bench, CrewId.Stefan, "tug", 16); // should fail: not enough energy
            for (var s = 16; s + 2 <= ShowPlanTuning.ShowSeconds; s += 2)
            {
                Place(bench, CrewId.Stefan, "bow", s);
            }

            Place(bench, CrewId.SnakeMan, "signature", 4);
            Place(bench, CrewId.SnakeMan, "pose", 12);
            Place(bench, CrewId.SnakeMan, "smoke", 18); // should fail without packs on the shelf
            Place(bench, CrewId.Bear, "signature", 20);
            yield return new WaitForSeconds(1f);

            var board = bench.GetComponent<ShowPlanBoard>();
            board.SetOpen(true);
            yield return null;
            yield return null;
            Debug.Log($"Show test: board open {UiMenus.PlanOpen}, cursor {Cursor.lockState}, in reach {bench.LocalInReach}");
            Shot("board-early");
            yield return new WaitForSeconds(2f);
            Shot("board");
            Cursor.lockState = CursorLockMode.Locked;
            yield return new WaitForSeconds(0.5f);
            Shot("board-cursor-locked");
            board.SetOpen(false);
            UiMenus.FreeCursor();
            yield return new WaitForSeconds(0.5f);
            Shot("cursor-free-no-board");
            UiMenus.RelockCursor();

            Debug.Log($"Show test: start lock '{ShowDirector.StartLock}'");
            ShowDirector.SetupLockedReason = null;
            ShowDirector.PreShowLockedReason = null;
            ShowDirector.StartLockedReason = null;
            player.TeleportTo(ShowArena.RingCenter + new Vector3(0f, 0.1f, 5.2f), 180f); // in front of the benches, facing the freaks
            yield return new WaitForSeconds(1.5f);
            Shot("ring-before");

            var participant = ShowParticipant.Local;
            ShowDirector.Instance.HandleInteraction(participant, ShowInteraction.StartShow);
            for (var t = 0; t < 70 && ShowDirector.Instance.InShow; t += 3)
            {
                yield return new WaitForSeconds(3f);
                var d = ShowDirector.Instance;
                Debug.Log($"Show test: t {t} phase {d.Phase} act {d.ActSecond:0.0} hype {d.Hype:0.0} stefan {d.StefanPose}");
                Shot($"{d.Phase}-{t:00}");
            }

            Debug.Log($"Show test: done, in show {ShowDirector.Instance.InShow}");
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        static void Place(ShowPlanNetwork bench, CrewId freak, string move, int start)
        {
            var why = bench.Check(freak, move, start);
            Debug.Log($"Show test: place {freak} {move} at {start}: {why ?? "ok"}");
            bench.RequestPlace(freak, move, start);
        }

        void Shot(string name)
        {
            var path = Path.Combine(m_Folder, $"{++m_Shot:00}-{name}.png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log($"Show test: shot {path}");
        }
    }
}
