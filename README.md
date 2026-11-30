# ErsatzTV Collection Manager
Windows WPF companion for ErsatzTV Legacy. Version 1.0.0.

Connect, enter exact library names, select libraries, generate genre/decade or metadata proposals, review queries and create selected native Smart Collections. Existing names are skipped; no database access or deletions. Before creating, existing collection definitions are exported to LocalAppData as a JSON backup.

API key is optional and never persisted. HTTPS required for non-loopback servers. Library discovery, title previews, channels, schedules and automatic updates are not implemented yet. Verify actual search results in ErsatzTV before scheduling, especially library filters on older search indexes.

Build: dotnet publish src/Manager.csproj -c Release -r win-x64 --self-contained true
GitHub Actions produces installer and portable ZIP. Version tags publish release assets.
