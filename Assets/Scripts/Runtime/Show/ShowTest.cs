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
            foreach (var freak in new[] { CrewId.SnakeMan, CrewId.Bear, CrewId.CannonballMan, CrewId.FireEater })
            {
                Debug.Log($"Show test: hire {freak} {factory.HireCrew(freak)}");
            }
            var player = FirstPersonPlayer.Local;
            player.TeleportTo(ShowPlanNetwork.Spot + new Vector3(0f, 0.1f, -1.2f), 0f);
            yield return new WaitForSeconds(2f);
            yield return Shot("bench");

            var bench = ShowPlanNetwork.Current;
            Place(bench, CrewId.Stefan, "tug", 0);
            Place(bench, CrewId.Stefan, "ladder", 8);
            Place(bench, CrewId.Stefan, "tug", 16); // should fail: not enough energy
            for (var s = 16; s + 2 <= ShowPlanTuning.ShowSeconds; s += 2)
            {
                Place(bench, CrewId.Stefan, "bow", s);
            }

            Place(bench, CrewId.SnakeMan, "signature", 2);
            Place(bench, CrewId.SnakeMan, "pose", 12);
            Place(bench, CrewId.SnakeMan, "smoke", 18); // should fail without packs on the shelf
            Place(bench, CrewId.Bear, "signature", 9);
            Place(bench, CrewId.CannonballMan, "signature", 18);
            Place(bench, CrewId.FireEater, "signature", 23);
            yield return new WaitForSeconds(1f);

            var board = bench.GetComponent<ShowPlanBoard>();
            board.SetOpen(true);
            yield return null;
            yield return null;
            Debug.Log($"Show test: board open {UiMenus.PlanOpen}, cursor {Cursor.lockState}, in reach {bench.LocalInReach}");
            yield return Shot("board-early");
            yield return new WaitForSeconds(2f);
            yield return Shot("board");
            board.SetOpen(false);

            Debug.Log($"Show test: start lock '{ShowDirector.StartLock}'");
            ShowDirector.SetupLockedReason = null;
            ShowDirector.PreShowLockedReason = null;
            ShowDirector.StartLockedReason = null;
            // SP-8: watch the first show from the crew table.
            player.TeleportTo(ShowArena.CrewSeat(1) + new Vector3(0f, 0.1f, -1f), 0f);
            yield return new WaitForSeconds(1f);
            CrewTable.SitLocal(1);
            yield return new WaitForSeconds(1.5f);
            Debug.Log($"Show test: seated {player.IsSeated} at the table {CrewTable.IsAtSeat(player.transform.position)}");
            yield return Shot("crew-table");

            var participant = ShowParticipant.Local;
            ShowDirector.Instance.HandleInteraction(participant, ShowInteraction.StartShow);
            for (var t = 0f; t < 70f && ShowDirector.Instance.InShow; t += 1.5f)
            {
                yield return new WaitForSeconds(1.5f);
                var d = ShowDirector.Instance;
                Debug.Log($"Show test: t {t} phase {d.Phase} act {d.ActSecond:0.0} hype {d.Hype:0.0} stefan {d.StefanPose}");
                yield return Shot($"{d.Phase}-{d.ActSecond:00.0}");
            }

            Debug.Log($"Show test: first show score {ShowDirector.LastResults?.Score}");

            // Day 1 has only Stefan: can a good Stefan-only paper succeed?
            player.StandUp(ShowPlanNetwork.Spot + new Vector3(0f, 0.1f, -1.2f), Quaternion.identity);
            yield return new WaitForSeconds(1.5f);
            bench.RequestClear();
            Place(bench, CrewId.Stefan, "tug", 0);
            Place(bench, CrewId.Stefan, "ladder", 8);
            Place(bench, CrewId.Stefan, "comb", 16);
            Place(bench, CrewId.Stefan, "pose", 19);
            for (var s = 22; s + 2 <= ShowPlanTuning.ShowSeconds; s += 2)
            {
                Place(bench, CrewId.Stefan, "bow", s);
            }

            ShowDirector.StartLockedReason = null;
            player.TeleportTo(ShowArena.RingCenter + new Vector3(0f, 0.1f, 5.2f), 180f); // in front of the benches, facing Stefan
            ShowDirector.Instance.HandleInteraction(participant, ShowInteraction.StartShow);
            while (ShowDirector.Instance.InShow && ShowDirector.Instance.Phase != ShowPhase.Results)
            {
                yield return new WaitForSeconds(2f);
                if (ShowDirector.Instance.Phase == ShowPhase.Act)
                {
                    yield return Shot($"stefan-{ShowDirector.Instance.ActSecond:00.0}");
                }
            }

            yield return new WaitForSeconds(1f);
            Debug.Log($"Show test: Stefan-only score {ShowDirector.LastResults?.Score} (success at {ShowDirector.Tuning.SuccessScore})");
            yield return Shot("stefan-only-results");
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

        // At the end of the frame, so the image is this frame as drawn (CaptureScreenshot saved it after the code that followed it).
        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var path = Path.Combine(m_Folder, $"{++m_Shot:00}-{name}.png");
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(path, image.EncodeToPNG());
            Destroy(image);
            Debug.Log($"Show test: shot {path}");
        }
    }
}
