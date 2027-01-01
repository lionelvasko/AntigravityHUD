param(
    [Parameter(Mandatory = $true)]
    [string]$ManifestPath,
    [Parameter(Mandatory = $true)]
    [string]$Version
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path -LiteralPath $ManifestPath)) {
    throw "AppxManifest.xml not found at: $ManifestPath"
}

$cleanVersion = $Version.Trim().TrimStart('v', 'V')
# Ignore SemVer prerelease/build metadata after '-' or '+'
$coreVersion = ($cleanVersion -split '[-+]', 2)[0]

if ($coreVersion -notmatch '^(\d+)\.(\d+)\.(\d+)(?:\.(\d+))?$') {
    throw "Invalid version format for AppxManifest Identity: '$Version'"
}

$parts = @(
    [int]$Matches[1],
    [int]$Matches[2],
    [int]$Matches[3],
    $(if ($Matches[4]) { [int]$Matches[4] } else { 0 })
)

foreach ($part in $parts) {
    if ($part -lt 0 -or $part -gt 65535) {
        throw "AppxManifest version component out of range (0..65535): $part in '$Version'"
    }
}

$appxVersion = "{0}.{1}.{2}.{3}" -f $parts[0], $parts[1], $parts[2], $parts[3]
$resolvedPath = (Resolve-Path -LiteralPath $ManifestPath).Path

[xml]$xml = Get-Content -LiteralPath $resolvedPath -Raw -Encoding UTF8
$ns = New-Object System.Xml.XmlNamespaceManager($xml.NameTable)
$ns.AddNamespace("m", "http://schemas.microsoft.com/appx/manifest/foundation/windows10")

$identityNode = $xml.SelectSingleNode("/m:Package/m:Identity", $ns)
if ($null -eq $identityNode) {
    throw "Could not find /Package/Identity element in $resolvedPath"
}

$identityNode.SetAttribute("Version", $appxVersion)

$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
$writer = New-Object System.IO.StreamWriter($resolvedPath, $false, $utf8NoBom)
try {
    $xml.Save($writer)
}
finally {
    $writer.Dispose()
}

Write-Host "    Synced AppxManifest Identity Version -> $appxVersion"
