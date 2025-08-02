using System.Collections.Generic;
using System.Linq;
using _CastleCrafters.Scripts.Core;
using _CastleCrafters.Scripts.Events;
using UnityEngine;

namespace _CastleCrafters.Scripts.UI.Core
{
    /// <summary>
    /// Central manager for all UI systems in the game
    /// </summary>
    public class UIManager : Singleton<UIManager>
    {
        [Header("Screen Management")]
        [SerializeField] private List<UIScreen> screens = new List<UIScreen>();
        [SerializeField] private string defaultScreen = "MainMenu";
        
        [Header("Popup Management")]
        [SerializeField] private Transform popupParent;
        [SerializeField] private List<UIPopup> popups = new List<UIPopup>();
        
        [Header("Notification System")]
        [SerializeField] private UINotificationPanel notificationPanel;
        
        private Dictionary<string, UIScreen> _screenDictionary = new Dictionary<string, UIScreen>();
        private Dictionary<string, UIPopup> _popupDictionary = new Dictionary<string, UIPopup>();
        private UIScreen _currentScreen;
        private Stack<string> _screenHistory = new Stack<string>();
        
        public UIScreen CurrentScreen => _currentScreen;
        public IReadOnlyDictionary<string, UIScreen> Screens => _screenDictionary;
        
        protected override void Awake()
        {
            base.Awake();
            
            // Initialize screen dictionary
            InitializeScreens();
            InitializePopups();
            
            // Subscribe to events
            EventBus.Instance?.Subscribe<ShowScreenEvent>(OnShowScreenEvent);
            EventBus.Instance?.Subscribe<HideScreenEvent>(OnHideScreenEvent);
            EventBus.Instance?.Subscribe<ShowPopupEvent>(OnShowPopupEvent);
            EventBus.Instance?.Subscribe<HidePopupEvent>(OnHidePopupEvent);
            EventBus.Instance?.Subscribe<ShowNotificationEvent>(OnShowNotificationEvent);
            EventBus.Instance?.Subscribe<RefreshUIEvent>(OnRefreshUIEvent);
        }
        
        private void Start()
        {
            // Show default screen
            if (!string.IsNullOrEmpty(defaultScreen) && _screenDictionary.ContainsKey(defaultScreen))
            {
                ShowScreen(defaultScreen);
            }
        }
        
        protected override void OnDestroy()
        {
            // Unsubscribe from events
            EventBus.Instance?.Unsubscribe<ShowScreenEvent>(OnShowScreenEvent);
            EventBus.Instance?.Unsubscribe<HideScreenEvent>(OnHideScreenEvent);
            EventBus.Instance?.Unsubscribe<ShowPopupEvent>(OnShowPopupEvent);
            EventBus.Instance?.Unsubscribe<HidePopupEvent>(OnHidePopupEvent);
            EventBus.Instance?.Unsubscribe<ShowNotificationEvent>(OnShowNotificationEvent);
            EventBus.Instance?.Unsubscribe<RefreshUIEvent>(OnRefreshUIEvent);
            
            base.OnDestroy();
        }
        
        #region Initialization
        
        private void InitializeScreens()
        {
            _screenDictionary.Clear();
            
            // Add manually assigned screens
            foreach (var screen in screens)
            {
                if (screen != null && !string.IsNullOrEmpty(screen.ScreenName))
                {
                    _screenDictionary[screen.ScreenName] = screen;
                }
            }
            
            // Find additional screens in children
            var childScreens = GetComponentsInChildren<UIScreen>(true);
            foreach (var screen in childScreens)
            {
                if (!string.IsNullOrEmpty(screen.ScreenName) && !_screenDictionary.ContainsKey(screen.ScreenName))
                {
                    _screenDictionary[screen.ScreenName] = screen;
                    screens.Add(screen);
                }
            }
            
            Debug.Log($"UIManager: Initialized {_screenDictionary.Count} screens");
        }
        
