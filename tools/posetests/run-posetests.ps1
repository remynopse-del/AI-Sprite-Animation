param(
    [string]$UnityEditorPath = "C:\Program Files\Unity\Hub\Editor\6000.6.0f1",
    [string]$DotNetCommand = "dotnet"
)

$ErrorActionPreference = "Stop"
$unityCore = Join-Path $UnityEditorPath "Editor\Data\Managed\UnityEngine\UnityEngine.CoreModule.dll"
if (-not (Test-Path $unityCore)) {
    throw "UnityEngine.CoreModule.dll was not found at '$unityCore'. Pass -UnityEditorPath with your Unity Editor installation folder."
}

$project = Join-Path $PSScriptRoot "posetests.csproj"
$raw = Join-Path $PSScriptRoot "fixtures\player_front_48.raw"
$joints = Join-Path $PSScriptRoot "fixtures\auto-joints.txt"
if (-not (Test-Path $raw)) { throw "Test sprite fixture is missing: $raw" }

& $DotNetCommand build $project --configuration Release "-p:UnityEngineCoreModulePath=$unityCore"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

& $DotNetCommand run --project $project --configuration Release --no-build -- $raw $joints
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
