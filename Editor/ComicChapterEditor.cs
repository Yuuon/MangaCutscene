using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using ComicSystem.Core;

namespace ComicSystem.Editor
{
    public class ComicChapterEditor : EditorWindow
    {
        private ComicChapterData _currentData;
        private string _jsonPath = "";
        private Vector2 _scrollPosition;
        private int _selectedStepIndex = -1;
        private bool[] _stepFoldouts;
        private string _newChapterId = "Chapter_01";
        private string _layoutTemplateId = "Layout_Default";
        
        private GUIStyle _headerStyle;
        private GUIStyle _subHeaderStyle;
        private GUIStyle _stepHeaderStyle;
        private GUIStyle _boxStyle;
        private GUIStyle _buttonStyle;

        [MenuItem("Window/Comic System/Chapter Editor")]
        public static void ShowWindow()
        {
            var window = GetWindow<ComicChapterEditor>("Comic Chapter Editor");
            window.minSize = new Vector2(600, 500);
        }

        private void OnEnable()
        {
            if (_currentData == null)
            {
                CreateNewChapter();
            }
        }

        private void InitStyles()
        {
            if (_headerStyle != null) return;
            
            _headerStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 18,
                alignment = TextAnchor.MiddleCenter
            };
            
            _subHeaderStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 14
            };
            
            _stepHeaderStyle = new GUIStyle(EditorStyles.foldout)
            {
                fontStyle = FontStyle.Bold
            };
            
