<img src="assets/Claudia.png" width="72" alt="Claudia icon">

# Claudia

Switch Claude Desktop on Windows between your Claude.ai account and a local Basalt model. Claudia shows the current profile and one button for the other destination.

[Download Claudia.exe](https://github.com/whos-json/claudia/raw/refs/heads/main/Claudia.exe) · [Setup and recovery](docs/SETUP.md) · [Build and test](CONTRIBUTING.md) · [Privacy](SECURITY.md)

| Local model | Online account |
| --- | --- |
| ![Local mode with a loaded example alias](docs/images/local.png) | ![Online account with sign-in detected](docs/images/online.png) |

These screenshots use example data rendered by the app. Claudia is an independent utility for an existing, unmanaged Windows installation. Updates to Claude Desktop can change the internal settings it uses.

## Get started

1. Install the Microsoft Store version of Claude Desktop on 64-bit Windows 11. Sign in normally once. Use an English interface for automatic exit.
2. Configure a local Basalt gateway in Claude Desktop. Follow the [setup guide](docs/SETUP.md) if you have not saved one yet.
3. Download the unsigned EXE or [build from source](CONTRIBUTING.md). Run it as the same Windows user who runs Claude Desktop.
4. Save your work, click **Switch to online account** or **Switch to local model**, then confirm. Running tasks can be interrupted.
5. If Desktop is in the tray, Claudia first restores its window. Claudia requests **File → Exit**, waits for Desktop to close, changes the saved profile, then relaunches and verifies the profile. If prompted, sign in inside Claude Desktop.

Claudia leaves Basalt running. It uses one Desktop profile at a time. For simultaneous chats, use the local profile in Desktop and [Claude.ai](https://claude.ai/) in a browser. Check the active profile before sending sensitive prompts.

## Pin to Start

Keep Claudia.exe in a permanent folder. Right-click it in Explorer and choose **Pin to Start**. If a previous pin still shows a generic icon, unpin it and pin the updated app again.

## Example Basalt alias

Claude Desktop filters model discovery by ID. In your existing Basalt model entry, set the alias to a Claude-style ID and keep the filename of the weights you actually have. For example, this entry serves NemoChonk locally.

```json
{
  "alias": "claude-sonnet-4-6",
  "model": "NemoChonk-Nano-95B-A7B-Uncensored-MXFP4.basalt"
}
```

Keep your other Basalt settings. Restart Basalt and use the same alias in Claude Desktop. The name is a routing label. The model remains NemoChonk. Anthropic documents [gateway discovery for Claude models](https://claude.com/docs/third-party/claude-desktop/gateway). Other models may have incomplete streaming, tool use or context support.

## What the status means

- **Local model** means the local Desktop profile is active. The green indicator requires a loaded model in Basalt’s model list. The first loaded alias may differ from the model selected in a particular chat.
- **Online account** means the cloud profile is active. Sign-in status comes from recent Desktop log events and can go stale. Claude Desktop is authoritative.
- **Next launch** means Desktop is closed. Claudia shows the saved preference.
- **Checking profile** means the running profile is ambiguous. Switching stays disabled while Claudia cannot identify the active profile.

See [verification notes](docs/TESTING.md) for coverage and known limitations.
