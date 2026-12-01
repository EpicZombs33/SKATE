using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Random skater nicknames and avatars for the AI players, picked fresh every game.
/// No two AIs in the same game share a name or an avatar.
/// </summary>
public static class AINames
{
    public static readonly string[] Nicknames =
    {
        "Kickflip Kid", "Rail Rat", "Grip Goblin", "Ollie Oop", "Sk8 Dawg",
        "Bail Boss", "Curb Crusher", "Nollie Nate", "Wheelie Wes", "Shred Betty",
        "Pop Shove Pam", "Gnar Gnar", "Coping Cody", "Bowl Bandit", "Truck Norris",
        "Slam Sam", "Rad Rhonda", "Tre Flip Trey", "Concrete Carl", "Bonk Boi"
    };

    // matches the avatar_<name>.png files in Assets/Sprites/Avatars
    public static readonly string[] Avatars = { "beanie", "helmet", "mohawk", "snapback", "afro", "bandana" };

    /// <summary>Picks `count` different items at random from the list.</summary>
    public static List<int> PickDifferent(int listLength, int count)
    {
        var pool = new List<int>();
        for (int i = 0; i < listLength; i++) pool.Add(i);
        var picked = new List<int>();
        for (int i = 0; i < count && pool.Count > 0; i++)
        {
            int k = Random.Range(0, pool.Count);
            picked.Add(pool[k]);
            pool.RemoveAt(k);
        }
        return picked;
    }
}
