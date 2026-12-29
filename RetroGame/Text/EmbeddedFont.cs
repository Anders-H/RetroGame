using System;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace RetroGame.Text;

internal static class EmbeddedFont
{
    private static readonly ConditionalWeakTable<GraphicsDevice, Texture2D> Textures = new();

    internal static Texture2D GetTexture(GraphicsDevice device) =>
        Textures.GetValue(device, LoadTexture);

    private static Texture2D LoadTexture(GraphicsDevice device)
    {
        using var stream = typeof(EmbeddedFont).Assembly.GetManifestResourceStream("RetroGame.Font.png")
            ?? throw new InvalidOperationException("The embedded RetroGame font is missing.");
        var texture = Texture2D.FromStream(device, stream);
        try
        {
            var pixels = new Color[texture.Width * texture.Height];
            texture.GetData(pixels);
            for (var i = 0; i < pixels.Length; i++)
                pixels[i] = ProcessColor(pixels[i]);
            texture.SetData(pixels);
        }
        catch
        {
            texture.Dispose();
            throw;
        }
        // Fonts belong to their device, rather than whichever game draws text first.
        device.Disposing += (_, _) =>
        {
            Textures.Remove(device);
            texture.Dispose();
        };
        return texture;
    }

    private static Color ProcessColor(Color color)
    {
        // Match the former content pipeline: magenta color key and premultiplied alpha.
        if (color == Color.Magenta)
            return Color.Transparent;
        return new Color((byte)(color.R * color.A / 255),
            (byte)(color.G * color.A / 255), (byte)(color.B * color.A / 255), color.A);
    }

    internal static void ProcessPixels(byte[] pixels)
    {
        for (var i = 0; i < pixels.Length; i += 4)
        {
            var color = ProcessColor(new Color(pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]));
            pixels[i] = color.R;
            pixels[i + 1] = color.G;
            pixels[i + 2] = color.B;
            pixels[i + 3] = color.A;
        }
    }
}
