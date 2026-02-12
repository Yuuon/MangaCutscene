using UnityEngine;
using DG.Tweening;
using ComicSystem.Core;

namespace ComicSystem.Runtime
{
    public class DOTweenProvider : MonoBehaviour, ITweenProvider
    {
        public void ApplyEntryEffect(RectTransform target, ComicEntryEffect effect, float duration, System.Action onComplete = null)
        {
            switch (effect)
            {
                case ComicEntryEffect.FadeIn:
                    target.localScale = Vector3.one;
                    break;
                    
                case ComicEntryEffect.FadeInMove:
                    target.localScale = Vector3.one;
                    break;
                    
                case ComicEntryEffect.PunchScale:
                    target.DOPunchScale(Vector3.one * 0.2f, duration, 10, 1)
                          .OnComplete(() => onComplete?.Invoke());
                    break;

                case ComicEntryEffect.SlideFromLeft:
                    {
                        float endX = target.anchoredPosition.x;
                        target.anchoredPosition = new Vector2(endX - 500, target.anchoredPosition.y);
                        target.DOAnchorPosX(endX, duration).SetEase(Ease.OutBack)
                              .OnComplete(() => onComplete?.Invoke());
                    }
                    break;
                    
                case ComicEntryEffect.SlideFromRight:
                    {
                        float endX = target.anchoredPosition.x;
                        target.anchoredPosition = new Vector2(endX + 500, target.anchoredPosition.y);
                        target.DOAnchorPosX(endX, duration).SetEase(Ease.OutBack)
                              .OnComplete(() => onComplete?.Invoke());
                    }
                    break;
                    
                case ComicEntryEffect.SlideFromTop:
                    {
                        float endY = target.anchoredPosition.y;
                        target.anchoredPosition = new Vector2(target.anchoredPosition.x, endY + 300);
                        target.DOAnchorPosY(endY, duration).SetEase(Ease.OutBack)
                              .OnComplete(() => onComplete?.Invoke());
                    }
                    break;
                    
                case ComicEntryEffect.SlideFromBottom:
                    {
                        float endY = target.anchoredPosition.y;
                        target.anchoredPosition = new Vector2(target.anchoredPosition.x, endY - 300);
                        target.DOAnchorPosY(endY, duration).SetEase(Ease.OutBack)
                              .OnComplete(() => onComplete?.Invoke());
                    }
                    break;
                    
                default:
                    onComplete?.Invoke();
                    break;
            }
        }

        public void Shake(RectTransform target, float intensity, float duration)
        {
            if (target == null) return;
            target.DOShakePosition(duration, intensity, 10, 90, false, true);
        }

        public void ScaleTo(RectTransform target, Vector3 endScale, float duration, System.Action onComplete = null)
        {
            if (target == null) return;
            target.DOScale(endScale, duration).OnComplete(() => onComplete?.Invoke());
        }

        public void MoveTo(RectTransform target, Vector2 endPosition, float duration, System.Action onComplete = null)
        {
            if (target == null) return;
            target.DOAnchorPos(endPosition, duration).OnComplete(() => onComplete?.Invoke());
        }

        public void FadeTo(CanvasGroup target, float endAlpha, float duration, System.Action onComplete = null)
        {
            if (target == null) return;
            target.DOFade(endAlpha, duration).OnComplete(() => onComplete?.Invoke());
        }

        public void KillAllTweens(RectTransform target)
        {
            if (target == null) return;
            target.DOKill();
            var canvasGroup = target.GetComponent<CanvasGroup>();
            if (canvasGroup != null)
                DOTween.Kill(canvasGroup);
        }
    }
}