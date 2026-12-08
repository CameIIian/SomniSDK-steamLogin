param([string]$UnityData = 'C:/Program Files/Unity/Hub/Editor/6000.3.28f1/Editor/Data')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$workspace = Split-Path $root
$build = Join-Path $root 'build'
New-Item -ItemType Directory -Force $build | Out-Null
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
$env:DOTNET_CLI_HOME = Join-Path $build '.dotnet'
$csc = Join-Path $UnityData 'DotNetSdkRoslyn/csc.dll'
$framework = Join-Path $UnityData 'MonoBleedingEdge/lib/mono/4.8-api'
$frameworkReferences = Get-ChildItem $framework -Filter '*.dll' -File | ForEach-Object { '/reference:"' + $_.FullName + '"' }
$shared = Join-Path $root 'src/Shared/BridgeProtocol.cs'
$pipeSecurity = Join-Path $root 'src/Shared/WindowsPipeSecurity.cs'
function Compile([string]$name, [string[]]$options) {
    $response = Join-Path $build "$name.rsp"
    @('/nologo', '/nostdlib+', '/langversion:9.0', '/utf8output', '/warn:4') + $frameworkReferences + $options | Set-Content -Encoding utf8 $response
    & dotnet $csc "@$response"
    if ($LASTEXITCODE -ne 0) { throw "Compilation failed: $name" }
}
$webview = Join-Path $root 'dependencies/WebView2'
Compile 'helper' @('/target:winexe', '/platform:x64', '/optimize+', ('/out:"' + (Join-Path $build 'SomniumSteamLogin.Helper.exe') + '"'),
    ('/reference:"' + (Join-Path $webview 'Microsoft.Web.WebView2.Core.dll') + '"'),
    ('/reference:"' + (Join-Path $webview 'Microsoft.Web.WebView2.WinForms.dll') + '"'),
    ('"' + $shared + '"'), ('"' + (Join-Path $root 'src/Helper/Program.cs') + '"'))
foreach ($name in @('Microsoft.Web.WebView2.Core.dll', 'Microsoft.Web.WebView2.WinForms.dll', 'WebView2Loader.dll')) {
    Copy-Item -LiteralPath (Join-Path $webview $name) -Destination (Join-Path $build $name) -Force
}
Compile 'runtime' @('/target:exe', '/platform:x64', ('/out:"' + (Join-Path $build 'HelperRuntimeCheck.exe') + '"'),
    ('/reference:"' + (Join-Path $webview 'Microsoft.Web.WebView2.Core.dll') + '"'),
    ('"' + (Join-Path $root 'tests/HelperRuntimeCheck.cs') + '"'))
& (Join-Path $build 'HelperRuntimeCheck.exe')
if ($LASTEXITCODE -ne 0) { throw 'WebView2 Runtime check failed' }
Compile 'tests' @('/target:exe', ('/out:"' + (Join-Path $build 'ProtocolTests.exe') + '"'),
    ('"' + $shared + '"'), ('"' + $pipeSecurity + '"'), ('"' + (Join-Path $root 'tests/ProtocolTests.cs') + '"'))
& (Join-Path $build 'ProtocolTests.exe')
if ($LASTEXITCODE -ne 0) { throw 'Protocol tests failed' }
$sdkReferences = Get-ChildItem (Join-Path $workspace 'SomniumSpaceSDK_3.2.1/Assets/Plugins/SomniumSpace') -Filter '*.dll' | ForEach-Object { '/reference:"' + $_.FullName + '"' }
$unityReferences = @(
    'Managed/UnityEngine/UnityEngine.CoreModule.dll',
    'Managed/UnityEngine/UnityEngine.IMGUIModule.dll',
    'Managed/UnityEngine/UnityEngine.JSONSerializeModule.dll',
    'Managed/UnityEngine/UnityEngine.UnityWebRequestModule.dll',
    'Managed/UnityEngine/UnityEditor.CoreModule.dll'
) | ForEach-Object { '/reference:"' + (Join-Path $UnityData $_) + '"' }
$frameworkReferences = Get-ChildItem (Join-Path $UnityData 'UnityReferenceAssemblies/unity-4.8-api') -Filter '*.dll' -Recurse -File | ForEach-Object { '/reference:"' + $_.FullName + '"' }
Compile 'editor' (@('/target:library', '/define:UNITY_EDITOR_WIN,UNITY_EDITOR', ('/out:"' + (Join-Path $build 'SomniumSteamLogin.Editor.dll') + '"'),
    ('"' + $shared + '"'), ('"' + $pipeSecurity + '"'), ('"' + (Join-Path $root 'src/Editor/SomniumSteamLoginWindow.cs') + '"')) + $sdkReferences + $unityReferences)
Write-Output 'PASS: Helper and Unity editor extension compiled against original SDK 3.2.1 / Unity 6000.3.28f1'
