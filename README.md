# DMS: Distributed Management System

DMS is a **Distributed Management System** for managing operations across multiple sites, branches or nodes from one application. It's designed to keep data, users and processes in sync across locations while each site keeps running on its own.

## Planned features

- **Multi-site management**: branches, locations and nodes in one place
- **Centralized dashboard**: one view of activity across all sites
- **Data synchronization**: keeps records consistent between sites
- **Users & roles**: per-site access control and permissions
- **Inventory & operations**: stock, transactions and workflows per location
- **Reporting**: consolidated and per-site reports

## Repository structure

| Path | Description |
|---|---|
| `Code/` | Application source: C# / WPF desktop app (`AsapErpClone.sln`, project in `src/AsapErpClone.Wpf`) |

## Tech stack

- C# / WPF desktop application (`net8.0-windows`)
- JSON file-based data storage (initial version)

> The application code started from the [AsapErpClone](https://github.com/mrhammad/AsapErpClone) WPF starter, which provides the navigation shell and module structure.

## Getting started

1. Install the [.NET 8 SDK](https://dotnet.microsoft.com/download) on Windows.
2. Clone the repository and open `Code/AsapErpClone.sln` in Visual Studio 2022, or run:

   ```bash
   dotnet run --project Code/src/AsapErpClone.Wpf
   ```
