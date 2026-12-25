#Requires -Version 7.2
[CmdletBinding()]
param([switch]$SkipBuild)
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot)
function Check-Result { if ($LASTEXITCODE -ne 0) { throw "Command failed ($LASTEXITCODE)" } }
$version = ([xml](Get-Content src/MindLeaf/MindLeaf.csproj -Raw)).Project.PropertyGroup.Version
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'Invalid MSI version' }
$root = Join-Path $PWD 'artifacts'
$app = Join-Path $root 'app'
$release = Join-Path $root 'release'
New-Item -ItemType Directory -Force $release | Out-Null
if (!$SkipBuild) {
    if (Test-Path $app) { throw 'Build in a clean checkout, or move artifacts/app before rebuilding.' }
    dotnet restore src/MindLeaf --locked-mode
    Check-Result
    dotnet run --project tests -c Release
    Check-Result
    dotnet publish src/MindLeaf -c Release --no-restore -o $app
    Check-Result
}
if ((Get-Item "$app/MindLeaf.exe").VersionInfo.ProductVersion.Split('+')[0] -ne $version) { throw 'Version mismatch' }
$assets = Get-Content src/MindLeaf/obj/project.assets.json -Raw | ConvertFrom-Json -AsHashtable
$packages = @($assets.packageFolders.Keys)[0]
$licenses = New-Item -ItemType Directory -Path "$app/licenses" -Force
$runtime = (Get-Content "$app/MindLeaf.deps.json" -Raw | ConvertFrom-Json -AsHashtable).libraries.Keys |
    Where-Object { $_ -match '^runtimepack.Microsoft.NETCore.App.Runtime.win-x64/' } | Select-Object -First 1
$sdk = ($assets.libraries.Keys | Where-Object { $_ -like 'Microsoft.WindowsAppSDK/*' } | Select-Object -First 1).ToLowerInvariant()
$dotnet = 'microsoft.netcore.app.runtime.win-x64/' + ($runtime -split '/')[-1]
Copy-Item "$packages/$sdk/license.txt" "$licenses/WindowsAppSDK.txt"
Copy-Item "$packages/$sdk/NOTICE.txt" "$licenses/WindowsAppSDK-NOTICE.txt"
Copy-Item "$packages/$dotnet/LICENSE.TXT" "$licenses/dotnet.txt"
Copy-Item "$packages/$dotnet/THIRD-PARTY-NOTICES.TXT" "$licenses/dotnet-NOTICES.txt"
$webview = ($assets.libraries.Keys | Where-Object { $_ -like 'Microsoft.Web.WebView2/*' } | Select-Object -First 1).ToLowerInvariant()
Copy-Item "$packages/$webview/LICENSE.txt" "$licenses/WebView2.txt"
Copy-Item "$packages/$webview/NOTICE.txt" "$licenses/WebView2-NOTICE.txt"
Copy-Item LICENSE,docs/guide.txt,examples/launch.leaf,THIRD_PARTY.md -Destination $app

# Per-user registry key paths keep component identities independent of the build machine.
function Get-Id([string]$path) {
    $bytes = [Text.Encoding]::UTF8.GetBytes('MindLeaf/' + $path.ToLowerInvariant())
    [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes)).Substring(0,32)
}
$dirs = [Text.StringBuilder]::new()
$components = [Text.StringBuilder]::new()
function Add-Payload([string]$folder, [string]$id) {
    foreach ($entry in Get-ChildItem -LiteralPath $folder | Sort-Object Name) {
        $relative = [IO.Path]::GetRelativePath($app,$entry.FullName)
        $hash = Get-Id $relative
        $name = [Security.SecurityElement]::Escape($entry.Name)
        if ($entry.PSIsContainer) {
            [void]$dirs.AppendLine("<Directory Id='D$hash' Name='$name'>")
            Add-Payload $entry.FullName "D$hash"
            [void]$dirs.AppendLine('</Directory>')
        } else {
            $fileId = if ($relative -eq 'MindLeaf.exe') { 'MindLeafExe' } else { "F$hash" }
            $guid = [Guid]::ParseExact($hash,'N')
            $src = [Security.SecurityElement]::Escape($entry.FullName)
            [void]$components.AppendLine("<Component Id='C$hash' Guid='$guid' Directory='$id'>
              <File Id='$fileId' Source='$src' />
              <RegistryValue Root='HKCU' Key='Software\MindLeaf\Components' Name='$hash' Value='1' Type='integer' KeyPath='yes' />
              <RemoveFolder Id='R$hash' On='uninstall' />
            </Component>")
        }
    }
}
Add-Payload $app INSTALLFOLDER
"<Wix xmlns='http://wixtoolset.org/schemas/v4/wxs'><Fragment><DirectoryRef Id='INSTALLFOLDER'>$dirs</DirectoryRef>
<ComponentGroup Id='Files'>$components</ComponentGroup></Fragment></Wix>" | Set-Content artifacts/Payload.wxs
$license = (Get-Content LICENSE -Raw) -replace '\r?\n','\par '
"{\rtf1\ansi\deff0{\fonttbl{\f0 Segoe UI;}}\f0\fs19 $license}" | Set-Content artifacts/License.rtf -Encoding ascii

$msi = "$release/MindLeaf-Setup-x64.msi"
$zip = "$release/MindLeaf-Portable-x64.zip"
wix extension add WixToolset.UI.wixext/4.0.6
Check-Result
wix build -arch x64 -culture zh-CN -ext WixToolset.UI.wixext -d "Version=$version" -intermediateFolder artifacts/obj -pdbtype none -out $msi installer/MindLeaf.wxs artifacts/Payload.wxs
Check-Result
if (Test-Path $zip) { throw 'Portable archive already exists' }
[IO.Compression.ZipFile]::CreateFromDirectory($app, $zip, [IO.Compression.CompressionLevel]::Optimal, $false)
Get-FileHash $msi,$zip -Algorithm SHA256 | ForEach-Object {
    $_.Hash.ToLowerInvariant() + '  ' + [IO.Path]::GetFileName($_.Path)
} | Set-Content "$release/SHA256SUMS.txt" -Encoding ascii
