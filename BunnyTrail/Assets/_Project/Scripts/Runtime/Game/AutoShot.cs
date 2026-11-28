using System;
using System.Collections;
using System.IO;
using BunnyTrail.Core;
using UnityEngine;

namespace BunnyTrail
{
    /// <summary>
    /// Automated visual QA: launched with "-autoshot <dir> [-autolevel N]" it walks through the game,
    /// solving a level with the solver and saving screenshots. Used for store screenshots and checks.
    /// </summary>
    public sealed class AutoShot : MonoBehaviour
    {
        public static bool Requested => Arg("-autoshot") != null;

        static string Arg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return null;
        }

        string _dir;
        int _n;

        IEnumerator Start()
        {
            _dir = Arg("-autoshot");
            Directory.CreateDirectory(_dir);
            FakeAdService.AutoComplete = true;
            var A = App.I;
            string levels = Arg("-autolevels") ?? "1";
            yield return new WaitForSeconds(2.5f);
            yield return Shot("menu");
            if (Arg("-autoreset") != null) { A.Save.ResetAll(); }
            A.GoToWorlds();
            yield return new WaitForSeconds(1.2f);
            yield return Shot("worlds");
            A.GoToLevelSelect(A.Progress.Worlds[0]);
            yield return new WaitForSeconds(1.2f);
            yield return Shot("levelselect");

            foreach (var part in levels.Split(','))
            {
                int idx = int.Parse(part) - 1;
                if (idx < 0 || idx >= A.Progress.All.Count) continue;
                var e = A.Progress.All[idx];
                A.PlayLevel(e);
                yield return new WaitForSeconds(1.6f);
                yield return Shot("L" + e.Id + "_start");
                var res = Solver.Solve(A.Game.Session.State.Clone());
                int step = 0;
                foreach (var act in res.Solution)
                {
                    if (step == 0 && act.Kind == ActionKind.Move)
                    {
                        // show selection arrows once
                        A.Game.Board.ShowSelection(act.Obj, new System.Collections.Generic.List<Dir> { act.Dir }, false);
                        yield return new WaitForSeconds(0.4f);
                        yield return Shot("L" + e.Id + "_select");
                    }
                    A.Game.Perform(act);
                    while (A.Game.Busy) yield return null;
                    yield return new WaitForSeconds(0.2f);
                    step++;
                }
                yield return Shot("L" + e.Id + "_solved");
                A.Game.Go();
                yield return new WaitForSeconds(1.0f);
                yield return Shot("L" + e.Id + "_hop");
                while (!A.UI.HasPopup) yield return null;
                yield return new WaitForSeconds(1.8f);
                yield return Shot("L" + e.Id + "_victory");
                A.UI.CloseAllPopups();
                yield return new WaitForSeconds(0.5f);
            }
            if (Arg("-autoextra") != null)
            {
                A.GoToMenu();
                yield return new WaitForSeconds(1f);
                A.UI.Show<CollectionScreen>();
                yield return new WaitForSeconds(1f);
                yield return Shot("closet");
                A.UI.Popup<StorePopup>("Shop", new Vector2(920, 1700));
                yield return new WaitForSeconds(0.8f);
                yield return Shot("shop");
                A.UI.CloseAllPopups();
                A.UI.Popup<SettingsPopup>("Settings", new Vector2(880, 1240));
                yield return new WaitForSeconds(0.8f);
                yield return Shot("settings");
                A.UI.CloseAllPopups();
                MainMenuScreen.OpenCalendar();
                yield return new WaitForSeconds(0.9f);
                yield return Shot("calendar");
                A.UI.CloseAllPopups();
                yield return new WaitForSeconds(0.4f);
                MainMenuScreen.OpenWheel();
                yield return new WaitForSeconds(0.9f);
                yield return Shot("wheel");
                A.UI.CloseAllPopups();
                yield return new WaitForSeconds(0.4f);
                A.Rewards.AddCarrots(80);
                MainMenuScreen.OpenPass();
                yield return new WaitForSeconds(0.9f);
                yield return Shot("pass");
                A.UI.CloseAllPopups();
                yield return new WaitForSeconds(0.4f);
                A.Save.Data.chestProgress = Rewards.ChestEvery;
                A.UI.Popup<ChestPopup>("Bonus Chest!", new Vector2(880, 1000));
                yield return new WaitForSeconds(0.9f);
                yield return Shot("chest");
                A.UI.CloseAllPopups();
                A.GoToMenu();
                yield return new WaitForSeconds(1.2f);
                yield return Shot("menu_after");
            }
            Application.Quit();
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var path = Path.Combine(_dir, (++_n).ToString("00") + "_" + name + ".png");
            int super = int.TryParse(Arg("-autosuper") ?? "1", out var sv) ? sv : 1;
            ScreenCapture.CaptureScreenshot(path, super);
            yield return null;
            Debug.Log("[BT] shot " + path);
        }
    }
}
