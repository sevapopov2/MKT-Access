# MKT-Access

[Читать по-русски](README.ru.md)

MKT-Access aims to make the Snowboy mod for Mortal Kombat Trilogy playable on Windows using a keyboard and a screen reader.

## Project status

The first Windows x64 prototype is available as source code. Offline launch and opening the original settings window were tested with Snowboy 1.0.2. Online play is untested. The original key editor and in-game menus still lack speech support.

## Build and try the launcher

1. Make sure your Windows desktop has a shortcut named `Mortal Kombat Trilogy (Snowboy).lnk`.
2. Run `./build.ps1` from PowerShell in the repository root. The script uses the .NET Framework 4.x compiler and downloads [Prism 0.18.4](https://github.com/ethindp/prism/releases/tag/v0.18.4) on first build. It checks the archive and DLL hashes.
3. Open `bin/MKTAccess.exe`. The prototype uses Russian labels. Press Enter on the first button («Оффлайн») to start offline play. Use Tab and Shift+Tab to move between controls.
4. To test speech without launching the game, choose the fourth button («Проверить речевой вывод Prism»). The test runs in a separate process.

The launcher targets button positions relative to the Snowboy window. A layout change may cause it to select the wrong command.

## Planned features

- Configure both players’ controls.
- Hear menu selections and character names.
- Check health and time on demand and locate the opponent using stereo cues.
- Navigate online play with a screen reader.

The game and the Snowboy mod must be obtained separately.
