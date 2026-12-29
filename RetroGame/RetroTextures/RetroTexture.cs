using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace RetroGame.RetroTextures;

public class RetroTexture : Texture2D
{
    private readonly int[] _precalcX;
    private readonly int[] _precalcY;
    public int CellWidth { get; }
    public int CellHeight { get; }
    public int CellCount { get; }
    public int CellCountX { get; }
    public int CellCountY { get; }

    public RetroTexture(GraphicsDevice graphicsDevice, Point cellSize, int cellCountX, int cellCountY) : this(graphicsDevice, cellSize.X, cellSize.Y, cellCountX, cellCountY)
    {
    }
        
    public RetroTexture(GraphicsDevice graphicsDevice, int cellWidth, int cellHeight, int cellCountX, int cellCountY) : base(graphicsDevice, cellWidth*cellCountX, cellHeight*cellCountY)
    {
        CellWidth = cellWidth;
        CellHeight = cellHeight;
        CellCountX = cellCountX;
        CellCountY = cellCountY;
        CellCount = cellCountX*cellCountY;
        _precalcX = new int[CellCount];
        _precalcY = new int[CellCount];

        var x = 0;
        var y = 0;

        for (var i = 0; i < CellCount; i++)
        {
            _precalcX[i] = x * CellWidth;
            _precalcY[i] = y * CellHeight;
            x++;

            if (x >= CellCountX)
            {
                x = 0;
                y++;
            }
        }
    }
        
    public static RetroTexture ScaffoldSimpleTexture(GraphicsDevice graphicsDevice, int width, int height, Color color) =>
        ScaffoldTextureCells(graphicsDevice, width, height, 1, color);
        
    public static RetroTexture ScaffoldTextureCells(GraphicsDevice graphicsDevice, int cellWidth, int cellHeight, int cellCount, Color color)
    {
        var size = cellWidth*cellCount*cellHeight;
        var pixels = new Color[size];

        for (var i = 0; i < pixels.Length; i++)
            pixels[i] = color;

        var texture = new RetroTexture(graphicsDevice, cellWidth, cellHeight, cellCount, 1);
        texture.SetData(pixels);
        return texture;
    }

    public void PlotCell(RetroTexture targetTexture, int cellIndex, ColorPalette background, string pixelData)
    {
        var bitmap = new Bitmap(targetTexture.CellWidth, targetTexture.CellHeight, background);
        bitmap.SetPixels(pixelData);
        PlotCell(targetTexture, cellIndex, bitmap);
    }
        
    public static void PlotCell(RetroTexture targetTexture, int cellIndex, Bitmap bitmap)
    {
        if (targetTexture == null)
            throw new ArgumentNullException(nameof(targetTexture));
        if (bitmap == null)
            throw new ArgumentNullException(nameof(bitmap));
        var bounds = targetTexture.GetCellBounds(cellIndex);

        if (bitmap.Width != bounds.Width || bitmap.Height != bounds.Height)
            throw new ArgumentException("Bitmap dimensions must match the texture cell.", nameof(bitmap));

        var pixels = new Color[bounds.Width * bounds.Height];
        var hasTransparentPixels = false;

        for (var y = 0; y < bitmap.Height; y++)
            for (var x = 0; x < bitmap.Width; x++)
            {
                var color = bitmap.GetPixel(x, y);
                pixels[y * bitmap.Width + x] = color;
                hasTransparentPixels |= color.A == 0;
            }

        if (hasTransparentPixels)
        {
            targetTexture.GetData(0, bounds, pixels, 0, pixels.Length);

            for (var y = 0; y < bitmap.Height; y++)
                for (var x = 0; x < bitmap.Width; x++)
                {
                    var color = bitmap.GetPixel(x, y);

                    if (color.A > 0)
                        pixels[y * bitmap.Width + x] = color;
                }
        }
        targetTexture.SetData(0, bounds, pixels, 0, pixels.Length);
    }

    public Rectangle GetCellBounds(int cellIndex)
    {
        if (cellIndex < 0 || cellIndex >= CellCount)
            throw new ArgumentOutOfRangeException(nameof(cellIndex));
        return new Rectangle(_precalcX[cellIndex], _precalcY[cellIndex], CellWidth, CellHeight);
    }

    public void SetData(Texture2D source)
    {
        if (source == null)
            throw new ArgumentNullException(nameof(source));
        if (source.Width != Width || source.Height != Height)
            throw new ArgumentException("Source dimensions must match the destination texture.", nameof(source));
        var data = new Color[source.Width * source.Height];
        source.GetData(data);
        SetData(data);
    }

    public static RetroTexture LoadContent(GraphicsDevice graphicsDevice, ContentManager content, int cellWidth, int cellHeight, int cellCount, string resourceName) =>
        LoadContent(graphicsDevice, content, cellWidth, cellHeight, cellCount, 1, resourceName);

    /// <summary>Creates a texture owned by the caller, which must dispose it.
    /// The source texture remains owned by the content manager.</summary>
    public static RetroTexture LoadContent(GraphicsDevice graphicsDevice, ContentManager content, int cellWidth, int cellHeight, int cellCountX, int cellCountY, string resourceName)
    {
        var result = new RetroTexture(graphicsDevice, cellWidth, cellHeight, cellCountX, cellCountY);
        try
        {
            result.SetData(content.Load<Texture2D>(resourceName));
            return result;
        }
        catch
        {
            result.Dispose();
            throw;
        }
    }

    public void Draw(SpriteBatch spriteBatch, int cellIndex, int x, int y) =>
        spriteBatch.Draw(this, new Vector2(x, y), GetCellBounds(cellIndex), Color.White);
        
    public void Draw(SpriteBatch spriteBatch, int cellIndex, int x, int y, Color color) =>
        spriteBatch.Draw(this, new Vector2(x, y), GetCellBounds(cellIndex), color);
            
    public void Draw(SpriteBatch spriteBatch, int cellIndex, int x, int y, ColorPalette color) =>
        spriteBatch.Draw(
            this,
            new Vector2(x, y),
            GetCellBounds(cellIndex),
            ColorPaletteHelper.GetColor(color)
        );

    public void Draw(SpriteBatch spriteBatch, int cellIndex, int x, int y, Flip flip)
    {
        var pos = new Rectangle(x, y, CellWidth, CellHeight);
        var rect = GetCellBounds(cellIndex);
        SpriteEffects effect;

        switch (flip)
        {
            case Flip.DoNotFlip:
                effect = SpriteEffects.None;
                break;
            case Flip.FlipLeftRight:
                effect = SpriteEffects.FlipHorizontally;
                break;
            case Flip.FlipUpDown:
                effect = SpriteEffects.FlipVertically;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(flip), flip, null);
        }

        spriteBatch.Draw(this, pos, rect, Color.White, 0, new Vector2(0, 0), effect, 0f);
    }

    public void DrawPart(SpriteBatch spriteBatch, int sourceX, int sourceY, int sourceWidth, int sourceHeight, int destinationX, int destinationY)
    {
        if (sourceWidth > 0 && sourceHeight > 0)
            spriteBatch.Draw(this, new Vector2(destinationX, destinationY), new Rectangle(sourceX, sourceY, sourceWidth, sourceHeight), Color.White);
    }

    public void DrawPart(SpriteBatch spriteBatch, Rectangle source, Vector2 destination)
    {
        if (source.Width > 0 && source.Height > 0)
            spriteBatch.Draw(this, destination, source, Color.White);
    }
}
