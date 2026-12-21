# Setup and recovery

## Configure Claude Desktop

Use the top-left application menu. If Developer is missing, select **Help → Troubleshooting → Enable Developer Mode**. Open **Developer → Configure Third-Party Inference**. In an existing third-party session you can also open **Setup** from the account menu. See [Anthropic’s configuration guide](https://claude.com/docs/third-party/claude-desktop/in-app-configuration).

| Setting | Example |
| --- | --- |
| Provider | Gateway |
| Credential | Static API key |
| Gateway base URL | `http://127.0.0.1:8080` |
| Key | Use your gateway key. A placeholder such as `x` works only when local authentication is disabled. |
| Auth scheme | Bearer |
| Model ID | `claude-sonnet-4-6` |

Use a loopback-only HTTP server. Omit the trailing API path. Claudia expects an applied gateway profile, a saved deployment mode and a Basalt-compatible model list that can be read without credentials. Authenticated inference and model discovery can have different requirements.

Set the [Basalt alias](../README.md#example-basalt-alias), then test discovery in PowerShell.

```powershell
(Invoke-RestMethod http://127.0.0.1:8080/v1/models).data |
    Select-Object id, @{Name='State'; Expression={$_.status.value}}
```

Look for the alias with state `loaded`. In Desktop click **Test connection**, then **Apply Changes** and restart. Try a short chat before relying on tools.

## Troubleshooting

| Symptom | Action |
| --- | --- |
| Discovery reports zero models | Check spelling and case, restart Basalt after editing its alias, and compare the model list with Desktop’s model ID. |
| Profile unavailable | Apply the gateway in Desktop first. Check the loopback URL and the Store installation. Claudia does not create initial credentials or override managed policy. |
| Local model unavailable | Load the model, check the command above and verify the configured port. Claudia requires Basalt’s loaded status. |
| Claude stays open | Claudia restores a tray-only window automatically. If a confirmation or non-English menu blocks shutdown, finish the prompt or choose **File → Exit** in Claude. Claudia waits up to 10 seconds for the window and up to 20 seconds after the exit attempt. |
| Checking profile persists | Quit Desktop completely and reopen. Claudia blocks switching when the profile locks disagree. Never delete a live lock file. |
| Startup unconfirmed | Open Desktop manually and verify the selected account. A slow launch can exceed the 20-second check. The new preference may already be saved. |
| Sign-in unconfirmed | Inspect the account menu in Desktop. Complete sign-in there if requested. |

## Recovery

The in-app fallback is to sign out of Claude Desktop and choose Claude.ai or the saved gateway on the welcome screen. If a preference write needs to be undone, fully exit Claude and Claudia. Make a separate copy of the current settings. Compare `%LOCALAPPDATA%\Claudia\previous.json` with `%LOCALAPPDATA%\Claude-3p\claude_desktop_config.json`. Restore only the previous `deploymentMode` value if appropriate. Keep both files private. The backup rotates on replacement.

Deleting Claudia.exe removes the utility. It leaves Desktop’s last selected profile and the backup in place.
