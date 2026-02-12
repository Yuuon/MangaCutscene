using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ComicSystem.Core;

namespace ComicSystem.Runtime
{
    public class ComicController : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private RectTransform _comicRoot;
        [SerializeField] private RectTransform _overlayRoot;
        [SerializeField] private RectTransform _cameraEffectRoot;
        
        [Header("Providers")]
        [SerializeField] private Object _resourceProvider;
        [SerializeField] private Object _tweenProvider;
        [SerializeField] private Object _textProvider;

        private IComicResourceProvider _resources;
        private ITweenProvider _tweener;
        private ITextProvider _textHandler;
        private ComicChapterData _currentData;
        private Dictionary<string, RectTransform> _activePanels = new Dictionary<string, RectTransform>();
        private Dictionary<string, List<GameObject>> _panelContents = new Dictionary<string, List<GameObject>>();
        private int _currentStepIndex = 0;
        private bool _isAutoPlay = false;
        private Coroutine _autoPlayCoroutine;

        private void Awake()
        {
            _resources = _resourceProvider as IComicResourceProvider;
            _tweener = _tweenProvider as ITweenProvider;
            _textHandler = _textProvider as ITextProvider;
            
            if (_resources == null)
                Debug.LogError("Resource Provider not assigned or invalid!");
            if (_tweener == null)
                Debug.LogWarning("Tween Provider not assigned. Animations will be instant.");
        }

        public void LoadChapterFromJson(string json)
        {
            var data = JsonUtility.FromJson<ComicChapterData>(json);
            LoadChapter(data);
        }

        public void LoadChapter(ComicChapterData data)
        {
            _currentData = data;
            _currentStepIndex = 0;
            ClearAllContent();

            var prefab = _resources.GetLayoutPrefab(data.LayoutTemplateID);
            if (prefab == null)
            {
                Debug.LogError($"Layout prefab '{data.LayoutTemplateID}' not found!");
                return;
            }

            var layoutInstance = Instantiate(prefab, _comicRoot);
            CachePanels(layoutInstance.transform);
        }

