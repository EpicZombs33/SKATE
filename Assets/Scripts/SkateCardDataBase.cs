using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SkateCardDataBase : MonoBehaviour
{
    public static List<SkateCard> skateCardList = new List<SkateCard>();

    void Awake()
    {
        skateCardList.Add(new SkateCard(5, Resources.Load<Sprite>("Boardslide")));
        skateCardList.Add(new SkateCard(6, Resources.Load<Sprite>("HeelFlip")));
        skateCardList.Add(new SkateCard(7, Resources.Load<Sprite>("Impossible")));
        skateCardList.Add(new SkateCard(8, Resources.Load<Sprite>("KickFlip")));
        skateCardList.Add(new SkateCard(9, Resources.Load<Sprite>("Nose Manual")));
        skateCardList.Add(new SkateCard(10, Resources.Load<Sprite>("Ollie")));
        skateCardList.Add(new SkateCard(11, Resources.Load<Sprite>("Pop-Shove-It")));
        skateCardList.Add(new SkateCard(12, Resources.Load<Sprite>("Break The Law")));
        skateCardList.Add(new SkateCard(13, Resources.Load<Sprite>("SafeCard")));
        skateCardList.Add(new SkateCard(14, Resources.Load<Sprite>("Special Card +3")));
        skateCardList.Add(new SkateCard(15, Resources.Load<Sprite>("Granny Crossing")));
        skateCardList.Add(new SkateCard(16, Resources.Load<Sprite>("Gravel")));
        skateCardList.Add(new SkateCard(17, Resources.Load<Sprite>("Grocery Cart")));
        skateCardList.Add(new SkateCard(18, Resources.Load<Sprite>("Police")));
        skateCardList.Add(new SkateCard(19, Resources.Load<Sprite>("Work Zone")));
        skateCardList.Add(new SkateCard(20, Resources.Load<Sprite>("RecoveryOllie +1")));
        skateCardList.Add(new SkateCard(21, Resources.Load<Sprite>("RecoveryImpossible +2")));
        skateCardList.Add(new SkateCard(22, Resources.Load<Sprite>("RecoveryPop-Shove-It +2")));
    }
}
