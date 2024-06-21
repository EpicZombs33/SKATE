using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CardToHealth : MonoBehaviour
{
    public GameObject letterHealth;
    public GameObject LetterCard;

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        letterHealth = GameObject.Find("Letter Health Panel");
        LetterCard.transform.SetParent(LetterCard.transform);
        LetterCard.transform.localScale = Vector3.one;
        LetterCard.transform.position = new Vector3(transform.position.x, transform.position.y, -48);
        LetterCard.transform.eulerAngles = new Vector3(25, 0, 0);
    }
}
