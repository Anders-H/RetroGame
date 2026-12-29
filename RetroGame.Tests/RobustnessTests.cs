using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Content;
using RetroGame.Scene;
using RetroGame.Sprites;
using RetroGame.Text;
using RetroGame.Tilemaps;
using RetroGame.RetroTextures;
using Xunit;
using Game = RetroGame.RetroGame;

namespace RetroGame.Tests;

[Collection("Graphics")]
public class RobustnessTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void InvalidTextDelayDoesNotLeavePendingText(int delay)
    {
        var text = new TextBlock();
        Assert.Throws<ArgumentOutOfRangeException>(() => text.AppendRows("hello", delay, false));
        Assert.True(text.IsReady);
    }

    [Theory]
    [InlineData("?/=;<>[]£↑←\"#$%&")]
    [InlineData("hello € world")]
    public void TextAcceptsPunctuationAndUnknownCharacters(string value)
    {
        var text = new TextBlock();
        text.SetText(0, 0, value);
        text.AppendRows(value, 1, false);
        for (ulong tick = 0; tick < 100; tick++) text.Act(tick);
        Assert.True(text.IsReady);
        Assert.Equal(Petscii.Question, PetsciiHelper.GetCharacter('€'));
        Assert.Equal(Petscii.Slash, PetsciiHelper.GetCharacter('/'));
        Assert.Equal(Petscii.EqualsTo, PetsciiHelper.GetCharacter('='));
    }

    [Fact]
    public void SceneAdditionsWaitUntilNextPass()
    {
        var scene = new TestScene();
        var added = new Actor();
        var first = new Actor();
        first.Update = () => { scene.AddToAutoUpdate(added); first.Update = null; };
        first.Render = () => { scene.AddToAutoDraw(added); first.Render = null; };
        scene.AddToAutoUpdate(first);
        scene.AddToAutoDraw(first);
        scene.Update(new GameTime(), 0);
        scene.Draw(new GameTime(), 0, null);
        Assert.Equal(0, added.Updates);
        Assert.Equal(0, added.Draws);
        scene.Update(new GameTime(), 1);
        scene.Draw(new GameTime(), 1, null);
        Assert.Equal(1, added.Updates);
        Assert.Equal(1, added.Draws);
    }

    [Fact]
    public void BatchQueuesChangesDuringBothPasses()
    {
        var batch = new Batch();
        var added = new Actor();
        var first = new Actor();
        var last = new Actor();
        first.Update = () => { batch.RemoveFirst(); batch.AppendLast(added); };
        batch.AppendLast(first);
        batch.AppendLast(last);
        batch.Act(0);
        Assert.Equal(1, last.Updates);
        Assert.Equal(0, added.Updates);
        Assert.Equal(2, batch.Count);
        last.Render = () => { batch.RemoveLast(); batch.InsertFirst(first); last.Render = null; };
        batch.Draw(null, 0);
        Assert.Equal(1, added.Draws);
        Assert.Equal(0, first.Draws);
        batch.Draw(null, 1);
        Assert.Equal(1, first.Draws);
        Assert.Equal(1, added.Draws);
    }

    [Theory]
    [InlineData(false, 96, 0, 0, 0, true)]
    [InlineData(false, 95, 0, 0, 0, false)]
    [InlineData(false, 1823, 1079, 319, 199, true)]
    [InlineData(false, 1824, 1079, 0, 0, false)]
    [InlineData(true, 960, 540, 160, 100, true)]
    public void MouseMappingUsesRenderedImage(bool border, int x, int y, int lx, int ly, bool inside)
    {
        var bounds = Game.GetDestinationBounds(1920, 1080, 320, 200, border);
        Assert.Equal(inside, Game.TryScreenToLogical(new Point(x, y), bounds, 320, 200, out var logical));
        Assert.Equal(new Point(lx, ly), logical);
    }

    [Fact]
    public void GraphicsInputsFailEarlyAndAnimationOwnsItsCells()
    {
        using var game = new Microsoft.Xna.Framework.Game();
        var manager = new GraphicsDeviceManager(game);
        manager.ApplyChanges();
        using var texture = new RetroTexture(game.GraphicsDevice, 4, 3, 2, 1);
        Assert.Throws<ArgumentException>(() => new CyclicSprite(texture, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CyclicSprite(texture, 1, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CyclicSprite(texture, 0, 0));
        var cells = new[] { 0, 1 };
        var sprite = new CyclicSprite(texture, 1, cells);
        cells[1] = 100;
        sprite.Act();
        Assert.Equal(1, sprite.CurrentCell);
        Assert.Throws<ArgumentOutOfRangeException>(() => sprite.AnimationTickDelay = -1);
        Assert.Throws<ArgumentNullException>(() => new Tilemap(null, 1, 1, 4, 3, 1, 1));
        Assert.Throws<ArgumentException>(() => new Tilemap(texture, 1, 1, 5, 3, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Tilemap(texture, 1, 1, 4, 3, 0, 1));
        var map = new Tilemap(texture, 1, 1, 4, 3, 1, 1) { Delay = 2 };
        map.Act(1);
        Assert.Equal(0, map.PixelOffsetX);
        map.Act(2);
        Assert.Equal(-1, map.PixelOffsetX);
        map.SetValue(0, 0, 1);
        Assert.Throws<ArgumentOutOfRangeException>(() => map.SetValue(0, 0, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => map.SetValue(0, 0, -1));
        Assert.Equal(1, map.GetExistingValue(0, 0));
        map.SetValue(0, 0, null);
        Assert.False(map.HasValue(0, 0));
        using var wrongSize = new Texture2D(game.GraphicsDevice, 3, 8);
        Assert.Throws<ArgumentException>(() => texture.SetData(wrongSize));
        using var content = new ContentManager(game.Services);
        Assert.Throws<ContentLoadException>(() => RetroTexture.LoadContent(game.GraphicsDevice, content, 4, 3, 2, "missing-test-resource"));
    }

    private sealed class TestScene() : Scene.Scene(null);
    private sealed class Actor : IBatchSprite
    {
        public bool IsAlive => true;
        public int Updates;
        public int Draws;
        public Action Update;
        public Action Render;
        public void Act(ulong ticks) { Updates++; Update?.Invoke(); }
        public void Draw(SpriteBatch batch, ulong ticks) { Draws++; Render?.Invoke(); }
    }
}
