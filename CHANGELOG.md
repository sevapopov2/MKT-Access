# Changelog

[По-русски](CHANGELOG.ru.md)

## Unreleased

- Offline launch now waits for Snowboy 1.0.2 to finish checking for updates, including when it cannot connect. This avoids a crash observed during the intro.

- Added an accessible keyboard and gamepad binding editor for both players with conflict warnings, backups and restore.
- Added JSON import and export for bindings without graphics settings.

- Added a [contributor guide](docs/CONTRIBUTING.md) and [controller profile guide](docs/controllers.md).
- Starting the launcher or speech test again brings the existing window to the foreground.
- Added a viewer for both players’ bindings that compares changes in controls.cfg.
- Added a DualSense profile, device change announcements and speech for repeated inputs through Prism.
- Added [PO translations](docs/localization.md). The launcher follows the Windows display language and falls back to English for missing translations.
- Added a launcher for Snowboy 1.0.2 with game launch buttons and access to the original settings window. Offline launch has been tested.
- Added a separate [Prism 0.18.4 speech test](docs/prism.md) (notes in Russian).
- Added a Windows x64 build script and [launcher accessibility findings](docs/launcher-accessibility.md) (in Russian).
- Added project descriptions in English and Russian and a [roadmap](docs/ROADMAP.md).
