# Lawn Empire

Mobile lawn-restoration game for Android and iOS, built with Unity 6.3 LTS and URP. The game is portrait-only (9:16), English-first, offline-first, and designed for one-thumb play.

## Open or create the Unity project

This repository currently contains the project foundation only; Unity project settings and scenes have deliberately not been generated.

1. In Unity Hub, create a **Universal 3D** (not **Universal 3D sample**) Unity 6.3 LTS project in an empty temporary folder. This template installs and configures URP.
2. Close Unity, then copy the generated `Assets/`, `Packages/`, and `ProjectSettings/` folders into this repository. Merge `Assets/` without replacing `Assets/_Game`; retain the template's URP settings assets because project settings reference them.
3. Add this repository folder in Unity Hub and open it. In **Edit > Project Settings > Graphics**, verify that a URP asset is assigned; do not replace it. In **Player > Resolution and Presentation**, set Default Orientation to Portrait, and select a 9:16 Game view aspect.
4. Do not create Boot, MainMenu, or Prototype_Mowing in this setup step. Install only the packages approved in [Docs/TECHNICAL_PLAN.md](Docs/TECHNICAL_PLAN.md) when their implementation begins; package versions must be selected by Unity 6.3's Package Manager compatibility view.

## Build

### Android

1. Install Android Build Support, Android SDK & NDK Tools, and OpenJDK through Unity Hub.
2. In **File > Build Profiles**, select Android, switch platform, confirm portrait orientation, then build an APK for local testing or an AAB for Play delivery.

### iOS

1. On macOS, install Unity iOS Build Support and a supported Xcode version.
2. In **File > Build Profiles**, select iOS, switch platform, and build the Xcode project.
3. Open the generated Xcode project, set signing, then archive and distribute from Xcode.

Windows can prepare the iOS Xcode project but cannot sign, archive, or submit it.

## Source control

Before the first asset commit, initialize Git if necessary and run `git lfs install`. `.gitattributes` tracks binary source art, models, audio, video, and Unity packages through LFS. Unity-generated `Library`, build output, IDE files, and local settings are ignored by `.gitignore`.

## References

- [Game vision](Docs/GAME_VISION.md)
- [Technical plan](Docs/TECHNICAL_PLAN.md)
- [Architecture decisions](Docs/DECISIONS.md)
- [Test plan](Docs/TEST_PLAN.md)
- [Repository rules](AGENTS.md)
