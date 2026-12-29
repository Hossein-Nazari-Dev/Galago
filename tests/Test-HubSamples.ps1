$ErrorActionPreference = 'Stop'
$package = (Resolve-Path (Join-Path $PSScriptRoot '../artifacts/Galago/Galago.gha')).Path
$bundled = Join-Path ([IO.Path]::GetDirectoryName($package)) 'samples'
foreach ($file in 'line-of-sight.gh','visibility-graph.gh','README.md') {
    if (!(Test-Path -LiteralPath (Join-Path $bundled $file) -PathType Leaf)) {
        throw "The distribution sample folder is missing $file."
    }
}
$assembly = [Reflection.Assembly]::LoadFrom($package)
$hub = $assembly.GetType('Galago.Grasshopper.Hub.HubActions', $true)
$parse = $hub.GetMethod('ParseSampleFiles', [Reflection.BindingFlags]'Static,NonPublic')

$listing = @'
[
  {"type":"file","name":"visibility-graph.gh"},
  {"type":"file","name":"line-of-sight.gh"},
  {"type":"file","name":"atrium study.GHX","download_url":"https://example.com/elsewhere"},
  {"type":"file","name":"atrium study.GHX"},
  {"type":"dir","name":"nested.gh"},
  {"type":"symlink","name":"link.gh"},
  {"type":"file","name":"README.md"},
  {"type":"file","name":"../outside.gh"},
  {"type":"file","name":"folder\\nested.gh"},
  {"type":"file","name":"CON.gh"},
  {"type":"file","name":"sample:stream.gh"},
  {"type":"file","name":null}
]
'@
$samples = $parse.Invoke($null, @($listing))
if (($samples.Item2 -join '|') -cne 'atrium study.GHX|line-of-sight.gh|visibility-graph.gh' -or
    ($samples.Item1 -join '|') -cne 'atrium study|Line of Sight|Visibility Graph') {
    throw 'The Hub must keep each valid definition once, order the list, and preserve the shipped sample labels.'
}

$newListing = $parse.Invoke($null, @('[{"type":"file","name":"Courtyard.gh"}]'))
if ($newListing.Length -ne 1 -or $newListing[0].Item2 -cne 'Courtyard.gh') {
    throw 'The refreshed list must reflect both newly added and removed sample files.'
}
if ($parse.Invoke($null, @('[]')).Length -ne 0) { throw 'An empty directory must produce an empty list.' }

$rejected = $false
try { $parse.Invoke($null, @('{"message":"Not Found"}')) > $null }
catch {
    if ($_.Exception.InnerException -isnot [System.Text.Json.JsonException]) { throw }
    $rejected = $true
}
if (!$rejected) { throw 'An error payload must be rejected instead of clearing the sample list.' }

'Hub sample listings passed: additions, removals, ordering, supported files, and invalid responses.'

Add-Type -TypeDefinition @'
using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

public sealed class HubSampleResponse : HttpMessageHandler
{
    public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;
    public byte[] Bytes { get; set; } = Array.Empty<byte>();
    public Uri RequestUri { get; private set; }
    public int RequestCount { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        RequestUri = request.RequestUri;
        RequestCount++;
        return Task.FromResult(new HttpResponseMessage(Status) { Content = new ByteArrayContent(Bytes) });
    }
}
'@

$save = $hub.GetMethod('SaveSampleAsync', [Reflection.BindingFlags]'Static,NonPublic')
$response = [HubSampleResponse]::new()
$client = [System.Net.Http.HttpClient]::new($response)
$folder = [IO.Directory]::CreateTempSubdirectory('galago-hub-download-').FullName
$destination = [IO.Path]::Combine($folder, 'atrium.gh')
try {
    $response.Bytes = [byte[]]@(1, 2, 3)
    $fileName = 'Atrium #1.gh'
    $arguments = @($client, $fileName, $destination, $true)
    $save.Invoke($null, $arguments).GetAwaiter().GetResult() > $null
    if (($response.RequestUri.AbsoluteUri -notlike 'https://raw.githubusercontent.com/*/samples/Atrium%20%231.gh') -or
        (([IO.File]::ReadAllBytes($destination) -join ',') -cne '1,2,3')) {
        throw 'Download must escape the sample name and save the response bytes.'
    }
    $response.Bytes = [byte[]]@()
    $failed = $false
    try { $save.Invoke($null, $arguments).GetAwaiter().GetResult() }
    catch {
        if ($_.Exception.InnerException -isnot [IO.IOException]) { throw }
        $failed = $true
    }
    if (!$failed -or (([IO.File]::ReadAllBytes($destination) -join ',') -cne '1,2,3') -or
        @(Get-ChildItem -LiteralPath $folder -Force).Count -ne 1) {
        throw 'A failed download must preserve the existing definition and remove the temporary copy.'
    }
} finally {
    $client.Dispose()
    [IO.File]::Delete($destination)
    [IO.Directory]::Delete($folder)
}

