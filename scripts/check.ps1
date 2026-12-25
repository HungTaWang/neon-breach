$ErrorActionPreference = 'Stop'

dotnet format NeonBreach.sln --verify-no-changes
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

dotnet build NeonBreach.sln -c Release
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

dotnet test NeonBreach.sln -c Release --no-build --verbosity normal
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
