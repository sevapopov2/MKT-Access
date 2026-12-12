# Accessible lists in Windows Forms

[По-русски](accessible-list.ru.md)

[AccessibleList](../src/Accessibility/AccessibleList.cs) supports a single selection in a short list with a fixed row count. The [binding viewer](../src/Configuration/Bindings.cs) shows how to use it. Screen readers receive accessibility information through Windows Forms. Prism does not speak these rows.

## Why this control exists

With NVDA 2026.3.2, tabbing into a ListBox, a ListView or a ListBox using the system accessibility handler caused the selected row to be spoken twice. Arrow navigation announced each row once. Only ListView announced the position. On entry, the event log showed Focus on the list (child ID 0), then Focus on the row (child ID 1 for the first row).

A custom read-only text control eliminated the repeat but gave users little indication that they could select rows with the arrows. Restoring the list role and relying on the container focus event alone left the selected row silent until the user moved to a different row.

In the tested implementation, the list keeps keyboard focus and each row has a distinct ListItem object. GetSelected returns the selected row even after focus leaves. GetFocused returns it only while the list has focus. OnGotFocus explicitly reports focus on the current row. Moving to a different row sends Focus and Selection. AccessibilityNotifyClients takes a zero-based index.

The log still shows two focus events on entry while the row is announced once. Event counts alone cannot predict speech. The internal cause of the original repetition in NVDA remains unknown. Other screen readers have yet to be tested.

## Using the control

Pass a localized name and a positive row count to the constructor. Call SetItems with exactly that many labels before the first focus. The control sizes its height to the font and row count.

Keep row order stable across updates. SetItems replaces labels while preserving row objects and selection by index. SelectedIndex starts at −1 and becomes zero-based once populated. Use SelectIndex to move programmatically. Omit the position from labels. The control adds it to each accessible name using the bindingPosition translation.

## NVDA regression check

1. Follow the [build instructions](CONTRIBUTING.md). Open the binding viewer and press Tab to enter the list. With the first slot empty, expect the UP action, key 1, its unassigned state and position 1 of 12 once.
2. Move down to the third row. Press Tab, then Shift+Tab. Expect the third row once immediately on return. Repeat in the opposite direction.
3. Try Home and End. Change player or slot and return to the list. The position should persist. Left and Right should leave focus and selection unchanged in this dialog. The viewer owns that keyboard policy.
4. For missing or repeated speech, record the screen reader version, entry direction and exact speech. [Automated tests](../tests/BindingTests.cs) check object properties and navigation. Verify speech by listening.
