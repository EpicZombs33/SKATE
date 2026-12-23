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

    // Names that fit the skater: girls get a girl's or a neutral name, guys a guy's or a neutral name.
    public static readonly string[] GirlNames =
        { "Shred Betty", "Pop Shove Pam", "Rad Rhonda", "Grind Gina", "Vert Vicky", "Ramp Rosie" };
    public static readonly string[] GuyNames =
        { "Nollie Nate", "Wheelie Wes", "Coping Cody", "Truck Norris", "Tre Flip Trey", "Concrete Carl", "Bonk Boi" };
    public static readonly string[] NeutralNames =
        { "Kickflip Kid", "Rail Rat", "Grip Goblin", "Ollie Oop", "Sk8 Dawg", "Bail Boss",
          "Curb Crusher", "Gnar Gnar", "Bowl Bandit", "Slam Sam" };

    static readonly HashSet<string> GirlAvatars = new HashSet<string> { "beanie", "helmet", "afro", "bandanagirl" };
    public static bool IsGirl(int avatar) =>
        avatar >= 0 && avatar < Avatars.Length && GirlAvatars.Contains(Avatars[avatar]);

    /// <summary>A name for an AI with this avatar that nobody in `used` has yet.</summary>
    public static string NameFor(int avatar, ICollection<string> used)
    {
        // named skaters always go by their own name
        if (avatar >= 0 && avatar < Avatars.Length && Avatars[avatar] == "juicy" && !used.Contains("Juicy Jesse")) return "Juicy Jesse";
        var gendered = new List<string>();
        foreach (string n in IsGirl(avatar) ? GirlNames : GuyNames) if (!used.Contains(n)) gendered.Add(n);
        var neutral = new List<string>();
        foreach (string n in NeutralNames) if (!used.Contains(n)) neutral.Add(n);
        var pool = (gendered.Count > 0 && (neutral.Count == 0 || Random.value < 0.6f)) ? gendered : neutral;
        if (pool.Count == 0) return "Skater " + (used.Count + 1);
        return pool[Random.Range(0, pool.Count)];
    }

    // matches the avatar_<name>.png files in Assets/Sprites/Avatars
    public static readonly string[] Avatars = { "beanie", "helmet", "mohawk", "snapback", "afro", "bandana", "bandanagirl", "headphones", "juicy" };   // new skaters go on the END (saved picks are indexes)

    /// <summary>
    /// The picture for avatar i: from the scene's list when it has it, otherwise from
    /// Resources/Tour (the two newest skaters are only there).
    /// </summary>
    public static Sprite AvatarSprite(int i, Sprite[] sceneList)
    {
        if (i < 0 || i >= Avatars.Length) return null;
        if (sceneList != null && i < sceneList.Length && sceneList[i] != null) return sceneList[i];
        return Resources.Load<Sprite>("Tour/avatar_" + Avatars[i]);
    }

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
