# Build and contribute

Use 64-bit Windows 11 with .NET Framework 4.8 and Windows PowerShell. No NuGet restore or administrator privileges are needed. Close the copy of Claudia.exe in the repository before rebuilding it.

```powershell
.\build.ps1 -Test
.\Claudia.exe
```

Use `-Screenshots` to run the tests and regenerate both screenshots from sample data. Tests write to .build and do not restart Desktop. The normal build produces a standalone unsigned executable in the repository root. Compiler timestamps can change the checksum across builds.

- src/Claudia.cs contains the UI, profile checks, model probe, switch workflow and backup handling.
- src/DesktopExit.cs uses Windows UI Automation to invoke the English Claude menu. Keep actions scoped to the Desktop process.
- src/Tests.cs is compiled only into the test runner.

Run the [acceptance checklist](docs/TESTING.md) after changes to switching logic. Include the Windows and Desktop versions, test results and sanitized screenshots with a pull request. Keep private configuration and logs out of Git.

## Windows icon

The build embeds assets/Claudia.ico in the EXE. Run `.\assets\render.ps1` to recreate the ten icon sizes and the PNG preview from RenderIcon.cs, then rebuild the app.
