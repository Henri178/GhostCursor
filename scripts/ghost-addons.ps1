#requires -Version 7.3
# Package the two optional local add-ons without contacting a marketplace.
param([Parameter(Mandatory)][string]$OutputDirectory)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = (Get-Item -LiteralPath (Join-Path $PSScriptRoot '..')).FullName
$output = [IO.Path]::GetFullPath($OutputDirectory, (Get-Location).Path)
if ($output.StartsWith('\\') -or (Test-Path -LiteralPath $output)) {
    throw 'Choose a new local directory for the add-ons.'
}
$utf8 = [Text.UTF8Encoding]::new($false, $true)
function Read-AddonBytes([string]$RelativePath) {
    $file = Get-Item -LiteralPath (Join-Path $root $RelativePath)
    if ($file.LinkType -or $file.Length -gt 512000) { throw 'Unexpected add-on file' }
    $text = $utf8.GetString([IO.File]::ReadAllBytes($file.FullName))
    return ,$utf8.GetBytes($text.Replace([string][char]13 + [char]10, [string][char]10))
}
function Write-AddonArchive([string]$Name, $Entries) {
    $destination = Join-Path $output $Name
    $stream = [IO.File]::Open($destination, 'CreateNew', 'ReadWrite', 'None')
    try {
        $archive = [IO.Compression.ZipArchive]::new($stream, 'Create', $true)
        try {
            foreach ($item in $Entries.GetEnumerator()) {
                $part = $archive.CreateEntry($item.Key, 'NoCompression')
                $part.LastWriteTime = [DateTimeOffset]::new(2000,1,1,0,0,0,[TimeSpan]::Zero)
                $part.ExternalAttributes = 0
                $writer = $part.Open()
                try { $writer.Write($item.Value, 0, $item.Value.Length) }
                finally { $writer.Dispose() }
            }
        } finally { $archive.Dispose() }
        $stream.Position = 0
        $opened = [IO.Compression.ZipArchive]::new($stream, 'Read', $true)
        try {
            if ($opened.Entries.Count -ne $Entries.Count) { throw 'Incorrect archive size' }
            foreach ($item in $Entries.GetEnumerator()) {
                $reader = $opened.GetEntry($item.Key).Open()
                try { $actual = [Security.Cryptography.SHA256]::HashData($reader) }
                finally { $reader.Dispose() }
                $expected = [Security.Cryptography.SHA256]::HashData([byte[]]$item.Value)
                if (![Linq.Enumerable]::SequenceEqual[byte]($actual, $expected)) { throw 'Archive check failed' }
            }
        } finally { $opened.Dispose() }
    } finally { $stream.Dispose() }
    Get-FileHash -LiteralPath $destination -Algorithm SHA256
}

$browser = [ordered]@{}
foreach ($name in 'manifest.json','worker.js','field.js','review.html','review.css','review.js','README.md') {
    $browser[$name] = Read-AddonBytes "ghost/browser/$name"
}
$browser['LICENSE.txt'] = Read-AddonBytes 'LICENSE'
$manifest = $utf8.GetString($browser['manifest.json']) | ConvertFrom-Json
if (($manifest.permissions -join ',') -cne 'activeTab,scripting' -or
    ($manifest.PSObject.Properties.Name -match '^(host_permissions|optional.*|content_scripts|externally_connectable|web_accessible_resources)$') -or
    $manifest.version -notmatch '^\d+\.\d+\.\d+$') { throw 'Review the browser permissions and version' }
$code = [ordered]@{}
foreach ($name in 'extension.js','transfer.js','package.json','README.md') {
    $code["extension/$name"] = Read-AddonBytes "ghost/vscode/$name"
}
$code['extension/LICENSE.txt'] = $browser['LICENSE.txt']
$metadata = $utf8.GetString($code['extension/package.json']) | ConvertFrom-Json
if ($metadata.name -cne 'ghostcursor-editor' -or $metadata.publisher -cne 'henri178' -or
    $metadata.version -notmatch '^\d+\.\d+\.\d+$' -or $metadata.engines.vscode -notmatch '^\^\d+\.\d+\.\d+$') {
    throw 'Unexpected editor identity or version'
}
$display = [Security.SecurityElement]::Escape($metadata.displayName)
$description = [Security.SecurityElement]::Escape($metadata.description)
$types = @'
<?xml version="1.0" encoding="utf-8"?>
<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
  <Default Extension="json" ContentType="application/json"/>
  <Default Extension="js" ContentType="application/javascript"/>
  <Default Extension="md" ContentType="text/markdown"/>
  <Default Extension="txt" ContentType="text/plain"/>
  <Default Extension="vsixmanifest" ContentType="text/xml"/>
</Types>
'@
$vsix = @"
<?xml version="1.0" encoding="utf-8"?>
<PackageManifest Version="2.0.0" xmlns="http://schemas.microsoft.com/developer/vsx-schema/2011">
  <Metadata>
    <Identity Language="de-DE" Id="$($metadata.name)" Version="$($metadata.version)" Publisher="$($metadata.publisher)"/>
    <DisplayName>$display</DisplayName>
    <Description xml:space="preserve">$description</Description>
    <Tags>GhostCursor</Tags><Categories>Other</Categories>
    <Properties>
      <Property Id="Microsoft.VisualStudio.Code.Engine" Value="$($metadata.engines.vscode)"/>
      <Property Id="Microsoft.VisualStudio.Code.ExtensionKind" Value="ui"/>
      <Property Id="Microsoft.VisualStudio.Code.ExecutesCode" Value="true"/>
    </Properties>
    <License>extension/LICENSE.txt</License>
  </Metadata>
  <Installation><InstallationTarget Id="Microsoft.VisualStudio.Code"/></Installation>
  <Dependencies/>
  <Assets>
    <Asset Type="Microsoft.VisualStudio.Code.Manifest" Path="extension/package.json" Addressable="true"/>
    <Asset Type="Microsoft.VisualStudio.Services.Content.Details" Path="extension/README.md" Addressable="true"/>
    <Asset Type="Microsoft.VisualStudio.Services.Content.License" Path="extension/LICENSE.txt" Addressable="true"/>
  </Assets>
</PackageManifest>
"@
$editor = [ordered]@{
    '[Content_Types].xml' = $utf8.GetBytes($types.Replace([string][char]13,''))
    'extension.vsixmanifest' = $utf8.GetBytes($vsix.Replace([string][char]13,''))
}
foreach ($item in $code.GetEnumerator()) { $editor[$item.Key] = $item.Value }

$null = New-Item -ItemType Directory -Path $output
$folder = Join-Path $output 'GhostCursor-Browser'
$null = New-Item -ItemType Directory -Path $folder
foreach ($item in $browser.GetEnumerator()) {
    $file = [IO.File]::Open((Join-Path $folder $item.Key), 'CreateNew')
    try { $file.Write($item.Value, 0, $item.Value.Length) }
    finally { $file.Dispose() }
}
Write-AddonArchive "GhostCursor-Browser-$($manifest.version).zip" $browser
Write-AddonArchive "GhostCursor-Editor-$($metadata.version).vsix" $editor
