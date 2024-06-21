using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[System.Serializable]

public class SkateCard 
{
    public int id;
    //public string cardName;
    //public int cost;
    //public int power;
    //public string cardDescription;
    public Sprite spriteImage;

    public SkateCard()
    {

    }

    public SkateCard(int Id, /*string CardName, int Cost, int Power, string CardDescription,*/ Sprite SpriteImage)
    {
        id = Id;
        //cardName = CardName;
        //cost = Cost;
        //power = Power;
        //cardDescription = CardDescription;
        spriteImage = SpriteImage;
    }
}