'Hub downloads passed: escaped download names, selected file paths, and recovery after a failed download.'

$check = $hub.GetMethod('CheckSampleFilesAsync', [Reflection.BindingFlags]'Static,NonPublic')
$sync = $hub.GetMethod('DownloadMissingSamplesAsync', [Reflection.BindingFlags]'Static,NonPublic')
$response = [HubSampleResponse]::new()
$client = [System.Net.Http.HttpClient]::new($response)
$folder = [IO.Directory]::CreateTempSubdirectory('galago-hub-update-').FullName
$installed = [IO.Path]::Combine($folder, 'installed')
$userSamples = [IO.Path]::Combine($folder, 'user')
$unwritable = [IO.Path]::Combine($folder, 'blocked')
$existing = [IO.Path]::Combine($installed, 'existing.gh')
$newSample = [IO.Path]::Combine($installed, 'new.gh')
$fallbackSample = [IO.Path]::Combine($userSamples, 'fallback.gh')
try {
    [IO.Directory]::CreateDirectory($installed) > $null
    [IO.File]::WriteAllText($existing, 'keep this definition')
    $response.Bytes = [Text.Encoding]::UTF8.GetBytes('[{"type":"file","name":"existing.gh"},{"type":"file","name":"new.gh"}]')
    $proposal = $check.Invoke($null, @($client, $installed, $userSamples)).GetAwaiter().GetResult()
    if ($proposal.Error -or @($proposal.MissingSamples).Count -ne 1 -or
        $proposal.MissingSamples[0].Item2 -ne 'new.gh' -or
        $response.RequestCount -ne 1 -or
        $response.RequestUri.AbsolutePath -notlike '*/contents/artifacts/Galago/samples' -or
        [IO.File]::Exists($newSample) -or [IO.Directory]::Exists($userSamples)) {
        throw 'Checking must only fetch the catalog and propose missing files without writing to disk.'
    }
    $response.Bytes = [byte[]]@(4, 5, 6)
    $installedResult = $sync.Invoke($null, @($client, $proposal.MissingSamples, $installed, $userSamples)).GetAwaiter().GetResult()
    if ($installedResult -ne 'Downloaded 1 beside Galago' -or
        [IO.File]::ReadAllText($existing) -cne 'keep this definition' -or
        ([IO.File]::ReadAllBytes($newSample) -join ',') -cne '4,5,6') {
        throw 'An update must add missing samples beside the plugin and preserve local definitions.'
    }
    $response.Bytes = [Text.Encoding]::UTF8.GetBytes('[{"type":"file","name":"new.gh"}]')
    $upToDate = $check.Invoke($null, @($client, $installed, $userSamples)).GetAwaiter().GetResult()
    if ($upToDate.Error -or $upToDate.MissingSamples.Count) {
        throw 'A fully downloaded catalog should report no new samples.'
    }
    $response.Status = [Net.HttpStatusCode]::NotFound
    $unavailable = $check.Invoke($null, @($client, $installed, $userSamples)).GetAwaiter().GetResult()
    if (!$unavailable.Error -or $unavailable.MissingSamples.Count) {
        throw 'An unavailable catalog must report a failed check instead of a current sample list.'
    }
    $response.Status = [Net.HttpStatusCode]::OK
    $response.Bytes = [Text.Encoding]::UTF8.GetBytes('[{"type":"file"')
    $invalidCatalog = $check.Invoke($null, @($client, $installed, $userSamples)).GetAwaiter().GetResult()
    $cachedSamples = $hub.GetProperty('SampleFiles', [Reflection.BindingFlags]'Static,NonPublic').GetValue($null)
    if (!$invalidCatalog.Error -or $invalidCatalog.MissingSamples.Count -or
        $cachedSamples.Count -ne 1 -or $cachedSamples[0].Item2 -ne 'new.gh') {
        throw 'A malformed response must report a failed check and preserve the last successful list.'
    }
    $response.Bytes = [byte[]]@(4, 5, 6)
    [IO.File]::WriteAllText($unwritable, 'occupies the install sample-folder path')
    $entries = $parse.Invoke($null, @('[{"type":"file","name":"fallback.gh"}]'))
    $fallbackResult = $sync.Invoke($null, @($client, $entries, $unwritable, $userSamples)).GetAwaiter().GetResult()
    if ($fallbackResult -ne 'Downloaded 1 to your sample folder' -or
        ([IO.File]::ReadAllBytes($fallbackSample) -join ',') -cne '4,5,6') {
        throw 'An unwritable installation must use the user sample folder.'
    }
} finally {
    $client.Dispose()
    foreach ($path in $existing,$newSample,$fallbackSample,$unwritable) { [IO.File]::Delete($path) }
    foreach ($path in $installed,$userSamples,$folder) {
        if ([IO.Directory]::Exists($path)) { [IO.Directory]::Delete($path) }
    }
}

'Hub updates passed: installed samples, existing definitions, and the user-folder fallback.'
