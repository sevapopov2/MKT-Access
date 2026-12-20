# MKT-Access

[Читать по-русски](README.ru.md)

MKT-Access aims to make the Snowboy mod for Mortal Kombat Trilogy playable on Windows using a keyboard and a screen reader.

## Project status

The first Windows x64 prototype is available as source code. Offline launch and opening the original settings window were tested with Snowboy 1.0.2. Online play is untested. MKT-Access announces the main menu and the first player's fighter selection in Snowboy 1.0.2 HD. On fighter selection, only the fighter name is spoken automatically. Press Create on DualSense to hear the arena. Arena announcements require English OCR in Windows. Unrecognized captions are skipped.

## Build and try the launcher

1. Make sure your Windows desktop has a shortcut named `Mortal Kombat Trilogy (Snowboy).lnk`.
2. Run `./build.ps1` from PowerShell in the repository root. Building requires the Windows 10 or 11 SDK for Windows.winmd. The script uses the .NET Framework 4.x compiler and downloads [Prism 0.18.4](https://github.com/ethindp/prism/releases/tag/v0.18.4) on first build. It checks the archive and DLL hashes.
3. Open `bin/MKTAccess.exe`. The launcher follows the Windows display language and falls back to English. Press Enter on the first button (Offline) to start offline play. Use Tab and Shift+Tab to move between controls.
4. To test speech without launching the game, choose the fourth button (Test Prism speech output). The test runs in a separate process.

The launcher targets button positions relative to the Snowboy window. A layout change may cause it to select the wrong command.

[Roadmap](docs/ROADMAP.md) · [Changelog](CHANGELOG.md)

## Planned features

- Configure both players’ controls.
- Hear menu selections and character names.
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
