using Microsoft.Xna.Framework;
using RetroGame.RetroTextures;
using RetroGame.Sprites;
using RetroGame.Tilemaps;
using Microsoft.Xna.Framework.Graphics;
using Xunit;
using RetroGame.Text;

namespace RetroGame.Tests;

[Collection("Graphics")]
public class GraphicsTests
{
    [Fact]
    public void EmbeddedFontRendersWithoutClientContentAndIsDisposedWithDevice()
    {
        Texture2D font;
        using (var game = new Game())
        {
            var manager = new GraphicsDeviceManager(game);
            manager.ApplyChanges();
            var device = game.GraphicsDevice;
            font = EmbeddedFont.GetTexture(device);
            Assert.Same(font, EmbeddedFont.GetTexture(device));

            using var stream = typeof(TextBlock).Assembly.GetManifestResourceStream("RetroGame.Font.png");
            Assert.NotNull(stream);
            using var raw = Texture2D.FromStream(device, stream);
            var expected = new Color[raw.Width * raw.Height];
            raw.GetData(expected);
            var actual = new Color[expected.Length];
            font.GetData(actual);
            for (var i = 0; i < expected.Length; i++)
            {
                var pixel = expected[i];
                var color = pixel == Color.Magenta ? Color.Transparent : Color.FromNonPremultiplied(pixel.ToVector4());
                Assert.Equal(color, actual[i]);
            }
            Assert.Contains(actual, pixel => pixel.A == 0);
            Assert.Contains(actual, pixel => pixel.A == 255);

            using var target = new RenderTarget2D(device, 48, 16);
            using var batch = new SpriteBatch(device);
            var text = new TextBlock(6, 1, CharacterSet.Lowercase) { DrawOffsetY = 8 };
            text.SetText(0, 0, "aåäöÅÖ");
            device.SetRenderTarget(target);
            device.Clear(Color.Blue);
            batch.Begin(samplerState: SamplerState.PointClamp);
            text.DirectDraw(batch, 0, 0, "aåäöÅÖ", Color.White);
            text.Draw(batch, Color.White);
            batch.End();
            device.SetRenderTarget(null);
            var rendered = new Color[48 * 16];
            target.GetData(rendered);
            Assert.Equal(rendered.Take(48 * 8), rendered.Skip(48 * 8));
            Assert.Contains(rendered, pixel => pixel == Color.Blue);
            Assert.Contains(rendered, pixel => pixel != Color.Blue);
        }
        Assert.True(font.IsDisposed);
    }

    [Fact]
    public void FontProcessingPreservesColorKeyAndPremultipliesPartialAlpha()
    {
        byte[] pixels = [255, 0, 255, 255, 200, 100, 50, 128, 255, 255, 255, 0];
        EmbeddedFont.ProcessPixels(pixels);
        Assert.Equal(new byte[] { 0, 0, 0, 0, 100, 50, 25, 128, 0, 0, 0, 0 }, pixels);
    }

    [Fact]
    public void CellTransfersAndCollisionZonesUseTheSelectedAtlasCell()
    {
        // ApplyChanges creates the device without starting the interactive game loop.
        using var game = new Game();
        var manager = new GraphicsDeviceManager(game);
        manager.ApplyChanges();
        var device = game.GraphicsDevice;

        using var atlas = new RetroTexture(device, 4, 3, 2, 2);
        var original = Enumerable.Repeat(Color.Blue, atlas.Width * atlas.Height).ToArray();
        atlas.SetData(original);
        Assert.Equal(new Rectangle(4, 3, 4, 3), atlas.GetCellBounds(3));
        var bitmap = new Bitmap(4, 3, Color.Red);
        bitmap.SetPixel(1, 1, Color.Transparent);
        RetroTexture.PlotCell(atlas, 3, bitmap);
        var actual = new Color[original.Length];
        atlas.GetData(actual);
        for (var y = 0; y < atlas.Height; y++)
            for (var x = 0; x < atlas.Width; x++)
            {
                var painted = x >= 4 && y >= 3 && !(x == 5 && y == 4);
                Assert.Equal(painted ? Color.Red : Color.Blue, actual[y * atlas.Width + x]);
            }

        // Opaque writes take the path without a GPU readback.
        RetroTexture.PlotCell(atlas, 2, new Bitmap(4, 3, Color.Green));
        atlas.GetData(actual);
        Assert.Equal(Color.Green, actual[3 * atlas.Width]);
        Assert.Equal(Color.Blue, actual[0]);
        Assert.Throws<ArgumentOutOfRangeException>(() => atlas.GetCellBounds(4));
        Assert.Throws<ArgumentException>(() =>
            RetroTexture.PlotCell(atlas, 0, new Bitmap(1, 1, Color.White)));

        using var target = new RenderTarget2D(device, 20, 15);
        using var batch = new SpriteBatch(device);
        var map = new Tilemap(atlas, 1, 1, 4, 3, 5, 5)
        {
            Repeat = true, TileOffsetX = -5, TileOffsetY = -7, SpeedX = 0
        };
        map.SetValue(0, 0, 2);
        device.SetRenderTarget(target);
        device.Clear(Color.Black);
        batch.Begin(samplerState: SamplerState.PointClamp);
        map.Draw(batch, 0);
        batch.End();
        device.SetRenderTarget(null);
        var rendered = new Color[20 * 15];
        target.GetData(rendered);
        Assert.All(rendered, color => Assert.Equal(Color.Green, color));

        using var collision = new CollisionTexture(device, 4, 3, 3, 1);
        collision.AddCollision(1, 0, 0, 4, 3);
        collision.AddCollision(2, 0, 0, 4, 3);
        var first = new CollisionSprite(collision, 2);
        var second = new CollisionSprite(collision, 1);
        Assert.True(first.Intersects(second));
        second.X = 4;
        Assert.False(first.Intersects(second));
        second.X = 3;
        Assert.True(first.Intersects(second));
        first.X = 20;
        Assert.False(first.Intersects(second));
        Assert.True(collision.Intersects(2, new Point(20, 10),
            new[] { new Rectangle(0, 0, 1, 1) }, new Point(21, 11)));
        Assert.Throws<ArgumentException>(() => new CollisionSprite(collision));
    }
}
