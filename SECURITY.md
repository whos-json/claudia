# Privacy and security

Claudia reads the current Windows user’s Claude profile metadata, the applied gateway configuration, profile lock indicators and recent account-status events in the Desktop log. The gateway document may include secrets. Claudia uses its provider and URL fields and does not send credentials with probes.

The app checks the configured HTTP endpoint on 127.0.0.1 every few seconds with GET /v1/models. Redirects and proxies are disabled. It does not send prompts, collect analytics, install a service or automatically update. Claude Desktop and Basalt have their own network behavior.

Switching updates deploymentMode in the local third-party settings using a temporary file and File.Replace. The previous file is retained under %LOCALAPPDATA%\Claudia. Treat it as private. Profile detection is a convenience indicator, not a security boundary. Verify the destination in Desktop before sharing sensitive material.

Do not publish your Desktop configuration, logs, chat screenshots or API keys in issues. Report sensitive defects privately to the maintainer with the affected version and sanitized reproduction steps. Use GitHub private vulnerability reporting if enabled.
