using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using DesktopSurvivors.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StbImageSharp;

namespace Mod98;

public static partial class Api
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static Color[]? LoadPixels(string relativePath, out int width, out int height) =>
        LoadPixels(Assembly.GetCallingAssembly(), relativePath, out width, out height);

    public static Color[]? LoadPixels(Assembly owner, string relativePath, out int width, out int height)
    {
        width = 0;
        height = 0;

        try
        {
            string? path = ResolveAssetPath(owner, relativePath, nameof(LoadPixels));
            if (path is null)
                return null;

            using FileStream stream = File.OpenRead(path);
            ImageResult? image = ImageResult.FromStream(stream, ColorComponents.RedGreenBlueAlpha);
            if (image?.Data is null || image.Width <= 0 || image.Height <= 0)
            {
                LogError($"{nameof(LoadPixels)}('{relativePath}'): no image data");
                return null;
            }

            width = image.Width;
            height = image.Height;

            Color[] pixels = new Color[width * height];
            for (int i = 0; i < pixels.Length; i++)
            {
                int offset = i * 4;
                pixels[i] = new Color(image.Data[offset], image.Data[offset + 1], image.Data[offset + 2], image.Data[offset + 3]);
            }

            return pixels;
        }
        catch (Exception e)
        {
            LogError($"{nameof(LoadPixels)}('{relativePath}') failed: {e.Message}");
            width = 0;
            height = 0;
            return null;
        }
    }

    public static Texture2D? CreateTexture(Color[] pixels, int width, int height, bool premultiplyAlpha = true)
    {
        try
        {
            if (pixels is null || width <= 0 || height <= 0)
            {
                LogError($"{nameof(CreateTexture)}: bad size {width}x{height}");
                return null;
            }

            if (pixels.LongLength < (long)width * height)
            {
                LogError($"{nameof(CreateTexture)}: {pixels.LongLength} pixels given, {width}x{height} expected");
                return null;
            }

            GraphicsDevice? device = SurvivorGame.GetGraphicsDevice();
            if (device is null)
            {
                LogError($"{nameof(CreateTexture)}: the game has no GraphicsDevice yet");
                return null;
            }

            Color[] data = new Color[width * height];
            Array.Copy(pixels, data, data.Length);

            if (premultiplyAlpha)
            {
                for (int i = 0; i < data.Length; i++)
                    data[i] = IconAtlas.Premultiply(data[i]);
            }

            var texture = new Texture2D(device, width, height);
            texture.SetData(data);
            return texture;
        }
        catch (Exception e)
        {
            LogError($"{nameof(CreateTexture)} failed: {e.Message}");
            return null;
        }
    }
}
