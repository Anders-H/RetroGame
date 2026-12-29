using System;
using Microsoft.Xna.Framework.Graphics;
using RetroGame.RetroTextures;

namespace RetroGame.Sprites;

public class CyclicSprite : Sprite
{
    private long Tick { get; set; }
    private int[] Cells { get; }
    private int CurrentCellPointer { get; set; }
    public RetroTexture CurrentTexture { get; }
    private int _animationTickDelay;
    public int AnimationTickDelay
    {
        get => _animationTickDelay;
        set
        {
            if (value <= 0)
                throw new ArgumentOutOfRangeException(nameof(value));
            _animationTickDelay = value;
        }
    }
        
    public int CurrentCell =>
        Cells[CurrentCellPointer];
        
    public CyclicSprite(RetroTexture texture, int delay, params int[] cells)
    {
        if (texture == null)
            throw new ArgumentNullException(nameof(texture));
        if (cells == null)
            throw new ArgumentNullException(nameof(cells));
        if (cells.Length == 0)
            throw new ArgumentException("At least one cell is required.", nameof(cells));
        foreach (var cell in cells)
            if (cell < 0 || cell >= texture.CellCount)
                throw new ArgumentOutOfRangeException(nameof(cells));
        CurrentCellPointer = 0;
        Tick = 0;
        CurrentTexture = texture;
        AnimationTickDelay = delay;
        Cells = (int[])cells.Clone();
    }
        
    public void Act()
    {
        Tick++;

        if (Tick < AnimationTickDelay)
            return;

        Tick = 0;
        CurrentCellPointer++;

        if (CurrentCellPointer >= Cells.Length)
            CurrentCellPointer = 0;
    }
        
    public void Draw(SpriteBatch spriteBatch) =>
        Draw(spriteBatch, CurrentTexture, CurrentCell);
}