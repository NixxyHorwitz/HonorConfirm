namespace HonorConfirm
{
    /// <summary>The game's name hash (lowercase Jenkins one-at-a-time), without needing a native call.</summary>
    public static class GameHash
    {
        public static uint Of(string name)
        {
            uint hash = 0;
            unchecked
            {
                foreach (char c in name.ToLowerInvariant())
                {
                    hash += c;
                    hash += hash << 10;
                    hash ^= hash >> 6;
                }
                hash += hash << 3;
                hash ^= hash >> 11;
                hash += hash << 15;
            }
            return hash;
        }
    }
}
