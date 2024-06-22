using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class LetterCardDisplay : MonoBehaviour
{
    public List<LetterCard> cardDisplay = new List<LetterCard>();
    public int cardDisplayId;

    public int id;
    public Sprite letterImage;
    //public Image artImage;

    public bool cardBack;
    public static bool staticCardback;

    public GameObject Health;
    public int numberOfCardsInLetterDeck;

    void Start()
    {
        numberOfCardsInLetterDeck = LetterDeck.deckSize;

        cardDisplay[0] = SkateLettersDataBase.letterCardList[cardDisplayId];

        
    }

    void Update()
    {
        id = cardDisplay[0].id;
        letterImage = cardDisplay[0].letterImage;
        //artImage.sprite = letterImage;

        Health = GameObject.Find("Letter Health Panel");
        if(this.transform.parent == Health.transform.parent)
        {
            cardBack = false;
        }

        staticCardback = cardBack;

        if (this.tag == "LetterHealth")
        {
            cardDisplay[0] = LetterDeck.staticDeck[numberOfCardsInLetterDeck - 1];
            numberOfCardsInLetterDeck -= 1;
            LetterDeck.deckSize -= 1;
            cardBack = false;
            this.tag = "Untagged";
        }
    }
}
