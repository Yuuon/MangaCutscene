using System;
using System.Collections.Generic;

namespace ComicSystem.Core
{
    public enum ComicActionType
    {
        ShowImage,      // Display character/prop
        PlaySound,      // Audio only
        SetText,        // Dialog bubble
        CameraEffect,   // Shake/Zoom
        Wait,           // Delay in auto-mode
        ClearPage       // Reset
    }

    public enum ComicEntryEffect
    {
        None,
        FadeIn,
        FadeInMove,
        PunchScale,
        SlideFromLeft,
        SlideFromRight,
        SlideFromTop,
        SlideFromBottom,
        Instant
    }

    [Serializable]
    public class ComicStepData
    {
        public ComicActionType Type;
        
        public string TargetPanelID;   // Which panel does this belong to? (e.g. "Panel_01")
        public string ResourceID;      // Sprite/Audio name (e.g. "Hero_Angry")
        public string TextContent;     // For SetText action
        
        public bool IsBreakFrame;      // If true, renders ON TOP of the mask (Pop-out effect)
        public bool WaitForInput;      // If true, stops auto-play until user taps
        public float Duration;         // Animation duration or Wait time
        public int LayerOrder;         // Sorting order within panel (higher = on top)
        
        public float[] PositionOffset; // [x, y]
        public float[] Rotation;       // [x, y, z] in degrees
        public float Scale = 1.0f;
        public float[] ColorTint;      // [r, g, b, a] 0-1 range
        
        public ComicEntryEffect EntryEffect;
        public string TweenConfigID;   // Optional: custom tween configuration
        
        // Camera Effect params
        public float ShakeIntensity;
        public float ShakeFrequency;
        
        public float GetOffsetX() => PositionOffset != null && PositionOffset.Length > 0 ? PositionOffset[0] : 0;
        public float GetOffsetY() => PositionOffset != null && PositionOffset.Length > 1 ? PositionOffset[1] : 0;
        public float GetRotationZ() => Rotation != null && Rotation.Length > 2 ? Rotation[2] : 0;
        
        public void SetOffset(float x, float y)
        {
            PositionOffset = new float[] { x, y };
        }
        
        public void SetRotation(float x, float y, float z)
        {
            Rotation = new float[] { x, y, z };
        }
        
        public void SetColor(float r, float g, float b, float a = 1f)
        {
            ColorTint = new float[] { r, g, b, a };
        }
    }

    [Serializable]
    public class ComicChapterData
    {
        public string ChapterID;
        public int DataVersion = 1;    // For future compatibility
        public string LayoutTemplateID;
        public List<ComicStepData> Steps = new List<ComicStepData>();
        public float AutoPlayDelay = 1f; // Default delay between auto-play steps
    }
}