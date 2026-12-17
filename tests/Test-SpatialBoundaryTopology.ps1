param([string]$RhinoCommon = 'C:/Program Files/Rhino 8/System/netcore/RhinoCommon.dll')
$ErrorActionPreference = 'Stop'
[Reflection.Assembly]::LoadFrom($RhinoCommon) > $null
$a = [Reflection.Assembly]::LoadFrom((Join-Path $PSScriptRoot '../artifacts/Galago/Galago.gha'))
$type = $a.GetType('Galago.Core.Fov.SpatialSampleLayout')
$facesMethod = $type.GetMethod('Faces', [Reflection.BindingFlags]'Instance,NonPublic')

foreach ($layoutCase in @(
    @{ Name = 'sphere'; Columns = 12; Wrap = $true; StartPole = $true; EndPole = $true; Rows = 6 },
    @{ Name = 'cone'; Columns = 12; Wrap = $true; StartPole = $true; EndPole = $false; Rows = 4 },
    @{ Name = 'band'; Columns = 12; Wrap = $true; StartPole = $false; EndPole = $false; Rows = 4 },
    @{ Name = 'angular window'; Columns = 8; Wrap = $false; StartPole = $false; EndPole = $false; Rows = 4 },
    @{ Name = 'longitude sector'; Columns = 8; Wrap = $false; StartPole = $true; EndPole = $true; Rows = 4 }
)) {
    $constructor = $type.GetConstructors([Reflection.BindingFlags]'Instance,Public,NonPublic')[0]
    $layout = $constructor.Invoke(@($layoutCase.Columns, $layoutCase.Wrap, $layoutCase.StartPole, $layoutCase.EndPole, $layoutCase.Rows))
    $sampleCount = $layoutCase.Rows * $layoutCase.Columns -
        ([int]$layoutCase.StartPole + [int]$layoutCase.EndPole) * ($layoutCase.Columns - 1)
    $hasEye = !$layoutCase.Wrap -or !$layoutCase.StartPole -or !$layoutCase.EndPole
    $separateCap = $layoutCase.Wrap -and !$layoutCase.StartPole -and !$layoutCase.EndPole
    $vertexCount = $sampleCount + [int]$hasEye + [int]$separateCap
    $faces = @($facesMethod.Invoke($layout, @($sampleCount)))
    $edges = @{}
    $usedVertices = [Collections.Generic.HashSet[int]]::new()
    foreach ($face in $faces) {
        $vertices = @($face.Item1, $face.Item2, $face.Item3)
        if (($vertices | Select-Object -Unique).Count -ne 3 -or
            ($vertices | Where-Object { $_ -lt 0 -or $_ -ge $vertexCount })) {
            throw "Invalid triangle in $($layoutCase.Name)."
        }

        for ($i = 0; $i -lt 3; $i++) {
            $from = $vertices[$i]
            $to = $vertices[($i + 1) % 3]
            $null = $usedVertices.Add($from)
            $key = "$([Math]::Min($from, $to))/$([Math]::Max($from, $to))"
            if (!$edges.ContainsKey($key)) { $edges[$key] = [Collections.Generic.List[int]]::new() }
            $edges[$key].Add([Math]::Sign($to - $from))
        }
    }

    foreach ($directions in $edges.Values) {
        if ($directions.Count -ne 2 -or $directions[0] + $directions[1] -ne 0) {
            throw "Open or inconsistent edge in $($layoutCase.Name)."
        }
    }

    if ($usedVertices.Count -ne $vertexCount -or $vertexCount - $edges.Count + $faces.Count -ne 2) {
        throw "Expected one closed sphere-like mesh topology for $($layoutCase.Name)."
    }
}

'Spatial boundary topology regressions passed: sphere, cone, band, angular window, and longitude sector.'
