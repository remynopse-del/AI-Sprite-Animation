# Pose test harness

The pose harness compiles the package's pure-math rig and pose layers against the Unity 6 `UnityEngine.CoreModule.dll`. It does not launch the Unity Editor.

## Windows

Requirements:
- .NET 8 SDK
- Unity 6000.6 installed (the default path is `C:\Program Files\Unity\Hub\Editor\6000.6.0f1`)

From PowerShell:

```powershell
cd tools/posetests
.\run-posetests.ps1
```

If Unity is installed elsewhere:

```powershell
.\run-posetests.ps1 -UnityEditorPath "D:\Unity\Hub\Editor\6000.6.0f1"
```

The script uses the included `fixtures/player_front_48.raw` sprite and an intentionally empty joints file, so `RigAutoBuilder` creates the test rig.

The harness includes the Sprite Pose Agent schema 0.1 import checks. A passing command-line run verifies the pure-math parser/mapper/provider tests only; it does not prove the Unity Editor import button, visual preview, or AnimationClip build works. Those still require a manual check in the Unity Editor with a real sprite.