        private void CachePanels(Transform root)
        {
            _activePanels.Clear();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.GetComponent<Image>() != null || t.GetComponent<Mask>() != null)
                {
                    _activePanels[t.name] = t as RectTransform;
                    _panelContents[t.name] = new List<GameObject>();
                }
            }
        }

        private void ClearAllContent()
        {
            foreach (Transform child in _comicRoot)
                Destroy(child.gameObject);
            foreach (Transform child in _overlayRoot)
                Destroy(child.gameObject);
            _panelContents.Clear();
        }

        public void PlayNextStep()
        {
            if (_currentData == null || _currentStepIndex >= _currentData.Steps.Count)
            {
                Debug.Log("Comic Finished");
                return;
            }

            var step = _currentData.Steps[_currentStepIndex];
            StartCoroutine(ExecuteStepRoutine(step));
            _currentStepIndex++;
        }

        public void StartAutoPlay()
        {
            _isAutoPlay = true;
            if (_autoPlayCoroutine != null)
                StopCoroutine(_autoPlayCoroutine);
            _autoPlayCoroutine = StartCoroutine(AutoPlayRoutine());
        }

        public void StopAutoPlay()
        {
            _isAutoPlay = false;
            if (_autoPlayCoroutine != null)
                StopCoroutine(_autoPlayCoroutine);
        }

        private IEnumerator AutoPlayRoutine()
        {
            while (_isAutoPlay && _currentStepIndex < _currentData.Steps.Count)
            {
                var step = _currentData.Steps[_currentStepIndex];
                yield return ExecuteStepRoutine(step);
                _currentStepIndex++;
                
                if (step.WaitForInput)
                {
                    _isAutoPlay = false;
                    yield break;
                }
                
                yield return new WaitForSeconds(_currentData.AutoPlayDelay);
            }
        }

        private IEnumerator ExecuteStepRoutine(ComicStepData step)
        {
            switch (step.Type)
            {
                case ComicActionType.ShowImage:
                    HandleShowImage(step);
                    break;

                case ComicActionType.PlaySound:
                    HandlePlaySound(step);
                    break;
                    
                case ComicActionType.SetText:
                    yield return HandleSetText(step);
                    break;
                    
                case ComicActionType.CameraEffect:
                    yield return HandleCameraEffect(step);
                    break;

                case ComicActionType.Wait:
                    yield return new WaitForSeconds(step.Duration);
                    break;
                    
                case ComicActionType.ClearPage:
                    HandleClearPage(step);
                    break;
            }
        }

        private void HandleShowImage(ComicStepData step)
        {
            if (!_activePanels.ContainsKey(step.TargetPanelID))
            {
                Debug.LogWarning($"Panel '{step.TargetPanelID}' not found!");
                return;
            }

            RectTransform targetPanel = _activePanels[step.TargetPanelID];
            Sprite sprite = _resources.GetSprite(step.ResourceID);
            
            if (sprite == null)
            {
                Debug.LogWarning($"Sprite '{step.ResourceID}' not found!");
                return;
            }

            GameObject imgObj = new GameObject($"Img_{step.ResourceID}");
            Image imgComp = imgObj.AddComponent<Image>();
            imgComp.sprite = sprite;
            imgComp.preserveAspect = true;
            
            if (step.ColorTint != null && step.ColorTint.Length >= 4)
            {
                imgComp.color = new Color(step.ColorTint[0], step.ColorTint[1], 
                                          step.ColorTint[2], step.ColorTint[3]);
            }

            RectTransform imgRect = imgObj.GetComponent<RectTransform>();
            imgRect.sizeDelta = new Vector2(sprite.rect.width, sprite.rect.height);

            if (step.IsBreakFrame)
            {
                imgRect.SetParent(_overlayRoot, false);
                imgRect.position = targetPanel.position;
            }
            else
            {
                imgRect.SetParent(targetPanel, false);
                imgRect.localPosition = Vector3.zero;
            }

            imgRect.anchoredPosition += new Vector2(step.GetOffsetX(), step.GetOffsetY());
            imgRect.localRotation = Quaternion.Euler(0, 0, step.GetRotationZ());
            imgRect.localScale = Vector3.one * step.Scale;

            CanvasGroup canvasGroup = imgObj.AddComponent<CanvasGroup>();
            ApplyEntryEffect(imgRect, canvasGroup, step);
            
            _panelContents[step.TargetPanelID].Add(imgObj);
        }

        private void HandlePlaySound(ComicStepData step)
        {
            var clip = _resources.GetAudio(step.ResourceID);
            if (clip != null)
            {
                AudioSource.PlayClipAtPoint(clip, Camera.main.transform.position);
            }
        }

        private IEnumerator HandleSetText(ComicStepData step)
        {
            if (!_activePanels.ContainsKey(step.TargetPanelID))
            {
                Debug.LogWarning($"Panel '{step.TargetPanelID}' not found for text!");
                yield break;
            }

            var textPrefab = _resources.GetTextPrefab("DefaultTextBubble");
            if (textPrefab == null)
            {
                Debug.LogError("Text prefab not found!");
                yield break;
            }

            RectTransform targetPanel = _activePanels[step.TargetPanelID];
            GameObject textObj = Instantiate(textPrefab, targetPanel);
            
            RectTransform textRect = textObj.GetComponent<RectTransform>();
            textRect.anchoredPosition = new Vector2(step.GetOffsetX(), step.GetOffsetY());
            textRect.localScale = Vector3.one * step.Scale;

            if (_textHandler != null)
            {
                _textHandler.SetText(textObj, step.TextContent);
                _textHandler.ShowText(textObj, step.Duration);
            }
            else
            {
                var textComp = textObj.GetComponentInChildren<Text>();
                if (textComp != null) textComp.text = step.TextContent;
            }

            _panelContents[step.TargetPanelID].Add(textObj);
            yield return new WaitForSeconds(step.Duration);
        }

        private IEnumerator HandleCameraEffect(ComicStepData step)
        {
            if (_tweener != null && _cameraEffectRoot != null)
            {
                _tweener.Shake(_cameraEffectRoot, step.ShakeIntensity, step.Duration);
            }
            yield return new WaitForSeconds(step.Duration);
        }

        private void HandleClearPage(ComicStepData step)
        {
            if (string.IsNullOrEmpty(step.TargetPanelID))
            {
                foreach (var panelId in _panelContents.Keys)
                {
                    foreach (var obj in _panelContents[panelId])
                    {
                        if (obj != null) Destroy(obj);
                    }
                    _panelContents[panelId].Clear();
                }
            }
            else if (_panelContents.ContainsKey(step.TargetPanelID))
            {
                foreach (var obj in _panelContents[step.TargetPanelID])
                {
                    if (obj != null) Destroy(obj);
                }
                _panelContents[step.TargetPanelID].Clear();
            }
        }

        private void ApplyEntryEffect(RectTransform target, CanvasGroup canvasGroup, ComicStepData step)
        {
            float duration = step.Duration > 0 ? step.Duration : 0.3f;
            
            if (_tweener == null || step.EntryEffect == ComicEntryEffect.Instant)
            {
                return;
            }

            _tweener.ApplyEntryEffect(target, step.EntryEffect, duration);
            
            if (step.EntryEffect == ComicEntryEffect.FadeIn || step.EntryEffect == ComicEntryEffect.FadeInMove)
            {
                canvasGroup.alpha = 0;
                _tweener.FadeTo(canvasGroup, 1f, duration);
            }
        }
    }
}