            _boxStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(10, 10, 10, 10)
            };
            
            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontStyle = FontStyle.Bold,
                padding = new RectOffset(15, 15, 8, 8)
            };
        }

        private void OnGUI()
        {
            InitStyles();
            
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Comic Chapter Editor", _headerStyle);
            EditorGUILayout.Space(10);
            
            DrawToolbar();
            EditorGUILayout.Space(10);
            
            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);
            
            DrawChapterInfo();
            EditorGUILayout.Space(15);
            
            DrawStepsList();
            
            EditorGUILayout.EndScrollView();
            
            EditorGUILayout.Space(10);
            DrawBottomToolbar();
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            
            if (GUILayout.Button("New", EditorStyles.toolbarButton, GUILayout.Width(50)))
            {
                if (EditorUtility.DisplayDialog("New Chapter", "Create a new chapter? Unsaved changes will be lost.", "Yes", "No"))
                {
                    CreateNewChapter();
                }
            }
            
            if (GUILayout.Button("Load JSON", EditorStyles.toolbarButton, GUILayout.Width(80)))
            {
                LoadFromJson();
            }
            
            if (GUILayout.Button("Save JSON", EditorStyles.toolbarButton, GUILayout.Width(80)))
            {
                SaveToJson();
            }
            
            GUILayout.FlexibleSpace();
            
            if (!string.IsNullOrEmpty(_jsonPath))
            {
                EditorGUILayout.LabelField($"File: {Path.GetFileName(_jsonPath)}", EditorStyles.miniLabel);
            }
            
            EditorGUILayout.EndHorizontal();
        }

        private void DrawChapterInfo()
        {
            EditorGUILayout.BeginVertical(_boxStyle);
            
            EditorGUILayout.LabelField("Chapter Information", _subHeaderStyle);
            EditorGUILayout.Space(5);
            
            EditorGUI.BeginChangeCheck();
            _currentData.ChapterID = EditorGUILayout.TextField("Chapter ID", _currentData.ChapterID);
            _currentData.LayoutTemplateID = EditorGUILayout.TextField("Layout Template", _currentData.LayoutTemplateID);
            _currentData.AutoPlayDelay = EditorGUILayout.FloatField("Auto-Play Delay", _currentData.AutoPlayDelay);
            
            EditorGUILayout.LabelField($"Total Steps: {_currentData.Steps.Count}", EditorStyles.miniLabel);
            
            EditorGUILayout.EndVertical();
        }

        private void DrawStepsList()
        {
            EditorGUILayout.LabelField("Steps", _subHeaderStyle);
            
            if (_currentData.Steps.Count == 0)
            {
                EditorGUILayout.HelpBox("No steps added. Click 'Add Step' to begin.", MessageType.Info);
            }
            
            if (_stepFoldouts == null || _stepFoldouts.Length != _currentData.Steps.Count)
            {
                _stepFoldouts = new bool[_currentData.Steps.Count];
            }
            
            for (int i = 0; i < _currentData.Steps.Count; i++)
            {
                DrawStepItem(i, _currentData.Steps[i]);
            }
            
            EditorGUILayout.Space(10);
            
            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("+ Add Step", _buttonStyle, GUILayout.Width(120)))
            {
                AddNewStep();
            }
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawStepItem(int index, ComicStepData step)
        {
            EditorGUILayout.BeginVertical(_boxStyle);
            
            EditorGUILayout.BeginHorizontal();
            
            string stepLabel = $"Step {index + 1}: {step.Type}";
            if (step.Type == ComicActionType.ShowImage && !string.IsNullOrEmpty(step.ResourceID))
            {
                stepLabel += $" ({step.ResourceID})";
            }
            else if (step.Type == ComicActionType.SetText && !string.IsNullOrEmpty(step.TextContent))
            {
                stepLabel += $" (\"{step.TextContent.Substring(0, Mathf.Min(20, step.TextContent.Length))}...\")";
            }
            
            _stepFoldouts[index] = EditorGUILayout.Foldout(_stepFoldouts[index], stepLabel, true, _stepHeaderStyle);
            
            GUILayout.FlexibleSpace();
            
            if (GUILayout.Button("▲", GUILayout.Width(25)) && index > 0)
            {
                SwapSteps(index, index - 1);
            }
            if (GUILayout.Button("▼", GUILayout.Width(25)) && index < _currentData.Steps.Count - 1)
            {
                SwapSteps(index, index + 1);
            }
            if (GUILayout.Button("×", GUILayout.Width(25)))
            {
                if (EditorUtility.DisplayDialog("Delete Step", $"Delete step {index + 1}?", "Delete", "Cancel"))
                {
                    DeleteStep(index);
                }
            }
            
            EditorGUILayout.EndHorizontal();
            
            if (_stepFoldouts[index])
            {
                EditorGUILayout.Space(5);
                DrawStepDetails(step);
            }
            
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(5);
        }

        private void DrawStepDetails(ComicStepData step)
        {
            EditorGUI.indentLevel++;
            
            step.Type = (ComicActionType)EditorGUILayout.EnumPopup("Action Type", step.Type);
            
            EditorGUILayout.Space(5);
            
            switch (step.Type)
            {
                case ComicActionType.ShowImage:
                    DrawShowImageFields(step);
                    break;
                case ComicActionType.PlaySound:
                    DrawPlaySoundFields(step);
                    break;
                case ComicActionType.SetText:
                    DrawSetTextFields(step);
                    break;
                case ComicActionType.CameraEffect:
                    DrawCameraEffectFields(step);
                    break;
                case ComicActionType.Wait:
                    DrawWaitFields(step);
                    break;
                case ComicActionType.ClearPage:
                    DrawClearPageFields(step);
                    break;
            }
            
            EditorGUILayout.Space(5);
            step.WaitForInput = EditorGUILayout.Toggle("Wait for Input", step.WaitForInput);
            
            EditorGUI.indentLevel--;
        }

        private void DrawShowImageFields(ComicStepData step)
        {
            step.TargetPanelID = EditorGUILayout.TextField("Target Panel ID", step.TargetPanelID);
            step.ResourceID = EditorGUILayout.TextField("Image Resource ID", step.ResourceID);
            step.IsBreakFrame = EditorGUILayout.Toggle("Is Break Frame", step.IsBreakFrame);
            step.LayerOrder = EditorGUILayout.IntField("Layer Order", step.LayerOrder);
            
            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("Position & Transform", EditorStyles.boldLabel);
            
            Vector2 offset = new Vector2(step.GetOffsetX(), step.GetOffsetY());
            offset = EditorGUILayout.Vector2Field("Position Offset", offset);
            step.SetOffset(offset.x, offset.y);
            
            step.Scale = EditorGUILayout.FloatField("Scale", step.Scale);
            
            float rotZ = step.GetRotationZ();
            rotZ = EditorGUILayout.FloatField("Rotation Z", rotZ);
            step.SetRotation(0, 0, rotZ);
            
            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("Visual Effects", EditorStyles.boldLabel);
            
            step.EntryEffect = (ComicEntryEffect)EditorGUILayout.EnumPopup("Entry Effect", step.EntryEffect);
            step.Duration = EditorGUILayout.FloatField("Duration (seconds)", step.Duration);
        }

        private void DrawPlaySoundFields(ComicStepData step)
        {
            step.ResourceID = EditorGUILayout.TextField("Audio Resource ID", step.ResourceID);
        }

        private void DrawSetTextFields(ComicStepData step)
        {
            step.TargetPanelID = EditorGUILayout.TextField("Target Panel ID", step.TargetPanelID);
            step.TextContent = EditorGUILayout.TextArea(step.TextContent, GUILayout.MinHeight(60));
            
            Vector2 offset = new Vector2(step.GetOffsetX(), step.GetOffsetY());
            offset = EditorGUILayout.Vector2Field("Position Offset", offset);
            step.SetOffset(offset.x, offset.y);
            
            step.Scale = EditorGUILayout.FloatField("Scale", step.Scale);
            step.Duration = EditorGUILayout.FloatField("Display Duration", step.Duration);
        }

        private void DrawCameraEffectFields(ComicStepData step)
        {
            step.ShakeIntensity = EditorGUILayout.FloatField("Shake Intensity", step.ShakeIntensity);
            step.ShakeFrequency = EditorGUILayout.FloatField("Shake Frequency", step.ShakeFrequency);
            step.Duration = EditorGUILayout.FloatField("Duration", step.Duration);
        }

        private void DrawWaitFields(ComicStepData step)
        {
            step.Duration = EditorGUILayout.FloatField("Wait Duration (seconds)", step.Duration);
        }

        private void DrawClearPageFields(ComicStepData step)
        {
            step.TargetPanelID = EditorGUILayout.TextField("Target Panel ID (leave empty for all)", step.TargetPanelID);
            EditorGUILayout.HelpBox("Leave Target Panel ID empty to clear all panels.", MessageType.Info);
        }

        private void DrawBottomToolbar()
        {
            EditorGUILayout.BeginHorizontal();
            
            if (GUILayout.Button("Duplicate Step", GUILayout.Height(30)))
            {
                DuplicateSelectedStep();
            }
            
            if (GUILayout.Button("Import from JSON", GUILayout.Height(30)))
            {
                ImportFromJsonClipboard();
            }
            
            if (GUILayout.Button("Export to Clipboard", GUILayout.Height(30)))
            {
                ExportToClipboard();
            }
            
            EditorGUILayout.EndHorizontal();
        }

        private void CreateNewChapter()
        {
            _currentData = new ComicChapterData
            {
                ChapterID = _newChapterId,
                LayoutTemplateID = _layoutTemplateId,
                Steps = new List<ComicStepData>(),
                AutoPlayDelay = 1f
            };
            _jsonPath = "";
            _stepFoldouts = new bool[0];
        }

        private void AddNewStep()
        {
            var newStep = new ComicStepData
            {
                Type = ComicActionType.ShowImage,
                TargetPanelID = "Panel_01",
                ResourceID = "",
                Duration = 0.5f,
                Scale = 1f,
                EntryEffect = ComicEntryEffect.FadeIn
            };
            
            _currentData.Steps.Add(newStep);
            
            var newFoldouts = new bool[_currentData.Steps.Count];
            _stepFoldouts?.CopyTo(newFoldouts, 0);
            newFoldouts[_currentData.Steps.Count - 1] = true;
            _stepFoldouts = newFoldouts;
            
            _selectedStepIndex = _currentData.Steps.Count - 1;
        }

        private void SwapSteps(int indexA, int indexB)
        {
            var temp = _currentData.Steps[indexA];
            _currentData.Steps[indexA] = _currentData.Steps[indexB];
            _currentData.Steps[indexB] = temp;
            
            bool foldoutA = _stepFoldouts[indexA];
            _stepFoldouts[indexA] = _stepFoldouts[indexB];
            _stepFoldouts[indexB] = foldoutA;
        }

        private void DeleteStep(int index)
        {
            _currentData.Steps.RemoveAt(index);
            var newFoldouts = new bool[_currentData.Steps.Count];
            for (int i = 0; i < _currentData.Steps.Count && i < _stepFoldouts.Length; i++)
            {
                if (i < index)
                    newFoldouts[i] = _stepFoldouts[i];
                else if (i >= index && i + 1 < _stepFoldouts.Length)
                    newFoldouts[i] = _stepFoldouts[i + 1];
            }
            _stepFoldouts = newFoldouts;
        }

        private void DuplicateSelectedStep()
        {
            if (_selectedStepIndex < 0 || _selectedStepIndex >= _currentData.Steps.Count)
            {
                EditorUtility.DisplayDialog("No Selection", "Please select a step first (expand it)", "OK");
                return;
            }
            
            var original = _currentData.Steps[_selectedStepIndex];
            var json = JsonUtility.ToJson(original);
            var duplicate = JsonUtility.FromJson<ComicStepData>(json);
            _currentData.Steps.Insert(_selectedStepIndex + 1, duplicate);
            
            var newFoldouts = new bool[_currentData.Steps.Count];
            _stepFoldouts?.CopyTo(newFoldouts, 0);
            _stepFoldouts = newFoldouts;
        }

        private void SaveToJson()
        {
            string path = EditorUtility.SaveFilePanel(
                "Save Chapter JSON",
                string.IsNullOrEmpty(_jsonPath) ? Application.dataPath : Path.GetDirectoryName(_jsonPath),
                $"{_currentData.ChapterID}.json",
                "json"
            );
            
            if (string.IsNullOrEmpty(path)) return;
            
            string json = JsonUtility.ToJson(_currentData, true);
            File.WriteAllText(path, json);
            _jsonPath = path;
            
            EditorUtility.DisplayDialog("Success", $"Chapter saved to:\n{path}", "OK");
            AssetDatabase.Refresh();
        }

        private void LoadFromJson()
        {
            string path = EditorUtility.OpenFilePanel(
                "Load Chapter JSON",
                string.IsNullOrEmpty(_jsonPath) ? Application.dataPath : Path.GetDirectoryName(_jsonPath),
                "json"
            );
            
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
            
            string json = File.ReadAllText(path);
            _currentData = JsonUtility.FromJson<ComicChapterData>(json);
            _jsonPath = path;
            _stepFoldouts = new bool[_currentData.Steps.Count];
            
            EditorUtility.DisplayDialog("Success", $"Chapter loaded from:\n{path}", "OK");
        }

        private void ImportFromJsonClipboard()
        {
            string json = EditorGUIUtility.systemCopyBuffer;
            if (string.IsNullOrEmpty(json))
            {
                EditorUtility.DisplayDialog("Error", "Clipboard is empty or contains no text.", "OK");
                return;
            }
            
            try
            {
                _currentData = JsonUtility.FromJson<ComicChapterData>(json);
                _jsonPath = "";
                _stepFoldouts = new bool[_currentData.Steps.Count];
                EditorUtility.DisplayDialog("Success", "Chapter imported from clipboard.", "OK");
            }
            catch (System.Exception e)
            {
                EditorUtility.DisplayDialog("Error", $"Failed to parse JSON:\n{e.Message}", "OK");
            }
        }

        private void ExportToClipboard()
        {
            string json = JsonUtility.ToJson(_currentData, true);
            EditorGUIUtility.systemCopyBuffer = json;
            EditorUtility.DisplayDialog("Success", "Chapter JSON copied to clipboard.", "OK");
        }
    }
}