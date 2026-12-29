using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;
using RetroGame.Scene;

namespace RetroGame.Sprites;

public class Batch : ISceneActor
{
    private List<IBatchSprite> Sprites { get; } = new List<IBatchSprite>();
        
    private readonly Queue<Action> _pendingChanges = new();
    private int _iterationDepth;

    private void Change(Action change)
    {
        if (_iterationDepth > 0)
            _pendingChanges.Enqueue(change);
        else
            change();
    }

    private void EndIteration()
    {
        if (--_iterationDepth == 0)
            while (_pendingChanges.Count > 0)
                _pendingChanges.Dequeue()();
    }

    public void InsertFirst(IBatchSprite sprite) =>
        Change(() => Sprites.Insert(0, sprite));
        
    public void AppendLast(IBatchSprite sprite) =>
        Change(() => Sprites.Add(sprite));
        
    public void RemoveFirst() =>
        Change(() => { if (Sprites.Count > 0) Sprites.RemoveAt(0); });
        
    public void RemoveLast() =>
        Change(() => { if (Sprites.Count > 0) Sprites.RemoveAt(Sprites.Count - 1); });
        
    public int Count =>
        Sprites.Count;
        
    public void Act(ulong ticks)
    {
        _iterationDepth++;
        try
        {
            foreach (var sprite in Sprites)
                if (sprite.IsAlive)
                    sprite.Act(ticks);
        }
        finally
        {
            EndIteration();
        }

        // RemoveAll preserves the relative order of surviving sprites.
        Sprites.RemoveAll(static sprite => !sprite.IsAlive);
    }

    public void Draw(SpriteBatch spriteBatch, ulong ticks)
    {
        _iterationDepth++;
        try
        {
            foreach (var sprite in Sprites)
                if (sprite.IsAlive)
                    sprite.Draw(spriteBatch, ticks);
        }
        finally
        {
            EndIteration();
        }
    }
}
