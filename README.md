# SpeedRave
 A Speedrun Mod for sewer rave

# Features
 * Trainer including Room Picker. press ``insert`` in game
 * Autosplitter. Start TCP Server in Livesplit
 * Inventory Overlay (icons are built in; put your own `cheese.png` / `fruit.png` in `BepInEx/CustomTextures` to replace them)
 * Modified Seed Generation Allowing For Set Seed Runs (Thanks To <a href="https://github.com/Som1Lse">Som1Lse</a>)
   
# Patches & Options
 * Pressing E and ESC will return the player back to the title screen (Enabled By Default)
 * Pressing Space in the main menu will start the game (Enabled By Default)
 * Remove Music (Disabled By Default)
 * Clear Save on New Game and Instant Restart (Enabled By Default)
 * Instant Restart Run (Default hotkey: ``F6``)

# Portable Keybinds
 * SpeedRave copies the keybinds from the Unity launcher's Input tab to ``<game folder>/SewerRaveWindows/Keybinds.txt``.
 * Edit, back up or share that file. After you change it or copy it in (even an older backup), launch the game once: SpeedRave loads it, and the new binds work from the next launch.
 * Changing binds in the launcher updates the file on the next launch.

# Installation
* Download [SpeedRave.zip](https://github.com/CodeNameMeteor/SpeedRave/releases).
* Download [BepInEx x64](https://github.com/BepInEx/BepInEx/releases/).
* Extract Bepinex in the game directory ``<game folder>/SewerRaveWindows``
* Start The Game once
* Extract SpeedRave.zip to ``<game folder>/SewerRaveWindows/BepInEx``
* To Edit the config go to ``<game folder>/SewerRaveWindows/BepInEx/config`` and edit ``SpeedRave.cfg``.

# Building From Source
1. Install [Visual Studio 2022 Community](https://visualstudio.microsoft.com/vs/community/) with the **.NET desktop development** workload (it includes .NET Framework 4.8).
2. Install BepInEx in the game as in **Installation** above, and start the game once so ``BepInEx/core`` exists.
3. Clone the repo: ``git clone https://github.com/CodeNameMeteor/SpeedRave.git``
4. The project reads the game's DLLs straight from your install, so you don't copy any files. If the game isn't in ``C:\Program Files (x86)\Steam\steamapps\common\Sewer Rave``, change ``GameDir`` near the top of ``Source/SpeedRave.csproj`` to your ``SewerRaveWindows`` folder.
5. Open ``Source/SpeedRave.sln``, pick **Release**, and run **Build > Build Solution**. Or from a Developer Command Prompt: ``msbuild Source\SpeedRave.sln /p:Configuration=Release``
6. Copy ``Source/bin/Release/SpeedRave.dll`` to ``<game folder>/SewerRaveWindows/BepInEx/plugins``.
7. The inventory overlay icons (``cheese.png``, ``fruit.png``) aren't in the repo. They go in ``BepInEx/CustomTextures``, so take them from a release zip if you need them.