        private void InitializePopups()
        {
            _popupDictionary.Clear();
            
            // Add manually assigned popups
            foreach (var popup in popups)
            {
                if (popup != null && !string.IsNullOrEmpty(popup.PopupName))
                {
                    _popupDictionary[popup.PopupName] = popup;
                }
            }
            
            // Find additional popups in children
            var childPopups = GetComponentsInChildren<UIPopup>(true);
            foreach (var popup in childPopups)
            {
                if (!string.IsNullOrEmpty(popup.PopupName) && !_popupDictionary.ContainsKey(popup.PopupName))
                {
                    _popupDictionary[popup.PopupName] = popup;
                    popups.Add(popup);
                }
            }
            
            Debug.Log($"UIManager: Initialized {_popupDictionary.Count} popups");
        }
        
        #endregion
        
        #region Screen Management
        
        /// <summary>
        /// Show a specific screen by name
        /// </summary>
        public void ShowScreen(string screenName, object data = null, bool addToHistory = true)
        {
            if (!_screenDictionary.TryGetValue(screenName, out var screen))
            {
                Debug.LogError($"UIManager: Screen '{screenName}' not found!");
                return;
            }
            
            // Add current screen to history
            if (addToHistory && _currentScreen != null && _currentScreen.ScreenName != screenName)
            {
                _screenHistory.Push(_currentScreen.ScreenName);
            }
            
            // Hide current screen
            if (_currentScreen != null && _currentScreen.ScreenName != screenName)
            {
                _currentScreen.Hide();
            }
            
            // Show new screen
            _currentScreen = screen;
            
            // Ensure the screen GameObject is active before showing
            if (!screen.gameObject.activeInHierarchy)
            {
                screen.gameObject.SetActive(true);
                Debug.Log($"UIManager: Activated inactive screen GameObject '{screenName}'");
            }
            
            screen.Show(data);
            
            Debug.Log($"UIManager: Showing screen '{screenName}'");
        }
        
        /// <summary>
        /// Hide a specific screen by name
        /// </summary>
        public void HideScreen(string screenName)
        {
            if (_screenDictionary.TryGetValue(screenName, out var screen))
            {
                screen.Hide();
                
                if (_currentScreen == screen)
                {
                    _currentScreen = null;
                }
                
                Debug.Log($"UIManager: Hiding screen '{screenName}'");
            }
            else
            {
                Debug.LogWarning($"UIManager: Screen '{screenName}' not found for hiding!");
            }
        }
        
        /// <summary>
        /// Go back to the previous screen in history
        /// </summary>
        public void GoBack()
        {
            if (_screenHistory.Count > 0)
            {
                string previousScreen = _screenHistory.Pop();
                ShowScreen(previousScreen, null, false);
            }
        }
        
        /// <summary>
        /// Clear screen history
        /// </summary>
        public void ClearHistory()
        {
            _screenHistory.Clear();
        }
        
        #endregion
        
        #region Popup Management
        
        /// <summary>
        /// Show a popup by name
        /// </summary>
        public void ShowPopup(string popupName, object data = null, bool blockInput = true)
        {
            if (!_popupDictionary.TryGetValue(popupName, out var popup))
            {
                Debug.LogError($"UIManager: Popup '{popupName}' not found!");
                return;
            }
            
            // Ensure the popup GameObject is active before showing
            if (!popup.gameObject.activeInHierarchy)
            {
                popup.gameObject.SetActive(true);
                Debug.Log($"UIManager: Activated inactive popup GameObject '{popupName}'");
            }
            
            popup.Show(data, blockInput);
            Debug.Log($"UIManager: Showing popup '{popupName}'");
        }
        
        /// <summary>
        /// Hide a popup by name
        /// </summary>
        public void HidePopup(string popupName)
        {
            if (_popupDictionary.TryGetValue(popupName, out var popup))
            {
                popup.Hide();
                Debug.Log($"UIManager: Hiding popup '{popupName}'");
            }
            else
            {
                Debug.LogWarning($"UIManager: Popup '{popupName}' not found for hiding!");
            }
        }
        
