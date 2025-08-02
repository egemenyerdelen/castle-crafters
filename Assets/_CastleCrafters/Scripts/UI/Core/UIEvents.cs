using _CastleCrafters.Scripts.Events;
using _CastleCrafters.Scripts.Events.GameEvents;

namespace _CastleCrafters.Scripts.UI.Core
{
    /// <summary>
    /// Event fired when requesting to show a specific UI screen
    /// </summary>
    public class ShowScreenEvent : IGameEvent
    {
        public string ScreenName { get; }
        public object Data { get; }
        
        public ShowScreenEvent(string screenName, object data = null)
        {
            ScreenName = screenName;
            Data = data;
        }
    }
    
    /// <summary>
    /// Event fired when requesting to hide a specific UI screen
    /// </summary>
    public class HideScreenEvent : IGameEvent
    {
        public string ScreenName { get; }
        
        public HideScreenEvent(string screenName)
        {
            ScreenName = screenName;
        }
    }
    
    /// <summary>
    /// Event fired when a screen transition starts
    /// </summary>
    public class ScreenTransitionStartEvent : IGameEvent
    {
        public string FromScreen { get; }
        public string ToScreen { get; }
        
        public ScreenTransitionStartEvent(string fromScreen, string toScreen)
        {
            FromScreen = fromScreen;
            ToScreen = toScreen;
        }
    }
    
    /// <summary>
    /// Event fired when a screen transition completes
    /// </summary>
    public class ScreenTransitionCompleteEvent : IGameEvent
    {
        public string ScreenName { get; }
        
        public ScreenTransitionCompleteEvent(string screenName)
        {
            ScreenName = screenName;
        }
    }
    
    /// <summary>
    /// Event fired when requesting to show a popup
    /// </summary>
    public class ShowPopupEvent : IGameEvent
    {
        public string PopupName { get; }
        public object Data { get; }
        public bool BlockInput { get; }
        
        public ShowPopupEvent(string popupName, object data = null, bool blockInput = true)
        {
            PopupName = popupName;
            Data = data;
            BlockInput = blockInput;
        }
    }
    
    /// <summary>
    /// Event fired when requesting to hide a popup
    /// </summary>
    public class HidePopupEvent : IGameEvent
    {
        public string PopupName { get; }
        
        public HidePopupEvent(string popupName)
        {
            PopupName = popupName;
        }
    }
    
    /// <summary>
    /// Event fired when requesting to show a notification
    /// </summary>
    public class ShowNotificationEvent : IGameEvent
    {
        public string Message { get; }
        public NotificationType Type { get; }
        public float Duration { get; }
        
        public ShowNotificationEvent(string message, NotificationType type = NotificationType.Info, float duration = 3f)
        {
            Message = message;
            Type = type;
            Duration = duration;
        }
    }
    
    /// <summary>
    /// Event fired when UI needs to be refreshed (e.g., after resource changes)
    /// </summary>
    public class RefreshUIEvent : IGameEvent
    {
        public string ComponentName { get; }
        
        public RefreshUIEvent(string componentName = null)
        {
            ComponentName = componentName;
        }
    }
    
    /// <summary>
    /// Event fired when a button is clicked (for analytics/sound)
    /// </summary>
    public class ButtonClickEvent : IGameEvent
    {
        public string ButtonName { get; }
        public string ScreenName { get; }
        
        public ButtonClickEvent(string buttonName, string screenName = null)
        {
            ButtonName = buttonName;
            ScreenName = screenName;
        }
    }
    
    /// <summary>
    /// Types of notifications that can be displayed
    /// </summary>
    public enum NotificationType
    {
        Info,
        Success,
        Warning,
        Error
    }
    
    /// <summary>
    /// Event fired when requesting to load a specific level
    /// </summary>
    public class LoadLevelEvent : IGameEvent
    {
        public string LevelName { get; }
        public int LevelId { get; }
        public object Data { get; }
        
        public LoadLevelEvent(string levelName, int levelId = -1, object data = null)
        {
            LevelName = levelName;
            LevelId = levelId;
            Data = data;
        }
    }
    
    /// <summary>
    /// Data structure for level completion information
    /// </summary>
    [System.Serializable]
    public class LevelCompleteData
    {
        public int Level;
        public int World;
        public int Score;
        public int Stars;
        public bool IsNewRecord;
    }
} 