#!/usr/bin/env bash
# Compile game code against real Unity managed APIs, without running the Editor.
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)
scratch=$(mktemp -d)
trap 'rm -rf "$scratch"' EXIT
cd "$scratch"
data=${UNITY_DATA:-"$scratch/Editor/Data"}
if [[ -z "${UNITY_DATA:-}" ]]; then
    version=$(awk '/m_EditorVersion:/ {print $2}' "$root/ProjectSettings/ProjectVersion.txt")
    [[ $version == 2022.3.62f1 ]]
    url=https://download.unity3d.com/download_unity/4af31df58517/LinuxEditorInstaller/Unity-2022.3.62f1.tar.xz
    curl -fsSL --retry 2 "$url" -o editor.tar.xz
    echo 'a91f970ef7dc8272af657bc3aeb5364a  editor.tar.xz' | md5sum -c -
    tar -xJf editor.tar.xz --wildcards '*/Data/Managed/UnityEngine/*.dll' \
        '*/Data/Resources/PackageManager/BuiltInPackages/com.unity.ugui/*'
fi
packages="$root/Packages/manifest.json"
for package in com.unity.inputsystem com.unity.nuget.newtonsoft-json; do
    version=$(python3 -c 'import sys,json; print(json.load(open(sys.argv[1]))["dependencies"][sys.argv[2]])' "$packages" "$package")
    mkdir "$package"
    curl -fsSL --retry 2 "https://packages.unity.com/$package/-/$package-$version.tgz" |
        tar xz -C "$package"
done

# Compile uGUI and the Input System as separate player libraries. No UnityEditor APIs
# are needed. Test both the desktop provider path and the offline Android path.
compile() {
    local name=$1 source=$2 symbols=$3 extra=$4
    mkdir "$name"
    cat > "$name/$name.csproj" <<XML
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.1</TargetFramework>
    <LangVersion>9.0</LangVersion>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <GenerateAssemblyInfo>false</GenerateAssemblyInfo>
    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
    <DefineConstants>$symbols</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <Reference Include="$data/Managed/UnityEngine/UnityEngine*.dll" />
    <Compile Include="$source/**/*.cs" />
    $extra
  </ItemGroup>
</Project>
XML
    dotnet build "$name/$name.csproj" --verbosity quiet
}
symbols="UNITY_STANDALONE_LINUX;UNITY_STANDALONE;ENABLE_INPUT_SYSTEM;UNITY_INPUT_SYSTEM_ENABLE_XR;HAS_SET_LOCAL_POSITION_AND_ROTATION"
for year in 2019 2020 2021 2022; do
    for minor in 1 2 3; do symbols+=";UNITY_${year}_${minor}_OR_NEWER"; done
done
compile UnityEngine.UI "$data/Resources/PackageManager/BuiltInPackages/com.unity.ugui/Runtime" "$symbols" ""
compile Unity.InputSystem "$scratch/com.unity.inputsystem/package/InputSystem" "$symbols" ""
refs='<Reference Include="../UnityEngine.UI/bin/Debug/netstandard2.1/UnityEngine.UI.dll" />
      <Reference Include="../Unity.InputSystem/bin/Debug/netstandard2.1/Unity.InputSystem.dll" />'
for platform in UNITY_STANDALONE UNITY_ANDROID; do
    json=../com.unity.nuget.newtonsoft-json/package/Runtime
    if [[ $platform == UNITY_ANDROID ]]; then json+=/AOT; fi
    compile "$platform" "$root/Assets/Scripts" "$platform" "$refs <Reference Include=\"$json/Newtonsoft.Json.dll\" />"
done
