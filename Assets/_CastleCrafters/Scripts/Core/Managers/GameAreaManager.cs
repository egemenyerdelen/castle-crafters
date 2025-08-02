using UnityEngine;
using UnityEngine.InputSystem;
using _CastleCrafters.Scripts.Events;
using _CastleCrafters.Scripts.Events.GameEvents;
using _CastleCrafters.Scripts.Core;

namespace _CastleCrafters.Scripts.Core.Managers
{
    /// <summary>
    /// Manages different game areas within a single scene by activating/deactivating GameObject hierarchies
    /// This enables seamless transitions between puzzle mode, castle building, and menu states
    /// </summary>
    public class GameAreaManager : Singleton<GameAreaManager>
    {
        [Header("Game Areas")]
        [SerializeField] private GameObject mainMenuArea;
        [SerializeField] private GameObject puzzleGameArea;
        [SerializeField] private GameObject castleBuildingArea;
        
        [Header("Shared Systems")]
        [SerializeField] private GameObject uiCanvas;
        [SerializeField] private GameObject coreSystemsArea;
        
        [Header("Debug")]
        [SerializeField] private bool debugMode = false;
        [SerializeField] private bool logTransitions = true;
        
        // Current active area
        private GameObject currentActiveArea;
        private GameState lastGameState = GameState.Loading;
        
        #region Unity Lifecycle
        
        protected override void Awake()
        {
            base.Awake();
            
            // Validate references
            ValidateAreaReferences();
        }
        
        private void Start()
        {
            // Subscribe to game state changes
            EventBus.Instance?.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            
            // Initialize with main menu active
            ActivateArea(mainMenuArea, GameState.MainMenu);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            
            // Unsubscribe from events
            EventBus.Instance?.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
        }
        
        #endregion
        
        #region Area Management
        
        /// <summary>
        /// Activates a specific game area and deactivates others
        /// </summary>
        private void ActivateArea(GameObject targetArea, GameState gameState)
        {
            if (targetArea == null)
            {
                Debug.LogError($"[GameAreaManager] Target area is null for state: {gameState}");
                return;
            }
            
            // Deactivate current area if different
            if (currentActiveArea != null && currentActiveArea != targetArea)
            {
                if (logTransitions)
                    Debug.Log($"[GameAreaManager] Deactivating: {currentActiveArea.name}");
                    
                currentActiveArea.SetActive(false);
            }
            
            // Activate new area
            if (!targetArea.activeInHierarchy)
            {
                if (logTransitions)
                    Debug.Log($"[GameAreaManager] Activating: {targetArea.name} for state: {gameState}");
                    
                targetArea.SetActive(true);
            }
            
            currentActiveArea = targetArea;
            lastGameState = gameState;
            
            // Ensure shared systems are always active
            EnsureSharedSystemsActive();
        }
        
        /// <summary>
        /// Ensures core systems and UI remain active across all states
        /// </summary>
        private void EnsureSharedSystemsActive()
        {
            if (uiCanvas != null && !uiCanvas.activeInHierarchy)
            {
                uiCanvas.SetActive(true);
                if (debugMode)
                    Debug.Log("[GameAreaManager] Reactivated UI Canvas");
            }
            
            if (coreSystemsArea != null && !coreSystemsArea.activeInHierarchy)
            {
                coreSystemsArea.SetActive(true);
                if (debugMode)
                    Debug.Log("[GameAreaManager] Reactivated Core Systems");
            }
        }
        
        /// <summary>
        /// Notifies puzzle area components that they are now active and ready
        /// </summary>
        private void NotifyPuzzleAreaActivated()
        {
            if (puzzleGameArea == null) return;
            
            var sceneHelper = puzzleGameArea.GetComponent<SceneMergeHelper>();
            if (sceneHelper != null)
            {
                sceneHelper.OnPuzzleAreaActivated();
            }
            
            if (debugMode)
                Debug.Log("[GameAreaManager] Notified puzzle area components of activation");
        }
        
        #endregion
        
        #region Event Handlers
        
        private void OnGameStateChanged(GameStateChangedEvent evt)
        {
            if (debugMode)
                Debug.Log($"[GameAreaManager] State change: {evt.PreviousState} -> {evt.NewState}");
            
            switch (evt.NewState)
            {
                case GameState.MainMenu:
                    ActivateArea(mainMenuArea, GameState.MainMenu);
                    break;
                    
                case GameState.Playing:
                    ActivateArea(puzzleGameArea, GameState.Playing);
                    // Notify puzzle components they're now active
                    NotifyPuzzleAreaActivated();
                    break;
                    
                case GameState.Building:
                    ActivateArea(castleBuildingArea, GameState.Building);
                    break;
                    
                case GameState.Paused:
                    // Keep current area active, just pause game logic
                    // UI will handle showing pause menu
                    break;
                    
                case GameState.GameOver:
                    // Keep current area active, show game over UI
                    break;
                    
                case GameState.Loading:
                    // Could show loading screen
                    break;
            }
        }
        
        #endregion
        
        #region Public Interface
        
        /// <summary>
        /// Manually activate a specific area (for editor testing)
        /// </summary>
        public void ActivateArea(string areaName)
        {
            GameObject targetArea = null;
            GameState targetState = GameState.MainMenu;
            
            switch (areaName.ToLower())
            {
                case "mainmenu":
                case "menu":
                    targetArea = mainMenuArea;
                    targetState = GameState.MainMenu;
                    break;
                    
                case "puzzle":
                case "playing":
                    targetArea = puzzleGameArea;
                    targetState = GameState.Playing;
                    break;
                    
                case "castle":
                case "building":
                    targetArea = castleBuildingArea;
                    targetState = GameState.Building;
                    break;
            }
            
            if (targetArea != null)
            {
                ActivateArea(targetArea, targetState);
            }
            else
            {
                Debug.LogWarning($"[GameAreaManager] Unknown area name: {areaName}");
            }
        }
        
        /// <summary>
        /// Get the currently active area
        /// </summary>
        public GameObject GetCurrentActiveArea()
        {
            return currentActiveArea;
        }
        
        /// <summary>
        /// Check if a specific area is currently active
        /// </summary>
        public bool IsAreaActive(GameObject area)
        {
            return currentActiveArea == area && area != null && area.activeInHierarchy;
        }
        
        #endregion
        
        #region Validation & Debug
        
        private void ValidateAreaReferences()
        {
            if (mainMenuArea == null)
                Debug.LogWarning("[GameAreaManager] Main Menu Area not assigned!");
                
            if (puzzleGameArea == null)
                Debug.LogWarning("[GameAreaManager] Puzzle Game Area not assigned!");
                
            if (castleBuildingArea == null)
                Debug.LogWarning("[GameAreaManager] Castle Building Area not assigned!");
                
            if (uiCanvas == null)
                Debug.LogWarning("[GameAreaManager] UI Canvas not assigned!");
                
            if (coreSystemsArea == null)
                Debug.LogWarning("[GameAreaManager] Core Systems Area not assigned!");
        }
        
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        private void Update()
        {
            // Debug shortcuts in editor using new Input System
            if (debugMode && Application.isEditor && Keyboard.current != null)
            {
                if (Keyboard.current.digit1Key.wasPressedThisFrame)
                    ActivateArea("menu");
                else if (Keyboard.current.digit2Key.wasPressedThisFrame)
                    ActivateArea("puzzle");
                else if (Keyboard.current.digit3Key.wasPressedThisFrame)
                    ActivateArea("castle");
            }
        }
        
        #endregion
    }
} 