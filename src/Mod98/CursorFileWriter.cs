using System;
using System.IO;
using Microsoft.Xna.Framework;

namespace Mod98;

/// <summary>Writes a Windows .cur file so the desktop cursor matches the in-game icon.</summary>
internal static class CursorFileWriter
{
    private const int Size = 32;

    internal static bool TryWrite(string title, Color[] pixels, int originX, int originY)
    {
        try
        {
            string directory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", "Sprites", "Cursors");
            Directory.CreateDirectory(directory);
            File.WriteAllBytes(Path.Combine(directory, title + ".cur"), Build(pixels, originX, originY));
            return true;
        }
        catch (Exception e)
        {
            Mod98Plugin.LogWarning($"cursor '{title}': .cur file not written: {e.Message}");
            return false;
        }
    }

    private static byte[] Build(Color[] pixels, int originX, int originY)
    {
        const int xorSize = Size * Size * 4;
        const int maskRow = ((Size + 31) / 32) * 4;
        const int maskSize = maskRow * Size;
        int imageSize = 40 + xorSize + maskSize;

        using var stream = new MemoryStream(6 + 16 + imageSize);
        using var writer = new BinaryWriter(stream);

        writer.Write((ushort)0);          // reserved
        writer.Write((ushort)2);          // cursor
        writer.Write((ushort)1);          // one image
        writer.Write((byte)Size);
        writer.Write((byte)Size);
        writer.Write((byte)0);            // colors in palette
        writer.Write((byte)0);            // reserved
        writer.Write((ushort)Math.Clamp(originX, 0, Size - 1));
        writer.Write((ushort)Math.Clamp(originY, 0, Size - 1));
        writer.Write(imageSize);
        writer.Write(22);                 // image offset

        writer.Write(40);                 // BITMAPINFOHEADER
        writer.Write(Size);
        writer.Write(Size * 2);           // XOR + AND
        writer.Write((ushort)1);
        writer.Write((ushort)32);
        writer.Write(0);                  // BI_RGB
        writer.Write(xorSize + maskSize);
        writer.Write(0);
        writer.Write(0);
        writer.Write(0);
        writer.Write(0);

        for (int y = Size - 1; y >= 0; y--)
        {
            for (int x = 0; x < Size; x++)
            {
                Color color = pixels[y * Size + x];
                writer.Write(color.B);
                writer.Write(color.G);
                writer.Write(color.R);
                writer.Write(color.A);
            }
        }

        writer.Write(new byte[maskSize]);
        writer.Flush();
        return stream.ToArray();
    }
}
