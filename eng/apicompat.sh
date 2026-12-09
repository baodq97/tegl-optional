#!/usr/bin/env bash
# Checks the public API of Tegl.Optional against Optional 4.0.0, the last stable upstream release.
#
# The package and namespaces were renamed, so a throwaway copy is built with the original names
# (namespace Optional, assembly Optional.dll) and compared with ApiCompat. Accepted breaking changes
# are listed in eng/ApiCompat.v4.suppressions.xml and documented in docs/MIGRATION.md; any other
# break fails this script.
#
# Usage: eng/apicompat.sh [--update-suppressions]
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
baseline_url="https://api.nuget.org/v3-flatcontainer/optional/4.0.0/optional.4.0.0.nupkg"
baseline_sha256="dee2d85b0115a8e16f9d40dfa25397363e25464fd734cb52b12d5caebe41923e"

# Suppression entries record the left/right paths, so they must be stable relative paths.
work="$root/artifacts/apicompat"
rm -rf "$work"
mkdir -p "$work/left" "$work/right"

curl -fsSL "$baseline_url" -o "$work/optional.4.0.0.nupkg"
echo "$baseline_sha256  $work/optional.4.0.0.nupkg" | sha256sum --check --quiet
unzip -q -j "$work/optional.4.0.0.nupkg" lib/netstandard2.0/Optional.dll -d "$work/left"

cp -R "$root/src/Tegl.Optional" "$work/src"
rm -rf "$work/src/bin" "$work/src/obj"
find "$work/src" -name '*.cs' -exec sed -i 's/Tegl\.Optional/Optional/g' {} +
dotnet build "$work/src/Tegl.Optional.csproj" -c Release -o "$work/build" \
  -p:AssemblyName=Optional -p:RunAnalyzers=false -p:TreatWarningsAsErrors=false -p:RestoreLockedMode=false \
  -v quiet -nologo
cp "$work/build/Optional.dll" "$work/right/"

# Both sides resolve framework references against the current .NET runtime.
runtime="$(dotnet --list-runtimes | awk '/^Microsoft.NETCore.App 11\./ { dir = substr($3, 2, length($3) - 2) "/" $2 } END { print dir }')"

args=(-l left/Optional.dll -r right/Optional.dll --lref "$runtime" --rref "$runtime"
      --suppression-file "$root/eng/ApiCompat.v4.suppressions.xml")
if [[ "${1:-}" == "--update-suppressions" ]]; then
  args+=(--generate-suppression-file --suppression-output-file "$root/eng/ApiCompat.v4.suppressions.xml")
fi

cd "$work"
dotnet tool run apicompat "${args[@]}"
echo "ApiCompat against Optional 4.0.0: no unexpected breaking changes."
