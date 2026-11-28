# Bunny Trail

*Clear the Way. Find the Carrot.* — a cosy 2D logic puzzle for Android, built with Unity 6.3.

| | |
|---|---|
| Design | [docs/GDD.md](docs/GDD.md) |
| Production plan & progress | [docs/WORKFLOW.md](docs/WORKFLOW.md) |
| Puzzle rules | [docs/RULES.md](docs/RULES.md) |
| Release steps for the owner | [docs/RELEASE.md](docs/RELEASE.md) |
| Store texts & graphics | [store/](store/) |

## Layout

```
BunnyTrail/                 Unity 6.3 project (URP 2D)
  Assets/_Project/
    Scripts/Core/           pure C# puzzle engine: rules, pathfinding, solver, parser (no UnityEngine)
    Scripts/Runtime/        game: App, views, input, UI (code-built uGUI), services (save, economy, ads, IAP, audio)
    Scripts/Editor/         project setup, importers, level editor & validator, build script
    Tests/EditMode/         NUnit tests (core rules, undo, solver, save, economy, ad policy, every shipped level)
    Resources/Levels/       500 levels as text: 10 worlds x 50 (W1 Sunny Meadow … W10 Carrot Kingdom)
    Resources/Art|Audio/    generated sprites and sounds
art/                        Python generators for all art (papercraft.py, gen_*.py) and audio (gen_audio.py)
tools/                      LevelTool (dotnet: validate/solve/generate/batch levels), level install script, Unity batch scripts
store/                      listing text, privacy policy, data-safety answers, icon, feature graphic, screenshots
```

## Common commands (PowerShell)

Run all tests headless:
```powershell
& "D:\Unity\6000.3.29f1\Editor\Unity.exe" -batchmode -projectPath D:\BunnyTrail\BunnyTrail -runTests -testPlatform EditMode -testResults D:\BunnyTrail\tools\out\test-results.xml
```

Validate every level and write optimal / par:
```powershell
dotnet D:\BunnyTrail\tools\LevelTool\bin\Release\net9.0\LevelTool.dll validate D:\BunnyTrail\BunnyTrail\Assets\_Project\Resources\Levels --write
```

Build a test APK for your phone:
```powershell
& "D:\Unity\6000.3.29f1\Editor\Unity.exe" -batchmode -quit -projectPath D:\BunnyTrail\BunnyTrail -buildTarget Android -executeMethod BunnyTrail.EditorTools.BuildScript.BuildAndroidApk -logFile D:\BunnyTrail\Builds\apk.log
```

Regenerate art / audio:
```powershell
python D:\BunnyTrail\art\gen_board.py; python D:\BunnyTrail\art\gen_rabbit.py; python D:\BunnyTrail\art\gen_ui.py; python D:\BunnyTrail\art\gen_audio.py
```

In the Unity Editor: menu **Bunny Trail → Level Editor / Validate All Levels / Build**.
