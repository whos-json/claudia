# Verification and limitations

## Automated checks

Run `.\build.ps1 -Screenshots`. The fixture tests cover switching in both directions, preserving unrelated preferences, backup creation, refusing a failed exit guard, rollback on a launch exception, stale or malformed settings, loaded and offline responses, and rendering both UI states.

The tray regression tests check visible, hidden, already closed and persistently hidden windows. On Windows 11 with Desktop 19.46022.0, the tray-only local instance restored and exited automatically before the online instance launched. Desktop confirmed account sign-in. No manual exit was needed.

## Desktop acceptance checklist

1. Save work and confirm the starting profile in Desktop. Keep Basalt loaded.
2. Cancel one switch and verify the current profile stays active.
3. Switch to online. Verify the local instance exits before the online instance opens. Confirm the account in Desktop.
4. Switch to local. Confirm the cloud instance exits before Desktop relaunches. Check the gateway and model alias.
5. Confirm the local server remains up and each profile retains its own chats.
6. With an unavailable local model, verify that a switch from online is disabled.
7. Test minimize, restore and close. Closing Claudia should leave Desktop running.

## Observed results

On Windows 11 build 26300 with Claude Desktop 19.42549.0, a failed exit left the profile unchanged. The local-to-online test completed with manual File → Exit assistance and detected a signed-in cloud account. After the menu fix, the return to local completed automatically and the gateway reported the loaded alias. Subsequent visual changes were checked with the fixture renderer. The full checklist has not been run on other versions.

Claudia uses internal profile names and log messages that may change. It never force-kills Claude. A synchronous launcher error triggers rollback if Desktop is still closed. A launch timeout leaves the requested preference saved to avoid changing it under a starting process. See [recovery](SETUP.md#recovery).

The live Windows display exposed a transparent button repaint artifact that did not appear in fixture screenshots. The corrected build was inspected on the desktop at 125% scaling with separate minimize and close icons and a clean primary button.
