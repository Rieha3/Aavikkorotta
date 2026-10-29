using System.Collections.Generic;
using System.Linq;
using System;


public static class ListExtensions
{
    static Random rnd;
    public static IList<T> Shuffle<T>(this IList<T> list)
    {
        if(rnd  == null)
            rnd = new Random();

        int count = list.Count;
        while (count > 1)
        {
            --count;
            int index = rnd.Next(count + 1);
            (list[index], list[count]) = (list[count], list[index]);
        }
        return list;
    }
}
