using _CastleCrafters.Scripts.Core.Managers;
using _CastleCrafters.Scripts.Events;
using _CastleCrafters.Scripts.Events.GameEvents;
using _CastleCrafters.Scripts.UI.Components;
using _CastleCrafters.Scripts.UI.Core;
using _CastleCrafters.Scripts.UI.Popups;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace _CastleCrafters.Scripts.UI.Screens
{
    /// <summary>
    /// Main menu screen - entry point for the game
    /// </summary>
    public class MainMenuScreen : UIScreen, IRefreshable
    {
        [Header("Main Menu Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button castleButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        
        [Header("Resource Panel")]
        [SerializeField] private GameObject resourcePanel;
        [SerializeField] private ResourceDisplay[] resourceDisplays;
        
        [Header("Player Info")]
        [SerializeField] private TMPro.TextMeshProUGUI playerLevelText;
        [SerializeField] private Slider playerXPSlider;
        
        protected override void Awake()
        {
            base.Awake();
            
            // Set screen name
            screenName = "MainMenu";
        }
        
        protected override void Start()
        {
            base.Start();
            
            // Setup button listeners
            SetupButtons();
            
            // Subscribe to game state events
            EventBus.Instance?.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
        }
        
        protected override void OnDestroy()
        {
            // Cleanup button listeners
            CleanupButtons();
            
            // Unsubscribe from events
            EventBus.Instance?.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            
            base.OnDestroy();
        }
        
        #region Button Setup
        
        private void SetupButtons()
        {
            if (playButton != null)
                playButton.onClick.AddListener(OnPlayButtonClick);
                
            if (castleButton != null)
                castleButton.onClick.AddListener(OnCastleButtonClick);
                
            if (settingsButton != null)
                settingsButton.onClick.AddListener(OnSettingsButtonClick);
                
            if (quitButton != null)
                quitButton.onClick.AddListener(OnQuitButtonClick);
        }
        
        private void CleanupButtons()
        {
            if (playButton != null)
                playButton.onClick.RemoveListener(OnPlayButtonClick);
                
            if (castleButton != null)
                castleButton.onClick.RemoveListener(OnCastleButtonClick);
                
            if (settingsButton != null)
                settingsButton.onClick.RemoveListener(OnSettingsButtonClick);
                
            if (quitButton != null)
                quitButton.onClick.RemoveListener(OnQuitButtonClick);
        }
        
        #endregion
        
        #region Button Handlers
        
        private void OnPlayButtonClick()
        {
            EventBus.Instance?.Publish(new ButtonClickEvent("Play", screenName));
            
            // Show level selection screen
            EventBus.Instance?.Publish(new ShowScreenEvent("LevelSelect"));
        }
        
        private void OnCastleButtonClick()
        {
            EventBus.Instance?.Publish(new ButtonClickEvent("Castle", screenName));
            
            // Switch to building mode
            EventBus.Instance?.Publish(new GameStateChangedEvent(GameState.MainMenu, GameState.Building));
            
            // Show castle screen
            EventBus.Instance?.Publish(new ShowScreenEvent("CastleScreen"));
        }
        
        private void OnSettingsButtonClick()
        {
            EventBus.Instance?.Publish(new ButtonClickEvent("Settings", screenName));
            
            // Show settings popup
            EventBus.Instance?.Publish(new ShowPopupEvent("SettingsPopup"));
        }
        
        private void OnQuitButtonClick()
        {
            EventBus.Instance?.Publish(new ButtonClickEvent("Quit", screenName));
            
            // Show quit confirmation popup with proper data and actions
            var confirmationData = new ConfirmationData
            {
                title = "Quit Game",
                message = "Are you sure you want to quit Castle Crafters?",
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
        /// Handle the confirmation to quit the game
        /// </summary>
        private void OnConfirmQuitGame()
        {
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
            // Update UI based on game state
            switch (evt.NewState)
            {
                case GameState.MainMenu:
                    // We're back at main menu, refresh everything
                    RefreshUI();
                    break;
                    
                case GameState.Loading:
                    // Could show loading indicator
                    break;
                    
                case GameState.Playing:
                case GameState.Building:
                    // Hide main menu when entering game
                    Hide();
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
                foreach (var resourceDisplay in resourceDisplays)
                {
                    if (resourceDisplay != null)
                    {
                        resourceDisplay.RefreshUI();
                    }
                }
            }
            
            // Update player info
            UpdatePlayerInfo();
            
            // Update button states
            UpdateButtonStates();
        }
        
        #endregion
        
        #region Private Methods
        
        private void UpdatePlayerInfo()
        {
            // TODO: Implement player level/XP system
            // For now, show placeholder values
            
            if (playerLevelText != null)
            {
                playerLevelText.text = "Level 1"; // Replace with actual player level
            }
            
            if (playerXPSlider != null)
            {
                playerXPSlider.value = 0.3f; // Replace with actual XP progress
            }
        }
        
        private void UpdateButtonStates()
        {
            // Enable/disable buttons based on game state
            var gameManager = GameManager.Instance;
            if (gameManager == null) 
            {
                if (UnityEngine.Application.isEditor)
                    Debug.LogWarning("[MainMenuScreen] GameManager is null when updating button states");
                return;
            }
            
            bool buttonsEnabled = gameManager.CurrentState == GameState.MainMenu;
            
            if (UnityEngine.Application.isEditor)
                Debug.Log($"[MainMenuScreen] Updating button states - Current State: {gameManager.CurrentState}, Buttons Enabled: {buttonsEnabled}");
            
            if (playButton != null)
                playButton.interactable = buttonsEnabled;
                
            if (castleButton != null)
                castleButton.interactable = buttonsEnabled;
                
            if (settingsButton != null)
                settingsButton.interactable = buttonsEnabled;
                
            if (quitButton != null)
                quitButton.interactable = buttonsEnabled;
        }
        
        #endregion
        
        #region Screen Overrides
        
        protected override void OnShowComplete()
        {
            base.OnShowComplete();
            
            // Make sure we're in the correct game state first
            var gameManager = GameManager.Instance;
            if (gameManager != null && gameManager.CurrentState != GameState.MainMenu)
            {
                if (UnityEngine.Application.isEditor)
                    Debug.Log($"[MainMenuScreen] Correcting game state from {gameManager.CurrentState} to MainMenu");
                EventBus.Instance?.Publish(new GameStateChangedEvent(gameManager.CurrentState, GameState.MainMenu));
            }
            
            // Refresh UI when fully shown - this will update button states
            RefreshUI();
        }
        
        protected override void OnDataReceived(object data)
        {
            base.OnDataReceived(data);
            
            // Handle any data passed to the main menu
            // For example, returning from a game with results
            if (data is string message)
            {
                Debug.Log($"MainMenuScreen received message: {message}");
                // Could show a notification or popup based on the message
            }
        }
        
        #endregion
        
        #region Debug/Testing
        
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        private void Update()
        {
            // Debug shortcuts in editor using new Input System
            if (Keyboard.current != null)
            {
                if (Keyboard.current.pKey.wasPressedThisFrame)
                {
                    OnPlayButtonClick();
                }
                else if (Keyboard.current.cKey.wasPressedThisFrame)
                {
                    OnCastleButtonClick();
                }
                else if (Keyboard.current.sKey.wasPressedThisFrame)
                {
                    OnSettingsButtonClick();
                }
            }
        }
        
        [ContextMenu("Test Refresh UI")]
        private void TestRefreshUI()
        {
            RefreshUI();
        }
        
        #endregion
    }
} 