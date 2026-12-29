#!/bin/sh
# Every check of the repository. Without the game's toolchain the mods are only type-checked against stubs.
set -e
cd "$(dirname "$0")"
node --test tests/ui/*.mjs
dotnet run --project tests/CoreTests
for mod in ZoneGlance DemandHeadroom PlotDresser StreetRow RampWorks SlopeWeather; do
  dotnet build "src/$mod" -c Release --nologo -v q -clp:ErrorsOnly
done
echo "all checks passed"
