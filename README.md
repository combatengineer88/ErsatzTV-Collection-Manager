# ErsatzTV Collection Manager
Windows WPF companion for ErsatzTV Legacy. Initial version 1.0.0.

Connect to your server, enter exact ErsatzTV library names (one per line), select the libraries to include, generate genre/decade or custom metadata collections, review the queries, and create selected collections. Existing collections are skipped by name, never modified or deleted. No database access.

API key, if required, is read from the password field and is not saved. Use HTTPS for non-loopback servers. Library discovery and title-level preview, channel/schedule creation and automatic updates are future work. Always verify query results in ErsatzTV before scheduling, particularly library filtering on older search indexes.

Build: dotnet publish src/Manager.csproj -c Release -r win-x64 --self-contained true
GitHub Actions builds a Windows installer and portable application. Version tags v1.0.0 etc. publish release assets.
