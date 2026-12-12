# Contributing to MKT Access

[По-русски](CONTRIBUTING.ru.md)

## Build and test

Use Windows x64 with PowerShell and the .NET Framework 4.x compiler. From the repository root, run:

```powershell
.\build.ps1 -Test
.\bin\MKTAccess.exe
```

The first build downloads Prism from GitHub and checks its SHA-256. The tests generate temporary data. You can build, run tests and inspect the launcher without Snowboy or a gamepad. Starting the game requires the [desktop shortcut](../README.md#build-and-try-the-launcher).

Close the app before rebuilding or run `.\build.ps1 -OutputDir bin/check -Test`. Keep the resources and locales folders beside the executable. Close running copies before checking a different build because the launcher reuses the active window.

## Find the right file

- [Accessible lists](accessible-list.md) explains the focus events, component API and NVDA regression check.
- [Device support](controllers.md) covers WinMM button numbers and the shared JSON catalog. Player bindings stay in Snowboy's local `controls.cfg`.
- [Translations](localization.md) use Poedit and UTF-8 PO files.
- [src](../src) contains the launcher and single-instance logic. Controllers handles device input, Configuration reads bindings, Localization reads catalogs and Speech calls Prism.
- [Tests](../tests/BindingTests.cs) cover profiles, announcements, translations and bindings.

## Report an issue or submit a change

Open a [GitHub issue](https://github.com/sevapopov2/MKT-Access/issues/new) with steps, expected and actual behavior, Windows version, interface language and relevant screen reader or device details. Share only the relevant, redacted log lines.

For a pull request, fork the repository, create a branch from main, make a focused change and run the tests above. Push the branch to your fork and open a pull request against main. Describe what changed, how you tested it and any untested hardware. For interface changes, check keyboard focus, screen reader announcements and visible labels. Keep game files, local settings, backups and compiled binaries out of the commit.

## Licensing contributions

Submit contributions under [GPL-3.0-or-later](../LICENSE). Only include material you have permission to contribute. Private changes can stay private. If you distribute a modified build, give recipients access to its complete corresponding source under the applicable GPL version, including the changes and build scripts. You do not have to submit a pull request.
