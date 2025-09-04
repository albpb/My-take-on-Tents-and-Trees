using System;
using UnityEngine;

public static class Utilities
{
    private static (int, int)[] directions = { (-1, 0), (0,-1), (0, 1), (1, 0) };


   public static (int, int)[] getShuffledDirections(int seed)
    {
        System.Random rng = new System.Random(seed);

        for (int i = directions.Length - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (int, int) temp = directions[i];
            directions[i] = directions[j];
            directions[j] = temp;

        }
        return directions;
    }


}
