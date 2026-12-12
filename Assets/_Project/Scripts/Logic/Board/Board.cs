using System;
using System.Collections.Generic;

namespace Tide.Core
{
    /// <summary>Cell coordinate. x to the right, y up (y = 0 is the bottom row, where the tide starts).</summary>
    public readonly struct P : IEquatable<P>
    {
        public readonly int X, Y;
        public P(int x, int y) { X = x; Y = y; }
        public P Step(Dir d) => d switch
        {
            Dir.Up => new P(X, Y + 1),
            Dir.Down => new P(X, Y - 1),
            Dir.Left => new P(X - 1, Y),
            _ => new P(X + 1, Y),
        };
        public bool Equals(P o) => X == o.X && Y == o.Y;
        public override bool Equals(object obj) => obj is P o && Equals(o);
        public override int GetHashCode() => X * 397 ^ Y;
        public static bool operator ==(P a, P b) => a.Equals(b);
        public static bool operator !=(P a, P b) => !a.Equals(b);
        public override string ToString() => X + "," + Y;
        public static readonly P[] Neighbours4 = { new P(1, 0), new P(-1, 0), new P(0, 1), new P(0, -1) };
        public static P operator +(P a, P b) => new P(a.X + b.X, a.Y + b.Y);
    }

    public enum Dir { Down, Up, Left, Right }

    public static class DirExt
    {
        public static Dir Opposite(this Dir d) => d switch
        {
            Dir.Down => Dir.Up, Dir.Up => Dir.Down, Dir.Left => Dir.Right, _ => Dir.Left,
        };
    }

    public enum Special { None, LineH, LineV, Bomb, ColorBomb }

    public sealed class Tile
    {
        public readonly int Id;
        public int Color;
        public Special Special;
        public Tile(int id, int color) { Id = id; Color = color; }
    }

    /// <summary>What sits in a cell besides a tile. v1 slice: the giant clam (liquid source).</summary>
    public enum Fixture { None, Clam }

    public sealed class Cell
    {
        public bool Playable;
        public Tile Tile;
        public Fixture Fixture;
        /// <summary>Coral rock layers (0-3). A cell with rock holds no tile; each nearby clear or blast breaks one layer.</summary>
        public int Block;
        /// <summary>Id of the sunken treasure buried under this cell, or 0.</summary>
        public int Treasure;
        /// <summary>A cell a tile can be in (playable and not occupied by a fixed object or rock).</summary>
        public bool Holds => Playable && Fixture == Fixture.None && Block == 0;
    }

    /// <summary>A sunken treasure under coral rock. Found when every cell it covers is free of rock.</summary>
    public sealed class Treasure
    {
        public int Id;
        public string Kind;
        public readonly List<P> Cells = new List<P>();
        public bool Found;
    }

    public sealed class Board
    {
        public readonly int W, H;
        public readonly int Colors;
        readonly Cell[,] _cells;
        int _nextTileId = 1;

        public Board(int w, int h, int colors)
        {
            if (w < 1 || h < 1) throw new ArgumentException("board size");
            if (colors < 3 || colors > 6) throw new ArgumentException("colors must be 3..6");
            W = w; H = h; Colors = colors;
            _cells = new Cell[w, h];
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                    _cells[x, y] = new Cell { Playable = true };
        }

        public bool In(P p) => p.X >= 0 && p.Y >= 0 && p.X < W && p.Y < H;
        public Cell this[P p] => _cells[p.X, p.Y];
        public Cell At(int x, int y) => _cells[x, y];
        public Tile TileAt(P p) => In(p) ? _cells[p.X, p.Y].Tile : null;

        public Tile NewTile(int color) => new Tile(_nextTileId++, color);

        public IEnumerable<P> All()
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    yield return new P(x, y);
        }
    }
}
