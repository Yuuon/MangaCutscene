using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

namespace ComicSystem.Runtime
{
    public class TextBubbleProvider : MonoBehaviour, ITextProvider
    {
        public void SetText(GameObject textObject, string content)
        {
            var textComponent = textObject.GetComponentInChildren<Text>();
            if (textComponent != null)
            {
                textComponent.text = content;
            }
            
            var tmpComponent = textObject.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            if (tmpComponent != null)
            {
                tmpComponent.text = content;
            }
        }

        public void ShowText(GameObject textObject, float duration)
        {
            var canvasGroup = textObject.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
                canvasGroup = textObject.AddComponent<CanvasGroup>();
            
            canvasGroup.alpha = 0;
            canvasGroup.DOFade(1, duration * 0.3f);
        }

        public void HideText(GameObject textObject, float duration)
        {
            var canvasGroup = textObject.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
                canvasGroup = textObject.AddComponent<CanvasGroup>();
            
            canvasGroup.DOFade(0, duration * 0.3f).OnComplete(() =>
            {
                if (textObject != null)
                    textObject.SetActive(false);
            });
        }
    }
}