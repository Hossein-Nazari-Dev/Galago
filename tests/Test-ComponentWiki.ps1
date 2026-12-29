param([string]$WikiHtmlPath, [string]$Rhino = 'C:/Program Files/Rhino 8')
$ErrorActionPreference = 'Stop'
foreach ($file in 'System/netcore/RhinoCommon','Plug-ins/Grasshopper/GH_IO','Plug-ins/Grasshopper/Grasshopper') {
    [Reflection.Assembly]::LoadFrom("$Rhino/$file.dll") > $null
}
$package = (Resolve-Path (Join-Path $PSScriptRoot '../artifacts/Galago/Galago.gha')).Path
$assembly = [Reflection.Assembly]::LoadFrom($package)
$wiki = $assembly.GetType('Galago.Grasshopper.Components.ComponentWiki', $true)
$anchorFor = $wiki.GetMethod('GetAnchor', [Reflection.BindingFlags]'Static,NonPublic')
$types = @($assembly.GetExportedTypes() | Where-Object {
    !$_.IsAbstract -and ($_.IsSubclassOf([Grasshopper.Kernel.GH_Component]) -or
        $_.IsSubclassOf([Grasshopper.Kernel.Special.GH_ValueList]))
})
if (!$types.Count) { throw 'No Galago components found.' }

$anchors = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
foreach ($type in $types) {
    $anchor = $anchorFor.Invoke($null, @($type.PSObject.BaseObject))
    if ($anchor -cnotmatch '^[a-z0-9]+(?:-[a-z0-9]+)*$' -or !$anchors.Add($anchor)) {
        throw "Missing, invalid or duplicate Wiki section for $($type.Name): '$anchor'."
    }
}

$distinctDestinations = @{
    VisibilityGraphComponent = 'visibility-graph'
    QuickVisibilityGraphComponent = 'quick-visibility-graph'
    SelectMetricComponent = 'select-metric'
    GalagoHubComponent = 'galago-hub'
}
foreach ($entry in $distinctDestinations.GetEnumerator()) {
    $componentType = $assembly.GetType("Galago.Grasshopper.Components.$($entry.Key)", $true)
    if ($anchorFor.Invoke($null, @($componentType)) -cne $entry.Value) {
        throw "$($entry.Key) must open #$($entry.Value)."
    }
}

if ($WikiHtmlPath) {
    $html = Get-Content -LiteralPath $WikiHtmlPath -Raw
    $sections = [regex]::Matches($html, '<section\b[^>]*\bclass="wiki-tool"\s+id="([^"]+)"')
    $publishedIds = [string[]]@($sections | ForEach-Object { $_.Groups[1].Value })
    if ($publishedIds.Length -ne $anchors.Count -or !$anchors.SetEquals($publishedIds)) {
        throw 'Wiki headings and component help destinations do not match.'
    }
    "Website Wiki anchors match all $($anchors.Count) Galago components."
}
"Each of the $($anchors.Count) Galago components has its own Wiki destination."
