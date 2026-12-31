# Sailwind Woodcutting

![Sailwind Woodcutting Mod — promotional artwork](sailwind-woodcutting.jpg)

An experimental, unofficial BepInEx mod for Sailwind that lets players harvest firewood from trees and convert selected wooden cargo into firewood aboard their boats.

**Current release:** [v0.2.3 (experimental pre-release)](https://github.com/aladinkinach/Sailwind-Woodcutting-Mod/releases/tag/v0.2.3). Compilation and initial in-game checks passed; further tests are pending. Version 0.2.3 is based on the tested 0.2.2 source, with only the version and default regrowth interval changed. This public repository contains the mod source, documentation and verified DLL. No Sailwind game assemblies, assets, or personal saves are included.

## Features

- Axe-based cutting of eligible trees, including verified trees without physical colliders.
- 20 pieces of firewood per tree by default.
- Automatic distribution of tree-harvested firewood into eligible nearby crates, including partially filled crates; excess firewood remains on the ground.
- Native-style action hint and configurable protection of town areas based on NPC proximity.
- Persistent cut-tree state and an in-game regrowth timer.
- Discreet regrowth after the timer, with minimum player distance and an off-screen requirement (implemented; validation pending).
- Native axe interaction for purchased lumber and empty salt barrels, including at sea. Lumber produces 12 pieces and an empty salt barrel produces 3 by default. Logs are identified and enabled by the mod's runtime checks, with a provisional yield of 20; actual cutting is not yet confirmed. Navigation chip logs are excluded.

## Download and install

**[Download SailwindWoodcutting.dll (v0.2.3)](https://github.com/aladinkinach/Sailwind-Woodcutting-Mod/releases/download/v0.2.3/SailwindWoodcutting.dll)** or visit the [release page](https://github.com/aladinkinach/Sailwind-Woodcutting-Mod/releases/tag/v0.2.3) for release notes and source archives. This is the verified, owner-compiled experimental build.

1. Make sure BepInEx 5.x is installed in your Windows copy of Sailwind, as described in the requirements below.
2. Close the game and back up your save and configuration.
3. Place `SailwindWoodcutting.dll` in `BepInEx/plugins/SailwindWoodcutting/` (create the folder if needed). Keep only one copy of the mod DLL in the plugins tree.
4. Start the game and check the BepInEx log for `Loading [Sailwind Woodcutting 0.2.3]` and `Ready 0.2.3`.

No compilation is required when installing the release DLL.

## Requirements and building from source

- A legitimate Windows installation of Sailwind.
- BepInEx 5.x for the game's Mono/Unity runtime (5.4.23.5 was used in the development environment).
- **For building from source only:** the installed game's managed assemblies and the Windows .NET Framework C# compiler. The build script references these locally; the repository does not redistribute them.

1. Close Sailwind and back up your save and existing mod configuration.
2. Download or clone the repository into a new writable directory outside the game's plugins folder.
3. Run `build-and-install.cmd`. If prompted, enter the path to your Sailwind installation. The script performs a local compilation and downloads nothing.
4. After a successful compilation, select **Y** to install or **N** to keep the compiled DLL for manual installation.
5. Start Sailwind and confirm that the BepInEx log contains `Loading [Sailwind Woodcutting 0.2.3]` and `Ready 0.2.3`.

The script builds `build/SailwindWoodcutting.dll` and installs it into `BepInEx/plugins/SailwindWoodcutting/`. Keep only one copy of the mod DLL in the plugins tree. If compilation fails, the previous installed DLL is not replaced. See the English installation and testing guide, [INSTALL.txt](INSTALL.txt), and the current development notes below for later test results.

## Configuration

After running the mod, edit `BepInEx/config/local.aladin.sailwind.woodcutting.cfg` with the game closed. Existing user settings are preserved by 0.2.3.

| Section | Setting | Default | Meaning |
| --- | --- | ---: | --- |
| Woodcutting | WoodPerTree | 20 | Firewood pieces per tree |
| Woodcutting | RegrowHours | 168 | In-game hours (seven in-game days); use 1 for testing |
| Woodcutting | RegrowMinPlayerDistance | 200 | Minimum distance in metres for visible-tree regrowth; the tree must also be off-screen |
| Woodcutting | MinNpcDistance | 50 | Minimum distance in metres from an NPC when cutting trees; 0 disables the restriction |
| Woodcutting | CrateSearchRadius | 2 | Radius in metres for automatic crate filling |
| Woodcutting | ChopSeconds | 6.6 | Continuous axe-action time, in real seconds |
| Woodcutting | TreeTypes | tree_* | Allowed tree-name patterns |
| Woodcutting | EnableColliderlessTrees | true | Enable verified colliderless-tree targeting |
| Woodcutting | ShowChopHint | true | Show contextual cutting hint |
| Woodcutting | PersistentTrees | true | Save cut-tree state |
| CargoWoodcutting | WoodPerLumber | 12 | Provisional firewood yield |
| CargoWoodcutting | WoodPerLogs | 20 | Provisional firewood yield; cutting test pending |
| CargoWoodcutting | WoodPerEmptySaltBarrel | 3 | Firewood yield from an empty salt barrel |

The default is now seven in-game days (168 hours). Existing configuration files retain their previous values: if upgrading from the one-hour test configuration, close the game and set `RegrowHours = 168` manually. You can still set 1 for accelerated testing. The 50 m NPC distance and 200 m regrowth distance are unchanged. The internal ConfigRevision is not intended for manual editing.

## Test status and known issues

- Version 0.2.3: compilation, startup, active 168-hour interval, town restriction and a colliderless-tree cut yielding 20 firewood confirmed. Actual regrowth, remaining regression checks and earlier outstanding tests are pending.

- Version 0.2.1: all nine primary tests confirmed.
- Version 0.2.2: nine of fifteen primary tests confirmed, including compilation, lumber and empty salt barrel yields, full salt barrel protection, cutting cargo aboard a stationary and moving boat, firewood persistence, the town-protection message and no noticeable FPS reduction in the reported tests.
- Complementary tests confirmed use of cargo-derived firewood in a stove and disappearance of the original lumber after cutting.
- Remaining: all five discreet-regrowth checks, actual logs cutting, and a specific test for duplicate cargo/firewood after save and reload.
- Known issue under investigation: an axe may be released inside a tree trunk and become difficult to retrieve. No fix has been implemented yet.
- The mod has not been validated across every game version or mod combination; use a backup save for testing.

For detailed results and the full project history, see [TODO.md](TODO.md). See [CHANGELOG.md](CHANGELOG.md) for version highlights.

## Development and feedback

Use [GitHub Issues](https://github.com/aladinkinach/Sailwind-Woodcutting-Mod/issues) for reproducible bugs and suggestions. Community feedback and contributions are welcome. Include the mod version, Sailwind version, steps to reproduce, expected and actual behavior, and the relevant log lines. Remove personal information before sharing logs. Do not upload game assemblies or save files to this repository.

## License

The Sailwind Woodcutting mod (including the v0.2.3 build and its source code) is licensed under the [MIT License](LICENSE). Copyright (c) 2026 aladinkinach. The mod is unofficial and is not affiliated with the developers of Sailwind. The MIT License applies to the original mod code and associated documentation, not to Sailwind or third-party dependencies, which remain subject to their respective licenses.
