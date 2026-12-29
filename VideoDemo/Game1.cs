#nullable enable
using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Media;
using RetroGame;
using RetroGame.Scene;

namespace VideoDemo;

public class Game1 : RetroGame.RetroGame
{
    public static VideoPlayer Player { get; private set; } = null!;
    public static Video? Video { get; set; }

    public Game1() : base(640, 400, RetroDisplayMode.Windowed)
    {
    }

    protected override void LoadContent()
    {
        Player = new VideoPlayer { IsLooped = false };
        Video = Content.Load<Video>("havet-logo");
        Player.Play(Video);
        CurrentScene = new VideoScene(this);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            Player?.Dispose();
        base.Dispose(disposing);
    }
}

public class VideoScene : Scene
{
    private bool _hasVideoFrame;
    public VideoScene(RetroGame.RetroGame parent) : base(parent)
    {
    }

    public override void Update(GameTime gameTime, ulong ticks)
    {
        if (Game1.Player.State == MediaState.Stopped)
        {
            Exit();
        }
    }

    public override void Draw(GameTime gameTime, ulong ticks, SpriteBatch spriteBatch)
    {
        if (Game1.Player.State != MediaState.Stopped)
        {
            Texture2D videoTexture;
            try
            {
                videoTexture = Game1.Player.GetTexture();
                _hasVideoFrame = true;
            }
            catch (InvalidOperationException) when (!_hasVideoFrame)
            {
                // MonoGame 3.8.0 throws until the decoder supplies its first frame.
                return;
            }

            spriteBatch.Draw(
                videoTexture,
                new Rectangle(0, 0,
                    640,
                    400),
                Color.White);
        }
        base.Draw(gameTime, ticks, spriteBatch);
    }
}