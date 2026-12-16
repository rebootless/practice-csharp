# SOM - Studio Order Manager

Version 1.0.1.0. Desktop order manager for a creative studio. C# / WPF, .NET Framework 4.8. Windows 7 SP1 - 11. UI languages: EN (default) / RU.

## Build (Visual Studio 2019)
1. Install the ".NET desktop development" workload (with the .NET Framework 4.8 targeting pack).
2. Open `StudioOrderManager.sln`, choose **Release**, Build -> Build Solution.
3. Result: `bin\Release\SOM.exe`. No installer, no extra DLLs: copy the single SOM.exe anywhere.
4. Windows 7 needs .NET Framework 4.8 installed (Win 10/11 already have it).

## Data
`%LocalAppData%\StudioOrderManager\data.json` + `attachments\` (copies of attached files).
Settings -> "Open data folder". No backups are made by the app.

## Notes
- Statuses and types are stored as codes, so switching language never changes your data.
- Payments are entered in the order card and appear automatically in Finance (prepayment / income). Profit is counted by payment date.
- Reminders are shown only inside the app (the "Notifications" button), nothing runs in the background.
