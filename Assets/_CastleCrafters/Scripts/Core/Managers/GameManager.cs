using UnityEngine;
using _CastleCrafters.Scripts.Events;
using _CastleCrafters.Scripts.Events.GameEvents;

namespace _CastleCrafters.Scripts.Core.Managers
{
    /// <summary>
    /// Central game controller that manages the overall game lifecycle, 
    /// initialization order, and coordinates between all major systems
    /// </summary>
    public class GameManager : Singleton<GameManager>
    {
        [Header("Game State")]
        [SerializeField] private GameState currentState = GameState.Loading;
        [SerializeField] private GameState previousState = GameState.Loading;
        
        [Header("Debug")]
        [SerializeField] private bool debugMode = false;
        
        public GameState CurrentState => currentState;
        public bool IsDebugMode => debugMode;
        
        #region Unity Lifecycle
        
        protected override void Awake()
        {
            base.Awake();
            InitializeCore();
        }
        
        private void Start()
        {
            InitializeGame();
        }
        
        #endregion
        
        #region Game Initialization
        
        private void InitializeCore()
        {
            if (debugMode)
                Debug.Log("[GameManager] Initializing core systems...");
                
            // Set target frame rate for mobile optimization
            Application.targetFrameRate = 60;
            
            // Initialize EventBus first (other systems depend on it)
            InitializeEventBus();
            
            // Initialize AudioManager
            InitializeAudioManager();
        }
        
        private void InitializeGame()
        {
            // Start in MainMenu state for proper UI flow
            // This ensures the main menu buttons are properly interactable
            ChangeState(GameState.MainMenu);
            
            if (debugMode)
                Debug.Log("[GameManager] Game initialization complete! Starting in MainMenu state.");
        }
        
        private void InitializeEventBus()
        {
            // EventBus will be initialized when we create it
            if (debugMode)
                Debug.Log("[GameManager] EventBus initialized");
        }
        
        private void InitializeAudioManager()
        {
            // AudioManager will be initialized when we access its Instance
            if (AudioManager.Instance != null && debugMode)
                Debug.Log("[GameManager] AudioManager initialized");
        }
        
        #endregion
        
        #region Game State Management
        
        public void ChangeState(GameState newState)
        {
            if (currentState == newState) return;
            
            GameState oldState = currentState;
            
            // Store previous state only when pausing (not when changing between other states)
            if (newState == GameState.Paused)
            {
                previousState = currentState;
            }
            
            currentState = newState;
            
            if (debugMode)
                Debug.Log($"[GameManager] State changed: {oldState} -> {newState}");
            
            // Broadcast state change event
            EventBus.Instance?.Publish(new GameStateChangedEvent(oldState, newState));
            
            HandleStateChange(newState);
        }
        
        private void HandleStateChange(GameState newState)
        {
            switch (newState)
            {
                case GameState.Loading:
                    HandleLoadingState();
                    break;
                case GameState.MainMenu:
                    HandleMainMenuState();
                    break;
                case GameState.Playing:
                    HandlePlayingState();
                    break;
                case GameState.Building:
                    HandleBuildingState();
                    break;
                case GameState.Paused:
                    HandlePausedState();
                    break;
                case GameState.GameOver:
                    HandleGameOverState();
                    break;
            }
        }
        
        private void HandleLoadingState()
        {
            // Show loading screen, initialize systems
        }
        
        private void HandleMainMenuState()
        {
            // Show main menu, prepare for gameplay
        }
        
        private void HandlePlayingState()
        {
            // Active puzzle gameplay
            Time.timeScale = 1f;
        }
        
        private void HandleBuildingState()
        {
            // Castle building mode
            Time.timeScale = 1f;
        }
        
        private void HandlePausedState()
        {
            // Pause the game
            Time.timeScale = 0f;
        }
        
        private void HandleGameOverState()
        {
            // Handle game over logic
        }
        
        #endregion
        
        #region Public Interface
        
        public void PauseGame()
        {
            if (currentState == GameState.Playing || currentState == GameState.Building)
            {
                ChangeState(GameState.Paused);
            }
        }
        
        public void ResumeGame()
        {
            if (currentState == GameState.Paused)
            {
                // Resume to the previous state (could be Playing or Building)
                ChangeState(previousState);
            }
        }
        
        public void StartPuzzle()
        {
            ChangeState(GameState.Playing);
        }
        
        public void StartBuilding()
        {
            ChangeState(GameState.Building);
        }
        
        public void ReturnToMenu()
        {
            ChangeState(GameState.MainMenu);
        }
        
        /// <summary>
        /// Debug method to quickly start puzzle mode during development
        /// </summary>
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        public void DebugStartPuzzle()
        {
            if (debugMode)
                Debug.Log("[GameManager] Debug: Starting puzzle mode");
            StartPuzzle();
        }
        
        #endregion
        
        #region Application Lifecycle
        
        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && (currentState == GameState.Playing || currentState == GameState.Building))
            {
                PauseGame();
            }
            else if (!pauseStatus && currentState == GameState.Paused)
            {
                ResumeGame();
            }
        }
        
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && (currentState == GameState.Playing || currentState == GameState.Building))
            {
                PauseGame();
            }
            else if (hasFocus && currentState == GameState.Paused)
            {
                ResumeGame();
            }
        }
        
        #endregion
    }
    
    /// <summary>
    /// Defines the possible game states
    /// </summary>
    public enum GameState
    {
        Loading,
        MainMenu,
        Playing,    // Match-3 puzzle active
        Building,   // Castle building active
        Paused,
        GameOver
    }
} 