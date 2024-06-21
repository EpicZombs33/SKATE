using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SkateLettersDataBase : MonoBehaviour
{
    public static List<LetterCard> letterCardList = new List<LetterCard>();

    void Awake()
    {
        letterCardList.Add(new LetterCard(0, Resources.Load<Sprite>("S")));
        letterCardList.Add(new LetterCard(1, Resources.Load<Sprite>("K")));
        letterCardList.Add(new LetterCard(2, Resources.Load<Sprite>("A")));
        letterCardList.Add(new LetterCard(3, Resources.Load<Sprite>("T")));
        letterCardList.Add(new LetterCard(4, Resources.Load<Sprite>("E")));
    }
}
