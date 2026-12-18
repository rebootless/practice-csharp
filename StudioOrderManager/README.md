# SOM - Studio Order Manager

Desktop order manager for a creative studio.

![Version](https://img.shields.io/badge/Version-1.0.2.0-2F55E8?style=flat)
![.NET Framework](https://img.shields.io/badge/.NET_Framework-4.8-512BD4?style=flat&logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-7.3-239120?style=flat&logo=csharp&logoColor=white)
![WPF](https://img.shields.io/badge/UI-WPF%20%2F%20XAML-0078D4?style=flat&logo=windows&logoColor=white)
![Visual Studio](https://img.shields.io/badge/Visual_Studio-2019-5C2D91?style=flat&logo=visualstudio&logoColor=white)
![Windows](https://img.shields.io/badge/Windows-7%20%7C%208.1%20%7C%2010%20%7C%2011-0078D4?style=flat&logo=windows11&logoColor=white)

## Build (Visual Studio 2019)
1. Install the ".NET desktop development" workload (with the .NET Framework 4.8 targeting pack).
2. Open `StudioOrderManager.sln`, choose **Release**, Build -> Build Solution.
3. Result: `bin\Release\SOM.exe`. No installer, no extra DLLs: copy the single SOM.exe anywhere.
4. Windows 7 needs .NET Framework 4.8 installed (Win 10/11 already have it).

## Data
`%LocalAppData%\StudioOrderManager\data.json` + `attachments\` (copies of attached files). Settings -> "Open data folder".
