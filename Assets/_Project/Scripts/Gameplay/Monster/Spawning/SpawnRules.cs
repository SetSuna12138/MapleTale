namespace Game.Gameplay.Combat
{
    public static class SpawnRules
    {
        // A stable sequence across editor preview and host simulation. No global RNG state.
        public static double Sample(int index, int radix)
        {
            if (radix < 2) throw new System.ArgumentOutOfRangeException(nameof(radix));
            double result = 0, weight = 1d / radix;
            while (index > 0)
            {
                result += index % radix * weight;
                index /= radix;
                weight /= radix;
            }
            return result;
        }

        public static bool Separated(float distanceSquared, float spacing, float otherSpacing)
        {
            float minimum = System.Math.Max(spacing, otherSpacing);
            return distanceSquared >= minimum * minimum;
        }
    }
}
