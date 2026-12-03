using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class IntentionState : MonoBehaviour
{
    public Image image;
    public TextMeshProUGUI intentionText;

    private void Start()
    {
        image = GetComponent<Image>();
        intentionText = GetComponentInChildren<TextMeshProUGUI>();
    }

    public void Initialize(Sprite _sprite, int number, int hitCount = 0)
    {
        image.sprite = _sprite;
        if (number > 0)
        {
            if (hitCount > 1)
                            {
                intentionText.text = $"{number} x {hitCount}";
            }
            else
                intentionText.text = number.ToString();
        }
        else
        {
            intentionText.text = "";
        }
    }
}
