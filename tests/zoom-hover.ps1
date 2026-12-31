#Requires -Version 7.2
# Run the real WinUI editor against an isolated document folder.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$source = Join-Path $root 'artifacts/zoom-hover/src'
$out = Join-Path $root 'artifacts/zoom-hover/bin'
New-Item -ItemType Directory -Path $source -Force | Out-Null
Get-ChildItem -File "$root/src/MindLeaf" | Copy-Item -Destination $source -Force
$app = Join-Path $source 'App.xaml.cs'
$code = (Get-Content $app -Raw).Replace('ShowRecovery();', 'CheckZoom();').Replace(
    'Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Leaf", "Documents"',
    'AppContext.BaseDirectory, "isolated"')
if (!$code.Contains('CheckZoom();') -or !$code.Contains('AppContext.BaseDirectory, "isolated"')) {
    throw 'Could not isolate the test editor.'
}
Set-Content $app $code
@'
using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Windows.Foundation;

namespace MindLeaf;
partial class Editor
{
    async void CheckZoom()
    {
        var log = Path.Combine(AppContext.BaseDirectory, "zoom.log");
        try
        {
            await Task.Delay(500);
            foreach (var node in new[] { root, root.Items[0], root.Items[1] })
            {
                var frame = visuals[node].frame;
                int side = node.Dir < 0 ? -1 : 1;
                Point OnNode(double x, double y) => frame.TransformToVisual(paper)
                    .TransformPoint(new Point(frame.ActualWidth*x, frame.ActualHeight*y));
                var pivot = OnNode(.4, .25);
                Hover(pivot);
                foreach (var factors in new[] { new[] { .65 }, new[] { 1.8 },
                    new[] { 1 / (.65 * 1.8) }, new[] { 1.12, 1.12, 1 / 1.12, 1 / 1.12 } })
                {
                    var before = plus.TransformToVisual(paper).TransformPoint(new Point(12,12));
                    foreach (double factor in factors) Scale(zoom * factor, pivot);
                    await Task.Delay(250);
                    var edge = OnNode(side < 0 ? 0 : 1, .5);
                    var expected = new Point(edge.X + side*14, edge.Y);
                    var center = plus.TransformToVisual(paper).TransformPoint(new Point(12,12));
                    double dx = center.X - expected.X, dy = center.Y - expected.Y;
                    File.AppendAllText(log, $"{node.Text} {zoom:P0}: offset ({dx:F2}, {dy:F2})\n");
                    if (plus.Visibility != Visibility.Visible || hovered != node ||
                        Math.Abs(dx) > 1.5 || Math.Abs(dy) > 1.5 || !OnPlus(expected))
                        throw new Exception("Add button detached from the hovered topic");
                    if (Math.Abs(before.X - expected.X) > 20 && OnPlus(before))
                        throw new Exception("Old button position still clickable");
                }
            }
            File.AppendAllText(log, "PASS\n");
        }
        catch (Exception ex) { File.AppendAllText(log, ex.ToString()); }
        finally { closing = true; Close(); }
    }
}
'@ | Set-Content "$source/ZoomCheck.cs"
dotnet build $source -c Release -o $out -p:RestoreLockedMode=true -p:NuGetAudit=false
if ($LASTEXITCODE) { throw 'WinUI test build failed' }
$log = Join-Path $out 'zoom.log'
Set-Content $log ''
$process = Start-Process -FilePath "$out/MindLeaf.exe" -WindowStyle Hidden -PassThru
if (!$process.WaitForExit(30000)) { throw 'Zoom check timed out' }
Get-Content $log
if ($process.ExitCode -ne 0 -or !(Select-String -Path $log -Pattern '^PASS$')) { throw 'Zoom check failed' }
