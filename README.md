# MKT-Access

[Читать по-русски](README.ru.md)

MKT-Access aims to make the Snowboy mod for Mortal Kombat Trilogy playable on Windows using a keyboard and a screen reader.

## Project status

In OPTIONS, MKT-Access reads the settings and values in GAME KONFIGURE and SOUND AND MUSIC using the labels shown in the game. On DualSense, press Cross to adjust a value, then use D-pad left and right. Up and down move between rows. Pressing past either end repeats the boundary item.

In SOUND KONFIGURE, percentages estimate the visible slider fill. In Snowboy 1.0.10 music can keep playing at MUSIC VOLUME 0%. During testing, the CDDAVolume setting in winmw.ini affected music during tower selection and fights. MKT-Access leaves this file unchanged.

KONTROL KONFIGURE briefly displays USE OPTIONS MENU. To remap controls, use the binding editor in MKT-Access.

The first Windows x64 prototype is available as source code. Offline launch and opening the original settings window were tested with Snowboy 1.0.2. Online play is untested. MKT-Access announces the main menu, first-player fighter selection, towers, pause menu and quit confirmation in Snowboy HD. On fighter selection, only the fighter name is spoken automatically. Press Create on DualSense to hear the arena. Arena announcements require English OCR in Windows. If recognition fails, the launcher reports that the arena is unknown.

## Build and try the launcher

1. MKT-Access looks for `mktrilw_snowboy.exe` at the saved path, beside the launcher, then in `C:\GOG Games\Mortal Kombat Trilogy`. If prompted, select the executable once. No desktop shortcut is required.
2. Run `./build.ps1` from PowerShell in the repository root. Install the Windows 10 or 11 SDK before building to enable OCR for arenas and updates. The script uses the .NET Framework 4.x compiler and downloads [Prism 0.18.4](https://github.com/ethindp/prism/releases/tag/v0.18.4) on first build. It checks the archive and DLL hashes.
3. Open `bin/MKTAccess.exe`. The launcher follows the Windows display language and falls back to English. Press Enter on the first button (Offline) to start offline play. Use Tab and Shift+Tab to move between controls.
4. To test speech without launching the game, choose the fourth button (Test Prism speech output). The test runs in a separate process.

The launcher targets button positions relative to the Snowboy window. A layout change may cause it to select the wrong command.

[Roadmap](docs/ROADMAP.md) · [Changelog](CHANGELOG.md)

## Planned features

- Check health and time on demand and locate the opponent using stereo cues.
- Navigate online play with a screen reader.

The game and the Snowboy mod must be obtained separately.

## Contributing

See [Contributing](docs/CONTRIBUTING.md) for the project layout, tests and pull requests. To add a device, edit the [shared controller profiles](resources/controllers/controller-profiles.json). Personal bindings stay in Snowboy's local controls.cfg. See the [controller guide](docs/controllers.md) and [Poedit guide](docs/localization.md).

## License

Copyright © 2026 Vsevolod Popov. MKT Access is licensed under the [GNU General Public License](LICENSE), either version 3 or, at your option, any later version published by the Free Software Foundation (`GPL-3.0-or-later`). It comes without warranty.

Prism is a separate dependency under [MPL 2.0](https://github.com/ethindp/prism/blob/v0.18.4/LICENSE). Third-party components retain their own licenses. This license does not grant rights to Mortal Kombat Trilogy or the Snowboy mod.

## Controls

In Edit bindings, select a player and press Tab. Use Up and Down to select an action and Left and Right to select one of three buttons. Click the button or press Enter, then press a keyboard key, a gamepad button or a cardinal direction on the D-pad. Escape cancels capture. The Clear binding button appears only for assigned slots. Press Delete or Tab to the Clear binding button and activate it. Focus returns to the cleared slot. Ctrl+S saves and backs up the previous file beside the original.

Choose More → Export bindings to save both players’ current bindings to `bindings.json`. To transfer them, choose Import bindings, open the file and press Ctrl+S. Graphics settings stay unchanged.

To restore bindings, choose More → Restore from backup, open a backup and review the bindings. Press Ctrl+S to save them. Graphics settings stay unchanged.

## Game updates

Choose “Check for game updates” to read the native launcher's current result. Restart Snowboy for a fresh check if needed. The update prompt also appears when opening the game or settings.

Read the visible notes with the arrow keys. Tab to offline play, settings, installation or cancel. Escape closes the MKT-Access dialog. Installation requires a second confirmation that defaults to No. Snowboy handles the download and installation.

Text recognition requires Windows SDK 10 or 11 at build time and Windows OCR for the Snowboy language at runtime. Recognition may contain errors. The dialog buttons remain available without OCR.

With English Windows OCR installed, MKT-Access also checks known fighter names against English recognition of the same image region. If the text seems inaccurate, press Tab after the notes field. “Read alternate OCR result” appears when another scale produces different text. Press Space to read it from the beginning. Repeat Tab and Space to return to the main text. Both results may contain errors. Recognition runs locally. Switching versions of the text does not start installation.

Choose “Test progress announcements without installing” to try simulated data. Press F1 to repeat the status. Progress tones depend on screen reader settings. MKT-Access reads Snowboy messages using Windows OCR. When only the percentage and package size are available, downloaded and remaining amounts are estimates. Short installation steps may occur between checks. After Snowboy restarts, the launcher checks the current version against the expected version. If there is insufficient information, the status remains unknown. Closing the monitor does not cancel the update.

The monitor aims to sample every 100 ms. If the download text has no percentage, the monitor checks for a moving fill edge in a nearby horizontal bar. When the percentage is unknown, F1 reports the package size if available. A full bar alone never confirms installation.
