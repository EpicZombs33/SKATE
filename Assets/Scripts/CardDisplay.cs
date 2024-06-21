using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class CardDisplay : MonoBehaviour
{
    public List<SkateCard> cardDisplay = new List<SkateCard>();
    public int cardDisplayId;

    public int id;
    //public string cardName;
    //public int cost;
    //public int power;
    //public string cardDescription;
    public Sprite spriteImage;

    //public Text nameText;
    //public Text costText;
    //public Text powerText;
    //public Text cardDescriptionText;
    public Image artImage;

    public bool cardBack;
    public static bool staticCardback;

    public GameObject Hand;
    public int numberOfCardsInDeck;

    void Start()
    {
        numberOfCardsInDeck = PlayerDeck.deckSize;

        cardDisplay[0] = SkateCardDataBase.skateCardList[cardDisplayId];

        
    }

    void Update()
    {
        id = cardDisplay[0].id;
        //cardName = cardDisplay[0].cardName;
        //cost = cardDisplay[0].cost;
        //power = cardDisplay[0].power;
        //cardDescription = cardDisplay[0].cardDescription;
        spriteImage = cardDisplay[0].spriteImage;

        //nameText.text = "" + cardName;
        //costText.text = "" + cost;
        //powerText.text = "" + power;
        //cardDescriptionText.text = "" + cardDescription;
        artImage.sprite = spriteImage;

        Hand = GameObject.Find("Hand");
        if(this.transform.parent == Hand.transform.parent)
        {
            cardBack = false;
        }

        staticCardback = cardBack;

        if (this.tag == "Clone")
        {
            cardDisplay[0] = PlayerDeck.staticDeck[numberOfCardsInDeck - 1];
            numberOfCardsInDeck -= 1;
            PlayerDeck.deckSize -= 1;
            cardBack = false;
            this.tag = "Untagged";
        }
    }
}
