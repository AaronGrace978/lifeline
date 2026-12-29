"""Fast integrity checks on a clean checkout. No Unity installation required."""
import json
import re
from pathlib import Path

root = Path(__file__).resolve().parents[1]
assets = root / "Assets"
guids = {}
for path in assets.rglob("*"):
    if path.suffix == ".meta":
        assert path.with_suffix("").exists(), f"Orphan metadata at {path}"
        continue
    meta = Path(str(path) + ".meta")
    guid = re.search(r"^guid: ([0-9a-f]{32})$", meta.read_text(), re.M)[1]
    assert guid not in guids, f"Duplicate GUID on {path} and {guids[guid]}"
    guids[guid] = path
    if path.suffix == ".asmdef":
        json.loads(path.read_text())

packages = json.loads((root / "Packages/manifest.json").read_text())["dependencies"]
assert re.search(r"/XR#[a-f0-9]{40}$", packages["com.bytedance.pico.xr"])
settings = (root / "ProjectSettings/EditorBuildSettings.asset").read_text()
scene = assets / "Scenes/Dawn.unity"
assert "path: Assets/Scenes/Dawn.unity" in settings
assert "m_TagString: MainCamera" in scene.read_text()
# Script references for PXR_Manager, XROrigin, PXR_Loader, PXR_Settings and XR Management.
external = {
    "5a2a9c34df4095f47b9ca8f975175f5b",
    "fd9f82377aeb9704193bd866d119aaa5", "e0cb9aa70a22847b5925ee5f067c10a9",
    "563682312a45bbe4bbd8d243e5e14608", "1c52faa1787e89a4eaf8abdae2e6ae25",
    "d2dc886499c26824283350fa532d087d", "d236b7d11115f2143951f1e14045df39",
    "f4c3631f5e58749a59194e0cf6baf6d5",
}
refs = set()
for path in [scene, *assets.glob("XR/*.asset"), root / "ProjectSettings/EditorBuildSettings.asset"]:
    text = path.read_text()
    ids = re.findall(r"^--- !u!\d+ &(-?\d+)$", text, re.M)
    assert ids and len(ids) == len(set(ids)), f"Invalid object IDs in {path}"
    for local in re.findall(r"\{fileID: (-?\d+)\}", text):
        assert local == "0" or local in ids, f"Unresolved {local} in {path}"
    refs.update(re.findall(r"guid: ([a-f0-9]{32})", text))

assert refs - guids.keys() == external, "Missing or unexpected SDK script references"
assert {scene, assets / "Scripts/UI/DawnPanel.cs", *assets.glob("XR/*.asset")} <= {
    guids[g] for g in refs if g in guids
}
for name in "BunkA BunkB Heater Lab Relay Scrubber regolith Dust Sun".split():
    assert (assets / f"Resources/{name}.png").read_bytes().startswith(b"\x89PNG")
print(f"Checked {len(guids)} assets and folders, Dawn scene, artwork and XR settings.")
