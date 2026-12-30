using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

public class VippetEmoteUI : MonoBehaviour
{
    public float UIDisplayTime = 2.5f;
    public Texture2D happyIcon;
    public Texture2D hungryIcon;
    public Texture2D tiredIcon;

    private UIDocument document;
    private Image bubbleImage;
    private Image icon;

    private bool displayingUI = false;

    private void Awake()
    {
        document = GetComponent<UIDocument>();

        bubbleImage = document.rootVisualElement.Q("Bubble") as Image;
        bubbleImage.AddToClassList("hidden");

        icon = document.rootVisualElement.Q("Icon") as Image;
    }

    public void DisplayEmoteUI(Emote emote)
    {
        if (!displayingUI)
        {
            displayingUI = true;
            bubbleImage.RemoveFromClassList("hidden");

            switch (emote)
            {
                case Emote.Happy:
                    icon.image = happyIcon;
                    break;
                case Emote.Hungry:
                    icon.image = hungryIcon;
                    break;
                case Emote.Tired:
                    icon.image = tiredIcon;
                    break;
            }

            StartCoroutine(UIDisplayTimeout(UIDisplayTime));
        }
    }

    private IEnumerator UIDisplayTimeout(float time)
    {
        yield return new WaitForSeconds(time);
        bubbleImage.AddToClassList("hidden");
        displayingUI = false;
    }
}
