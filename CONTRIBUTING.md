# Contributing

Branch from main and keep changes focused on the single Dawn scenario. Commit Unity assets with their .meta files. Keep credentials and generated build output out of Git.

Run `dotnet test Tools/CoreTests.csproj` with .NET 8 or use Unity Test Runner in Edit Mode. Add a deterministic replay or rejection test when changing simulation rules or plan validation. Keep Simulation and AI free of UnityEngine dependencies.

For interaction changes, follow the README controller smoke test. Report editor, emulator and SDK versions, results and any untested steps in the PR. Defer hand tracking until the controller flow works in the official emulator.
