# Contributing

Use a focused branch and commit Unity assets with their .meta files. Keep signing keys, credentials, Editor caches and builds out of Git.

Run these checks from the repository root with Python 3.10+, Bash and .NET 8.

```sh
python3 Tools/check_project.py
dotnet test Tools/CoreTests.csproj --configuration Release
Tools/check-unity-api.sh
```

The last command streams dependencies from Unity's public distribution endpoints and downloads the 4.15 GB Linux editor archive to a temporary directory. To reuse a local Linux Unity 2022.3.62f1 installation, set `UNITY_DATA` to the absolute path of its `Editor/Data` directory. The script compiles the managed game sources with desktop and Android symbols against UnityEngine, uGUI, Input System and Newtonsoft. It does not launch Unity, import the PICO package or build an APK.

Pull requests run the same checks. Add a deterministic replay or rejection test for simulation and copilot changes. Keep the simulation free of Unity dependencies and use the existing three validated commands.

For interaction changes, follow the [Editor and PICO smoke tests](SMOKE_TEST.md). Report versions, commit, results and any untested steps. Defer hand tracking until the controller flow works in the official emulator.
