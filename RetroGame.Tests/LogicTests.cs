using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RetroGame.HighScore;
using RetroGame.Input;
using RetroGame.Scene;
using RetroGame.Sprites;
using RetroGame.Text;
using RetroGame.Tilemaps;
using System.Reflection;
using System.Runtime.CompilerServices;
using Xunit;
using Game = RetroGame.RetroGame;

namespace RetroGame.Tests;

public class LogicTests
{
    [Theory]
    [InlineData(0, 12, 1)]
    [InlineData(11, 12, 12)]
    [InlineData(12, 12, 12)]
    [InlineData(13, 12, 12)]
    [InlineData(0, 201, 2)]
    [InlineData(0, 301, 3)]
    [InlineData(0, 401, 4)]
    [InlineData(0, 501, 5)]
    [InlineData(int.MinValue, int.MaxValue, int.MinValue + 5)]
    [InlineData(int.MaxValue, int.MinValue, int.MaxValue - 5)]
    public void ScoreMovesTowardTargetWithoutOverflow(int current, int target, int expected) =>
        Assert.Equal(expected, IngameScene.NextDisplayScore(current, target));

    [Theory]
    [InlineData(0, 12)]
    [InlineData(1000, -12)]
    [InlineData(0, 1001)]
    public void ScoreReachesTargetAndStaysThere(int current, int target)
    {
        for (var i = 0; i < 2000; i++)
        {
            var next = IngameScene.NextDisplayScore(current, target);
            Assert.True(Math.Abs((long)target - next) <= Math.Abs((long)target - current));
            current = next;
        }
        Assert.Equal(target, current);
        Assert.Equal(target, IngameScene.NextDisplayScore(current, target));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    [InlineData(-33)]
    [InlineData(33)]
    [InlineData(-1000)]
    [InlineData(1000)]
    public void ScrollingPreservesAllMovementInBothAxes(int speed)
    {
        var pixelX = 0;
        var pixelY = 0;
        var tileX = 0;
        var tileY = 0;
        for (var tick = 0; tick < 10; tick++)
        {
            (pixelX, tileX) = Tilemap.ScrollAxis(pixelX, tileX, speed, 32, 3, false);
            (pixelY, tileY) = Tilemap.ScrollAxis(pixelY, tileY, -speed, 16, 4, false);
        }
        Assert.Equal(speed * 10, pixelX - tileX * 32);
        Assert.Equal(-speed * 10, pixelY - tileY * 16);
        Assert.InRange(pixelX, -31, 0);
        Assert.InRange(pixelY, -15, 0);
    }

    [Fact]
    public void RepeatedScrollingWrapsMultipleTurns()
    {
        var (pixelX, tileX) = Tilemap.ScrollAxis(0, 0, 1000, 32, 3, true);
        var (pixelY, tileY) = Tilemap.ScrollAxis(0, 0, -1000, 16, 4, true);
        Assert.InRange(tileX, 0, 2);
        Assert.InRange(tileY, 0, 3);
        Assert.Equal(0, (pixelX - tileX * 32 - 1000) % 96);
        Assert.Equal(0, (pixelY - tileY * 16 + 1000) % 64);
    }

    [Theory]
    [InlineData(CharacterSet.Uppercase, Petscii.Å, 0)]
    [InlineData(CharacterSet.UppercaseInverted, Petscii.Ä, 8)]
    [InlineData(CharacterSet.Lowercase, Petscii.Å, 24)]
    [InlineData(CharacterSet.LowercaseInverted, Petscii.Ö, 40)]
    [InlineData(CharacterSet.Lowercase, Petscii.ShiftÖ, 16)]
    public void SwedishCharactersHaveSharedAtlasCoordinates(CharacterSet set, Petscii character, int y) =>
        Assert.Equal(new Rectangle(256, y, 8, 8), new TextBlock(set).GetCharacterBounds(character));

    [Fact]
    public void EqualHighScoreIsRetainedAndListAlwaysHasFifteenEntries()
    {
        var list = new HighScoreList(320, 200, false, false);
        Assert.True(list.TryAdd(100, "new"));
        var strings = list.GetStrings();
        Assert.Equal(15, strings.Count);
        Assert.StartsWith("new", strings[strings.Count - 1]);
        Assert.EndsWith("100", strings[strings.Count - 1]);
        Assert.False(list.TryAdd(99, "low"));
        Assert.Equal(strings, list.GetStrings());
        strings.Clear();
        Assert.Equal(15, list.GetStrings().Count);
    }

    [Fact]
    public void HighScoresRemainSortedAndRejectNonQualifyingEdits()
    {
        var list = new HighScoreList(320, 200, false, false);
        list.Add(1600, "top");
        Assert.StartsWith("top", list.GetStrings()[0]);
        Assert.False(list.Qualify(100));
        list.BeginEdit(100);
        Assert.False(list.StillEditing);
        Assert.DoesNotContain(list.GetStrings(), row => row.StartsWith("   "));
    }

    [Fact]
    public void EditTargetsNewEntryEvenWhenOtherBlankEntriesExist()
    {
        var list = new HighScoreList(320, 200, false, false);
        list.AddNew(1000);
        list.BeginEdit(200);
        Press(list, Keys.A);
        Press(list, Keys.B);
        Press(list, Keys.C);
        Assert.False(list.StillEditing);
        Assert.Equal("abc", list.TypedName);
        Assert.Contains(list.GetStrings(), row => row.StartsWith("abc") && row.EndsWith("200"));
        Assert.Contains(list.GetStrings(), row => row.StartsWith("   ") && row.EndsWith("1000"));
    }

    private static void Press(HighScoreList list, Keys key)
    {
        // Supply input snapshots without polling native keyboard/gamepad APIs.
        var keyboard = (KeyboardStateChecker)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(KeyboardStateChecker));
        typeof(KeyboardStateChecker).GetProperty("KeyboardState", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(keyboard, new KeyboardState(key));
        list.Edit(keyboard);
    }

    [Fact]
    public void BatchRemovesEveryDeadSpriteAndPreservesSurvivorOrder()
    {
        var calls = new List<int>();
        var batch = new Batch();
        batch.AppendLast(new TestSprite(0, calls) { IsAlive = false });
        batch.AppendLast(new TestSprite(1, calls));
        batch.AppendLast(new TestSprite(2, calls) { DieWhenActing = true });
        batch.AppendLast(new TestSprite(3, calls));
        batch.AppendLast(new TestSprite(4, calls) { IsAlive = false });
        batch.Act(0);
        Assert.Equal(new[] { 1, 2, 3 }, calls);
        Assert.Equal(2, batch.Count);
        calls.Clear();
        batch.Draw(null, 0);
        Assert.Equal(new[] { 1, 3 }, calls);
    }

    [Fact]
    public void SceneTransitionBeginsOnceAndDoesNotAdvanceNewScene()
    {
        // Scene selection only needs the managed property, not a native Game window.
        var game = (Game)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Game));
        var first = new TestScene(game);
        var second = new TestScene(game);
        game.CurrentScene = first;
        game.CurrentScene = first;
        Assert.Equal(1, first.Begins);
        first.OnUpdate = () => game.CurrentScene = second;
        var updating = game.CurrentScene;
        updating.Advance(new GameTime());
        Assert.Same(second, game.CurrentScene);
        Assert.Equal(1UL, first.Ticks);
        Assert.Equal(0UL, second.Ticks);
        Assert.Equal(1, second.Begins);
        game.CurrentScene = null;
    }

    [Theory]
    [InlineData(false, 0, 0, 320, 200)]
    [InlineData(true, 16, 10, 288, 180)]
    public void BorderInsetsImageAndKeepsAspectRatio(bool border, int x, int y, int width, int height) =>
        Assert.Equal(new Rectangle(x, y, width, height),
            Game.GetDestinationBounds(320, 200, 320, 200, border));

    [Fact]
    public void WidescreenOutputCentersUnstretchedImage() =>
        Assert.Equal(new Rectangle(96, 0, 1728, 1080),
            Game.GetDestinationBounds(1920, 1080, 320, 200, false));

    private sealed class TestSprite(int id, List<int> calls) : IBatchSprite
    {
        public bool IsAlive { get; set; } = true;
        public bool DieWhenActing { get; set; }
        public void Act(ulong ticks)
        {
            calls.Add(id);
            if (DieWhenActing)
                IsAlive = false;
        }
        public void Draw(SpriteBatch batch, ulong ticks) => calls.Add(id);
    }

    private sealed class TestScene(Game game) : Scene.Scene(game)
    {
        public int Begins { get; private set; }
        public Action OnUpdate { get; set; }
        public override void BeginScene() => Begins++;
        public override void Update(GameTime time, ulong ticks) => OnUpdate?.Invoke();
    }
}