        /// <summary>
        /// Hide all visible popups
        /// </summary>
        public void HideAllPopups()
        {
            foreach (var popup in _popupDictionary.Values)
            {
                if (popup.IsVisible)
                {
                    popup.Hide();
                }
            }
        }
        
        #endregion
        
        #region Notification System
        
        /// <summary>
        /// Show a notification message
        /// </summary>
        public void ShowNotification(string message, NotificationType type = NotificationType.Info, float duration = 3f)
        {
            if (notificationPanel != null)
            {
                notificationPanel.ShowNotification(message, type, duration);
            }
            else
            {
                Debug.Log($"Notification: {message}");
            }
        }
        
        #endregion
        
        #region Event Handlers
        
        private void OnShowScreenEvent(ShowScreenEvent evt)
        {
            ShowScreen(evt.ScreenName, evt.Data);
        }
        
        private void OnHideScreenEvent(HideScreenEvent evt)
        {
            HideScreen(evt.ScreenName);
        }
        
        private void OnShowPopupEvent(ShowPopupEvent evt)
        {
            ShowPopup(evt.PopupName, evt.Data, evt.BlockInput);
        }
        
        private void OnHidePopupEvent(HidePopupEvent evt)
        {
            HidePopup(evt.PopupName);
        }
        
        private void OnShowNotificationEvent(ShowNotificationEvent evt)
        {
            ShowNotification(evt.Message, evt.Type, evt.Duration);
        }
        
        private void OnRefreshUIEvent(RefreshUIEvent evt)
        {
            // Refresh all screens and popups
            foreach (var screen in _screenDictionary.Values)
            {
                if (screen.IsVisible && screen is IRefreshable refreshableScreen)
                {
                    refreshableScreen.RefreshUI();
                }
            }
            
            foreach (var popup in _popupDictionary.Values)
            {
                if (popup.IsVisible && popup is IRefreshable refreshablePopup)
                {
                    refreshablePopup.RefreshUI();
                }
            }
        }
        
        #endregion
        
        #region Public Utilities
        
        /// <summary>
        /// Get a screen by name
        /// </summary>
        public T GetScreen<T>(string screenName) where T : UIScreen
        {
            if (_screenDictionary.TryGetValue(screenName, out var screen))
            {
                return screen as T;
            }
            return null;
        }
        
        /// <summary>
        /// Get a popup by name
        /// </summary>
        public T GetPopup<T>(string popupName) where T : UIPopup
        {
            if (_popupDictionary.TryGetValue(popupName, out var popup))
            {
                return popup as T;
            }
            return null;
        }
        
        /// <summary>
        /// Check if a screen is currently visible
        /// </summary>
        public bool IsScreenVisible(string screenName)
        {
            return _screenDictionary.TryGetValue(screenName, out var screen) && screen.IsVisible;
        }
        
        /// <summary>
        /// Check if a popup is currently visible
        /// </summary>
        public bool IsPopupVisible(string popupName)
        {
            return _popupDictionary.TryGetValue(popupName, out var popup) && popup.IsVisible;
        }
        
        #endregion
        
        #region Debug
        
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        public void DebugLogUIState()
        {
            Debug.Log("=== UI Manager State ===");
            Debug.Log($"Current Screen: {_currentScreen?.ScreenName ?? "None"}");
            Debug.Log($"Screen History: {string.Join(" -> ", _screenHistory.Reverse())}");
            Debug.Log($"Visible Popups: {string.Join(", ", _popupDictionary.Values.Where(p => p.IsVisible).Select(p => p.PopupName))}");
            Debug.Log("=== End UI State ===");
        }
        
        #endregion
    }
    
    /// <summary>
    /// Interface for UI components that can be refreshed
    /// </summary>
    public interface IRefreshable
    {
        void RefreshUI();
    }
} 