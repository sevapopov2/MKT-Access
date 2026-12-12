# Translating MKT Access with Poedit

[По-русски](localization.ru.md) · [Controller profiles](controllers.md)

1. Create a translation from [MKTAccess.pot](../locales/MKTAccess.pot) or update an existing PO file from that template.
2. Save the UTF-8 file under locales using a language code such as es.po or pt_BR.po. Rebuild the app or copy the file to the locales folder beside MKTAccess.exe and restart. No MO file is needed.
3. Translate msgstr and preserve msgctxt and the English msgid. Keep numbered placeholders such as {0} and {1}. You can reorder them. The reader handles singular entries with context. It skips fuzzy, obsolete and empty entries.
4. Check the result with the corresponding Windows display language. The launcher tries the regional language, its parent and then built-in English for each message. This setting does not change the game language or the screen reader voice.

The keyboard and gamepad contexts use {0} for the pressed key or button. The button context uses {0} for an unknown button number. Look for pad.cross to translate Cross. D-pad directions run clockwise from hat.0 (up) through hat.7. Add new English messages to the template and rebuild to embed it.
