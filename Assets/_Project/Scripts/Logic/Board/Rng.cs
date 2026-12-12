namespace Tide.Core
{
    /// <summary>Seeded xorshift32. The only source of randomness in the game logic, so a level replays identically.</summary>
    public sealed class Rng
    {
        uint _s;
        public Rng(int seed) { _s = (uint)seed * 2654435761u; if (_s == 0) _s = 0x9E3779B9u; }

        public uint NextU()
        {
            _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5;
            return _s;
        }

        /// <summary>0 .. max-1.</summary>
        public int Next(int max) => max <= 1 ? 0 : (int)(NextU() % (uint)max);
    }
}
