namespace ConNuoc.Core
{
    /// <summary>CORE_MECHANICS §8: 1★ cleared · 2★ steps ≤ par + 3 · 3★ steps = par.</summary>
    public static class StarRating
    {
        public const int TwoStarSlack = 3;

        /// <summary>Stars for a cleared level. Unknown par (≤ 0) gives 1★.</summary>
        public static int For(int steps, int par)
        {
            if (par <= 0) return 1;
            if (steps <= par) return 3;
            if (steps <= par + TwoStarSlack) return 2;
            return 1;
        }
    }
}
