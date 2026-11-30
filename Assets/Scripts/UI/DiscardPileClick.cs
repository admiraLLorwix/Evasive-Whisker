using UnityEngine;
using EvasiveWhisker.Cards;

public class DiscardPileClick : MonoBehaviour
{
    public void OnDiscardPileClicked()
    {
        var gallery = CardGalleryController.Instance;

        if (gallery == null)
            gallery = FindAnyObjectByType<CardGalleryController>(FindObjectsInactive.Include);

        if (DiscardPile2D.Instance != null && gallery != null)
        {
            var cards = DiscardPile2D.Instance.GetDiscardPile();
            gallery.ShowDynamicCards(cards, "Discard Pile");
        }
        else
        {
            Debug.LogError("[discard panel] cannot open");
        }
    }
}