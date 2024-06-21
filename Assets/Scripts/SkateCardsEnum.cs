using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SkateCardsEnum : MonoBehaviour
{
    public enum SkateClass
    {
        LetterCards,
        TrickCards,
        ObstacleCards,
        RecoveryCards,
        SpecialCards
    }

    public SkateClass skateClass;

    public void Start()
    {
        Debug.Log(skateClass);
    }
}
