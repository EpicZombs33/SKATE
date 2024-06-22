using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LetterDeck : MonoBehaviour
{
    public List<LetterCard> container = new List<LetterCard>();
    public int x;
    public static int deckSize;
    public List<LetterCard> deck = new List<LetterCard>();
    public static List<LetterCard> staticDeck = new List<LetterCard>();

    

    // public GameObject cardInDeck1;
    // public GameObject cardInDeck2;
    // public GameObject cardInDeck3;
    // public GameObject cardInDeck4;

    public GameObject CardToHealth;
    public GameObject[] Clones;
    public GameObject Health;
    

    // Start is called before the first frame update
    void Start()
    {
        staticDeck = deck;

        x = 0;
        deckSize = 5;

        for (int i = 0; i < deckSize; i++)
        {
            x = Random.Range(0, 4);
            deck[i] = SkateLettersDataBase.letterCardList[x];
        }

        StartCoroutine(StartGame());
    }

    // Update is called once per frame
    void Update()
    {

    }

    IEnumerator StartGame()
    {
        // i Picks how many cards to drawn in hand at the start of the game
        for (int i = 0; i < 5 ; i++)
        {
            yield return new WaitForSeconds(i);
            //NEW
            Instantiate(CardToHealth, transform.position, transform.rotation);
        }
    }

}
