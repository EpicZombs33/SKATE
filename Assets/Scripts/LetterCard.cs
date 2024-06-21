using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LetterCard : MonoBehaviour
{
    public int id;
    public Sprite letterImage;

    public LetterCard(int Id, Sprite LetterImage)
    {
        id = Id;
        letterImage = LetterImage;
    }
}
