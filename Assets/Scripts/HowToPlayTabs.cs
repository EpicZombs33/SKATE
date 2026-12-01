using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// How To Play tabs: shows one page at a time. Opens on the first page every time.
/// Built and wired by Tools > Restyle How To Play.
/// </summary>
public class HowToPlayTabs : MonoBehaviour
{
    public Button[]     tabs;
    public GameObject[] pages;
    public Color activeColor = new Color(0.95f, 0.45f, 0.10f);   // orange
    public Color idleColor   = new Color(0.17f, 0.19f, 0.25f);   // slate

    void OnEnable() { Show(0); }

    public void Show(int index)
    {
        if (pages != null)
            for (int i = 0; i < pages.Length; i++)
                if (pages[i] != null) pages[i].SetActive(i == index);

        if (tabs != null)
            for (int i = 0; i < tabs.Length; i++)
            {
                if (tabs[i] == null) continue;
                Image img = tabs[i].GetComponent<Image>();
                if (img != null) img.color = i == index ? activeColor : idleColor;
            }
    }
}
