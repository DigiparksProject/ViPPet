using UnityEngine;
using UnityEngine.InputSystem;
public enum Emote { Happy, Hungry, Tired};

public class VippetEmote : MonoBehaviour
{
    public VippetEmoteUI emoteUI;
    Animator animator;

    private void Awake()
    {
        animator = GetComponentInChildren<Animator>();
    }

    public void PlayEmote(Emote emote)
    {
        if (animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"))
        {
            switch (emote)
            {
                case Emote.Happy:
                    animator.SetTrigger("HappyEmote");
                    break;
                case Emote.Hungry:
                    animator.SetTrigger("HungryEmote");
                    break;
                case Emote.Tired:
                    animator.SetTrigger("TiredEmote");
                    break;
            }

            emoteUI.DisplayEmoteUI(emote);
        }
        else
        {
            Debug.LogWarning("Emote animation already playing. Wait until Vippet is in 'Idle' state before playing emote again");
        }
    }
}
