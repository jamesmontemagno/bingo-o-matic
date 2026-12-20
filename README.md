# Bingo-o-matic

A modern, interactive bingo game web application built with [Blazor WebAssembly](https://dotnet.microsoft.com/apps/aspnet/web-apps/blazor). Create custom bingo games or play with standard bingo rules.

<img width="1359" height="743" alt="image" src="https://github.com/user-attachments/assets/05309c15-7c70-4cc5-b7e4-96cbb958b6db" />


## Features

- **Standard Bingo:** Classic bingo gameplay, easy to start and play with B-I-N-G-O columns
- **Custom Bingo:** Create unique bingo games with custom card content and play with your own sets
- **Create & Organize Sets:** Group bingo cards into sets for events, classrooms, or themes
- **Portable Custom Sets:** Export and import one versioned JSON set at a time, with an import preview and duplicate-safe behavior
- **Create & Print Custom Bingo Cards:** Generate printable cards tailored to your specific needs
- **Custom Theming & Fun Animations:** Personalize with color themes and enjoy playful, engaging animations
- **Offline Mode with PWA:** Play anywhere, even offline, thanks to Progressive Web App support
- **No Ads & Completely Free:** 100% free experience—no ads, no tracking

## Technology Used

- **[Blazor WebAssembly](https://dotnet.microsoft.com/apps/aspnet/web-apps/blazor)** — Modern .NET web UI framework
- **.NET 11**
- **[C#](https://learn.microsoft.com/dotnet/csharp/)**
- Developed with **[Visual Studio Code](https://code.visualstudio.com/)** for a streamlined developer experience
- Powered by **[GitHub Copilot](https://github.com/features/copilot)** for AI-assisted code completion

## Play Now

🎮 **[Play Bingo-o-matic online](https://www.bingo-o-matic.com)**

## Support This Project

If you enjoy using Bingo-o-matic, consider supporting the development:

☕ **[Buy me a coffee](https://buymeacoffee.com/jamesmontemagno)**

Your support helps maintain this project and develop new features!

## Custom set backup and transfer

From **Manage Bingo Sets**, export a set to a versioned `.bingo-set.json` file. Import validates the file and shows a preview before adding it. If a set with the same name already exists, choose another name to import a copy; existing sets are never overwritten. The file contains the set name and items, not saved games or app settings.

Portable files use `format: "bingo-o-matic-set"` and `version: 1`, with one set name and its item list. The set's local ID is not included; importing creates a new set.

Validate changes with:

```sh
dotnet test BingoApp.sln --configuration Release
dotnet publish BingoApp/BingoApp.csproj --configuration Release --output publish
```

For import/export and printing checks, test a round trip, malformed or unsupported files, a duplicate-name import, and PDF printing. See the [GitHub Pages release and migration guide](docs/github-pages-migration.md) for staging, domain preservation, offline/PWA verification, and rollback.
