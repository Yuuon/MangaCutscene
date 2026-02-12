using UnityEngine;
using DG.Tweening;
using ComicSystem.Core;

namespace ComicSystem.Runtime
{
    public interface IComicResourceProvider
    {
        Sprite GetSprite(string id);
        AudioClip GetAudio(string id);
        GameObject GetLayoutPrefab(string id);
        GameObject GetBubblePrefab(string id);
        GameObject GetTextPrefab(string id);
    }

    public interface ITweenProvider
    {
        void ApplyEntryEffect(RectTransform target, ComicEntryEffect effect, float duration, System.Action onComplete = null);
        void Shake(RectTransform target, float intensity, float duration);
        void ScaleTo(RectTransform target, Vector3 endScale, float duration, System.Action onComplete = null);
        void MoveTo(RectTransform target, Vector2 endPosition, float duration, System.Action onComplete = null);
        void FadeTo(CanvasGroup target, float endAlpha, float duration, System.Action onComplete = null);
        void KillAllTweens(RectTransform target);
    }

    public interface ITextProvider
    {
        void SetText(GameObject textObject, string content);
        void ShowText(GameObject textObject, float duration);
        void HideText(GameObject textObject, float duration);
    }
}