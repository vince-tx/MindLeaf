using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.ApplicationModel.DataTransfer;
using Windows.Graphics.Imaging;
using Windows.Storage.Pickers;
using Windows.Storage.Streams;

namespace MindLeaf;

partial class Editor
{
    async Task<InMemoryRandomAccessStream> RenderPng()
    {
        var bounds = MapBounds();
        const int margin = 36;
        double w = Math.Ceiling(bounds.Width) + 2 * margin, h = Math.Ceiling(bounds.Height) + 2 * margin;
        double scale = Math.Min(2, Math.Min(8192 / Math.Max(w, h), Math.Sqrt(16000000 / (w * h))));
        if (scale < .5) throw new InvalidOperationException("导图过大，请折叠部分分支或导出 SVG。");

        // Render an unscaled copy behind the opaque workspace, independent of pan and zoom.
        var host = new Canvas { IsHitTestVisible = false };
        var page = new Canvas { Width = w, Height = h, Background = Brush(canvasColor) };
        var content = new Canvas();
        Canvas.SetLeft(content, margin - bounds.X);
        Canvas.SetTop(content, margin - bounds.Y);
        Paint(content, exporting: true);
        page.Children.Add(content);
        host.Children.Add(page);
        Grid.SetRow(host, 1);
        shell.Children.Insert(0, host);
        var bitmap = new RenderTargetBitmap();
        try
        {
            host.UpdateLayout();
            double logicalScale = scale / page.XamlRoot.RasterizationScale;
            await bitmap.RenderAsync(page, (int)(w * logicalScale), (int)(h * logicalScale));
        }
        finally { shell.Children.Remove(host); }

        var pixels = await bitmap.GetPixelsAsync();
        var stream = new InMemoryRandomAccessStream();
        try
        {
            var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream);
            encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore,
                (uint)bitmap.PixelWidth, (uint)bitmap.PixelHeight, 96, 96, pixels.ToArray());
            await encoder.FlushAsync();
            stream.Seek(0);
            return stream;
        }
        catch { stream.Dispose(); throw; }
    }

    async Task ExportPng(bool copy)
    {
        if (busy) return;
        FinishLine(false);
        Commit();
        busy = true;
        try
        {
            string? path = null;
            if (!copy)
            {
                var picker = new FileSavePicker();
                Init(picker);
                picker.FileTypeChoices.Add("PNG 图片", new[] { ".png" });
                picker.SuggestedFileName = string.Concat(root.Text.Take(55).Where(c => !Path.GetInvalidFileNameChars().Contains(c))).Trim();
                var file = await picker.PickSaveFileAsync();
                if (file == null) return;
                path = file.Path;
            }
            using var png = await RenderPng();
            if (path == null)
            {
                var data = new DataPackage();
                data.SetBitmap(RandomAccessStreamReference.CreateFromStream(png));
                Clipboard.SetContent(data);
                Clipboard.Flush();
                status.Text = "已复制导图图片";
            }
            else
            {
                var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    await using (var output = File.Create(temp))
                        await png.AsStreamForRead().CopyToAsync(output);
                    File.Move(temp, path, true);
                }
                finally { if (File.Exists(temp)) File.Delete(temp); }
                status.Text = "已导出 PNG";
            }
        }
        catch (Exception ex) { status.Text = (copy ? "复制图片失败 · " : "导出失败 · ") + ex.Message; }
        finally { busy = false; }
    }
}
