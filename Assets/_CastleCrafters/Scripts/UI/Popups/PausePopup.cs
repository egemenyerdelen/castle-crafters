using _CastleCrafters.Scripts.Core.Managers;
using _CastleCrafters.Scripts.Events;
using _CastleCrafters.Scripts.Events.GameEvents;
using _CastleCrafters.Scripts.UI.Components;
using _CastleCrafters.Scripts.UI.Core;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace _CastleCrafters.Scripts.UI.Popups
{
    /// <summary>
    /// Popup displayed when the game is paused
    /// </summary>
    public class PausePopup : UIPopup, IRefreshable
    {
        [Header("Pause Buttons")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private Button quitButton;
        
        [Header("UI Elements")]
        [SerializeField] private TMPro.TextMeshProUGUI titleText;
        [SerializeField] private ResourceDisplay[] resourceDisplays; // Show current resources
        
        protected override void Awake()
        {
            base.Awake();
            
            // Set popup name
            popupName = "PausePopup";
            
            // Don't close on background click for pause menu
            closeOnBackgroundClick = false;
        }
        
        protected override void Start()
        {
            base.Start();
            
            // Setup button listeners
            SetupButtons();
            
            // Subscribe to events
            EventBus.Instance?.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
        }
        
        protected override void OnDestroy()
        {
            // Cleanup buttons
            CleanupButtons();
            
            // Unsubscribe from events
            EventBus.Instance?.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            
            base.OnDestroy();
        }
        
        #region Button Setup
        
        private void SetupButtons()
        {
            if (resumeButton != null)
                resumeButton.onClick.AddListener(OnResumeButtonClick);
                
            if (settingsButton != null)
                settingsButton.onClick.AddListener(OnSettingsButtonClick);
                
            if (mainMenuButton != null)
                mainMenuButton.onClick.AddListener(OnMainMenuButtonClick);
                
            if (quitButton != null)
                quitButton.onClick.AddListener(OnQuitButtonClick);
        }
        
        private void CleanupButtons()
        {
            if (resumeButton != null)
                resumeButton.onClick.RemoveListener(OnResumeButtonClick);
                
            if (settingsButton != null)
                settingsButton.onClick.RemoveListener(OnSettingsButtonClick);
                
            if (mainMenuButton != null)
                mainMenuButton.onClick.RemoveListener(OnMainMenuButtonClick);
                
            if (quitButton != null)
                quitButton.onClick.RemoveListener(OnQuitButtonClick);
        }
        
        #endregion
        
        #region Button Handlers
        
        private void OnResumeButtonClick()
        {
            EventBus.Instance?.Publish(new ButtonClickEvent("Resume", popupName));
            
            // Resume the game
            EventBus.Instance?.Publish(new GameStateChangedEvent(GameState.Paused, GameState.Playing));
            
            // Hide this popup
            Hide();
        }
        
        private void OnSettingsButtonClick()
        {
            EventBus.Instance?.Publish(new ButtonClickEvent("Settings", popupName));
            
            // Show settings popup
            EventBus.Instance?.Publish(new ShowPopupEvent("SettingsPopup"));
        }
        
        private void OnMainMenuButtonClick()
        {
            EventBus.Instance?.Publish(new ButtonClickEvent("MainMenu", popupName));
            
            // Show confirmation popup with proper data and actions
            var confirmationData = new ConfirmationData
            {
                title = "Return to Main Menu",
                message = "Are you sure you want to return to the main menu?\n\nYour current progress in this level will be lost.",
                confirmButtonText = "Yes, Leave",
                cancelButtonText = "Cancel",
                showCancelButton = true,
                onConfirm = OnConfirmReturnToMainMenu,
                onCancel = null // Just close the popup
            };
            
            EventBus.Instance?.Publish(new ShowPopupEvent("ConfirmationPopup", confirmationData));
        }
        
        private void OnQuitButtonClick()
        {
            EventBus.Instance?.Publish(new ButtonClickEvent("Quit", popupName));
            
            // Show quit confirmation popup with proper data and actions
            var confirmationData = new ConfirmationData
            {
                title = "Quit Game",
                message = "Are you sure you want to quit the game?\n\nAny unsaved progress will be lost.",
                confirmButtonText = "Yes, Quit",
                cancelButtonText = "Cancel",
                showCancelButton = true,
                confirmButtonColor = Color.red,
                onConfirm = OnConfirmQuitGame,
                onCancel = null // Just close the popup
            };
            
            EventBus.Instance?.Publish(new ShowPopupEvent("ConfirmationPopup", confirmationData));
        }
        
        /// <summary>
        /// Handle the confirmation to return to main menu from pause
        /// </summary>
        private void OnConfirmReturnToMainMenu()
        {
            // Hide this popup first
            Hide();
            
            // Change game state to main menu
            EventBus.Instance?.Publish(new GameStateChangedEvent(GameState.Paused, GameState.MainMenu));
            
            // Show the main menu screen
            EventBus.Instance?.Publish(new ShowScreenEvent("MainMenu"));
        }
        
        /// <summary>
        /// Handle the confirmation to quit the game
        /// </summary>
        private void OnConfirmQuitGame()
        {
            // Hide this popup first
            Hide();
            
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        
        #endregion
        
        #region Event Handlers
        
        private void OnGameStateChanged(GameStateChangedEvent evt)
        {
            switch (evt.NewState)
            {
                case GameState.Playing:
                    // Game resumed, hide pause popup
                    if (IsVisible)
                    {
                        Hide();
                    }
                    break;
                    
                case GameState.Paused:
                    // Game paused, show popup if not already visible
                    if (!IsVisible)
                    {
                        Show();
                    }
                    break;
                    
                case GameState.MainMenu:
                    // Returning to main menu, hide popup
                    if (IsVisible)
                    {
                        HideInstant();
                    }
                    break;
            }
        }
        
        #endregion
        
        #region IRefreshable Implementation
        
        public void RefreshUI()
        {
            // Update resource displays
            if (resourceDisplays != null)
            {
                foreach (var display in resourceDisplays)
                {
                    display?.RefreshUI();
                }
            }
            
            // Update title if needed
            if (titleText != null)
            {
                titleText.text = "Game Paused";
            }
        }
        
        #endregion
        
        #region Popup Overrides
        
        protected override void OnShowComplete()
        {
            base.OnShowComplete();
            
            // Pause the game time
            Time.timeScale = 0f;
            
            // Refresh UI
            RefreshUI();
        }
        
        protected override void OnHideComplete()
        {
            base.OnHideComplete();
            
            // Resume game time if we're playing
            var gameManager = GameManager.Instance;
            if (gameManager != null && gameManager.CurrentState == GameState.Playing)
            {
                Time.timeScale = 1f;
            }
        }
        
        protected override void OnDataReceived(object data)
        {
            base.OnDataReceived(data);
            
            // Handle any data passed to the pause popup
            // Could be used for context-specific pause screens
        }
        
        #endregion
        
        #region Input Handling
        
        private void Update()
        {
            // Handle input for resuming game (ESC key, back button on mobile)
            if (IsVisible)
            {
                var keyboard = Keyboard.current;
                if (keyboard != null)
                {
                    if (keyboard.escapeKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)
                    {
                        OnResumeButtonClick();
                    }
                }
            }
        }
        
        #endregion
    }
} 