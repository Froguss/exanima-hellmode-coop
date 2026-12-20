using System;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

static class MakeIcon {
    [STAThread]
    static void Main(string[] args) {
        FrameworkElement logo;
        using (var file = File.OpenRead(args[0])) logo = (FrameworkElement)XamlReader.Load(file);
        int[] sizes = {16, 24, 32, 48, 64, 128, 256};
        using (var writer = new BinaryWriter(File.Create(args[1]))) {
            writer.Write((ushort)0);
            writer.Write((ushort)1);
            writer.Write((ushort)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            foreach (var size in sizes) {
                logo.Measure(new Size(size, size));
                logo.Arrange(new Rect(0,0,size,size));
                logo.UpdateLayout();
                var image = new RenderTargetBitmap(size,size,96,96,PixelFormats.Pbgra32);
                image.Render(logo);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(image));
                using (var png = new MemoryStream()) {
                    encoder.Save(png);
                    writer.Write((byte)(size % 256));
                    writer.Write((byte)(size % 256));
                    writer.Write((ushort)0);
                    writer.Write((ushort)1);
                    writer.Write((ushort)32);
                    writer.Write((int)png.Length);
                    writer.Write(offset);
                    long next = writer.BaseStream.Position;
                    writer.BaseStream.Position = offset;
                    writer.Write(png.ToArray());
                    offset += (int)png.Length;
                    writer.BaseStream.Position = next;
                }
            }
        }
    }
}
