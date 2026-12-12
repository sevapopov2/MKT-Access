# Controller profiles

[По-русски](controllers.ru.md) · [Contributing](../CONTRIBUTING.md)

[controller-profiles.json](../resources/controllers/controller-profiles.json) maps physical WinMM buttons to display labels for everyone using the same device model. Snowboy stores the actions each player assigns in `controls.cfg` in the game directory. MKT Access reads that private file for the binding viewer. Adding a profile leaves those assignments untouched.

## Identify and test a device

1. Open **Gamepad and keyboard test**, then press one physical button at a time. Choose **Read log** with Tab and Enter. The connection line includes a four-digit hexadecimal vendor ID (VID) and product ID (PID). Record both, including leading zeros.
2. Match each press to its button number in the log. An input number identifies the Windows slot. A button number identifies a control on that device. Check USB and Bluetooth separately if available.
3. For example, DualSense `054C:0CE6` reports Cross as button 2 in our WinMM profile. A modern Mortal Kombat guide can call the default Cross action 3. Use the WinMM number in JSON. Snowboy binding codes and combo notation are separate.

## Add a model

Copy the dualsense object under controllers and give the copy a unique key. Set name, manufacturer, vendorId and productId. Each VID/PID pair should appear once. In buttons, use quoted numbers from 1 to 32. Omit unknown positions. The D-pad uses separate hat directions.

The entry `"2": "cross"` selects the translation context `pad.cross`. Reuse existing identifiers where possible. Add any new contexts to the [English template](../locales/MKTAccess.pot) and update the [translations](localization.md). Unmapped buttons retain their numbers.

Run `.\build.ps1 -Test`, restart the rebuilt launcher and compare every spoken label with the physical button. Include connection type and tested controls in the pull request. Edit the source JSON because rebuilding overwrites its copy under bin.
