# Dawn and Whiteout verification

Use the same commit for the Editor and emulator checks. These are instructions and expected results. A green managed API check does not establish that the project imports, renders, or accepts PICO input.

## Unity Editor

1. Install Git with Git LFS and Unity **2022.3.62f1** through Hub, including Android Build Support, SDK & NDK Tools and OpenJDK. Clone the branch. Keep `OPENAI_API_KEY` unset for the offline route.
2. Add the repository root to Hub. Wait for the package import. In Package Manager confirm PICO XR 6.3.2 from the pinned Git revision, Input System 1.11.2 and XR Plug-in Management 4.5.0. Accept an Input System restart if prompted. Check the Console for missing scripts, package failures or compiler errors.
3. Open `Assets/Scenes/Dawn.unity`. Check **Dawn > Tracking Space > Viewer**. The root should have DawnPanel, PXR_Manager and XR Origin. Viewer should be MainCamera with one listener and a center-eye pose driver.
4. Open **Window > General > Test Runner > EditMode** and run all Lifeline.Tests. Press Play in a 16:9 Game view. Confirm the initial dashboard shows six crew, 2400/6000 power, 300 oxygen, 300 heat and two cached cards. Try the walkthrough in the README with the mouse. Verify no committed time advances until Apply + Run.
5. Release a grab outside the board, over an occupied dock and on the original dock. Check the original location and forecast each time. Click plus on the starting Scrubber. It should report a full bus. Stage A, switch the relay back on and verify draw changes from four to five. Clear draft should restore eight.

## Official PICO Emulator

Use a supported Windows or macOS host with virtualization enabled. Refer to [PICO Emulator downloads](https://developer.picoxr.com/resources/#emulator), [CLI setup](https://developer.picoxr.com/document/pico-cli/quickstart-common/) and [command reference](https://developer.picoxr.com/document/pico-cli/command-reference/). Commands below use PICO CLI 1.0.1 syntax with Node.js 20+ and Git. Skip install/create for an existing emulator and substitute its name from `pico-cli emulator list`.

```sh
npm install -g @picoxr/pico-cli@1.0.1
pico-cli emulator setup
pico-cli emulator install
pico-cli emulator create --avd Lifeline
pico-cli emulator start --avd Lifeline
pico-cli emulator status
pico-cli device list --long
pico-cli emulator input mode controller_right
pico-cli emulator input status
```

Resolve prerequisite errors before creating the AVD. Keep only the target emulator connected for the unqualified device commands. Confirm the virtual device can run ARM64 APKs. Do not substitute a generic Android AVD.

1. In Unity select **File > Build Settings > Android > Switch Platform**. Wait for recompilation. Verify Dawn is enabled at index 0, Development Build is off and Build App Bundle is off.
2. Under **Project Settings > XR Plug-in Management > Android** check Initialize XR on Startup and **PICO** as the only provider. Use XR mode (Unity rendering) and Multiview in PICO settings. The SDK and loader are already referenced. Do not enable a second OpenXR loader.
3. Under **Player > Android** check identifier `com.lifeline.dawn`, Landscape Left, minimum API 29, automatic target API, IL2CPP, ARM64, Input System Package (New) and Vulkan followed by OpenGLES3. Resolve required PICO Project Validation errors. If signing is required, select a local keystore and alias in Publishing Settings. Never commit passwords, keys or local signing paths.
4. Build to `Builds/Lifeline.apk` and run these commands from the repository root.

```sh
pico-cli app install Builds/Lifeline.apk --replace
pico-cli app launch com.lifeline.dawn
```

5. Verify the emulator presents a spatial dashboard and tracking changes the viewpoint. Recenter with primary if needed. Confirm right-controller aim moves the reticle, trigger tap selects exactly once and trigger hold moves a ghost. Use the emulator's controller input overlay for its current host bindings. To exercise a normalized ray path via CLI, record the center coordinates of the source and destination from the current viewport as fractions from the top left. Put two or more points in `drag-path.json`, for example `[{"x":0.4,"y":0.55,"atMs":0},{"x":0.4,"y":0.35,"atMs":700}]`. Replace the example coordinates with the measured dock centers, then run `pico-cli emulator input drag ./drag-path.json --source controller --hand right`.
6. Follow the README walkthrough using the controller. Check each route moves the corresponding lead, invalid moves return to origin, the timeline forecasts update and controls lock in flight. In Whiteout check main-line loss, dust and emergency lights at 01:30, restored mains at 04:30, spatial warning sound and recovery on survival. Check the score stays visible until Retry or scenario change.
7. Compare the four unedited cached runs with the table. Repeat launch and the winning route with guest networking disabled. Record OS, emulator image, controller mode, package versions, APK commit and any missing audio, clipped panels or incorrect button edges. Hand tracking is out of scope.

| Scenario | Cached plan | Expected outcome | Decisive detail |
| --- | --- | --- | --- |
| Dawn | A | 6 alive, 100 | 480 power left |
| Dawn | B | 2 alive, 33 | Blackout at 343 s, first loss at 390 s |
| Whiteout | A | 6 alive, 100 | Heater on bypass at 2, BunkB idle |
| Whiteout | B | 4 alive, 66 | Both bunks powered, heater at 1 |

## Optional live provider

The Unity Editor and desktop builds read one process environment variable. Use an OpenAI project key with Chat Completions access to `gpt-4.1-mini`. Billing and network access apply only to opt-in live calls. Start Unity directly from a shell to avoid a running Hub retaining an older environment. Example for macOS Bash with the standard Hub path, from the repository root:

```bash
read -r -s -p "OpenAI project key " OPENAI_API_KEY
export OPENAI_API_KEY
"/Applications/Unity/Hub/Editor/2022.3.62f1/Unity.app/Contents/MacOS/Unity" -projectPath "$PWD"
unset OPENAI_API_KEY
```

On Windows launch the equivalent `Editor\Unity.exe` from a process with that variable supplied by a local secret manager. Keep keys out of scene assets, shell history, source control and Android builds. The request sends module state, scenario, resources and fixed instructions to `https://api.openai.com/v1/chat/completions` with `store: false`. No pose or controller input is sent.

Enter Play. A fresh opening, retry or scenario switch starts at most one request. Wait without editing to see **LIVE / OPENAI** only on an accepted pair. Check that selecting a cached plan while waiting preserves it. An unavailable provider, invalid output or a six-second timeout keeps **OFFLINE / CACHED**. Relaunch with the variable unset for judging. Automated provider tests use an in-memory HTTP handler and no paid calls.
