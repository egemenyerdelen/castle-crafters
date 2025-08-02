using _CastleCrafters.Scripts.Core.Managers;
using _CastleCrafters.Scripts.Data.Levels;
using _CastleCrafters.Scripts.Events;
using _CastleCrafters.Scripts.Events.GameEvents;
using _CastleCrafters.Scripts.Puzzle.Core;
using _CastleCrafters.Scripts.UI.Components;
using _CastleCrafters.Scripts.UI.Core;
using _CastleCrafters.Scripts.UI.Popups;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _CastleCrafters.Scripts.UI.HUD
{
    /// <summary>
    /// Main HUD displayed during puzzle gameplay
    /// </summary>
    public class GameHUD : UIScreen, IRefreshable
    {
        [Header("Top Bar")]
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button homeButton;
        [SerializeField] private ResourceDisplay[] resourceDisplays;
        
        [Header("Game Info")]
        [SerializeField] private TextMeshProUGUI scoreText;
        [SerializeField] private TextMeshProUGUI movesText;
        [SerializeField] private TextMeshProUGUI levelText;
        [SerializeField] private Slider timerSlider; // Optional, for timed levels
        
        [Header("Goal Panel")]
        [SerializeField] private GameObject goalPanel;
        [SerializeField] private Transform goalContainer;
        [SerializeField] private GameObject goalItemPrefab;
        
        [Header("Power-ups")]
        [SerializeField] private Button[] powerupButtons;
        [SerializeField] private TextMeshProUGUI[] powerupCountTexts;
        
        [Header("Progress")]
        [SerializeField] private Slider levelProgressSlider;
        [SerializeField] private TextMeshProUGUI progressText;
        
        private PuzzleManager puzzleManager;
        private int currentScore = 0;
        private int currentMoves = 0;
        private float remainingTime = 0f;
        
        protected override void Awake()
        {
            base.Awake();
            
            // Set screen name
            screenName = "GameHUD";
        }
        
        protected override void Start()
        {
            base.Start();
            
            // Get puzzle manager reference
            puzzleManager = PuzzleManager.Instance;
            
            // Setup button listeners
            SetupButtons();
            
            // Subscribe to game events
            EventBus.Instance?.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Instance?.Subscribe<ScoreChangedEvent>(OnScoreChanged);
            EventBus.Instance?.Subscribe<MovesChangedEvent>(OnMovesChanged);
            EventBus.Instance?.Subscribe<PuzzleLevelStartedEvent>(OnPuzzleLevelStarted);
            EventBus.Instance?.Subscribe<PuzzleLevelCompletedEvent>(OnPuzzleLevelComplete);
        }
        
        protected override void OnDestroy()
        {
            // Cleanup button listeners
            CleanupButtons();
            
            // Unsubscribe from events
            EventBus.Instance?.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Instance?.Unsubscribe<ScoreChangedEvent>(OnScoreChanged);
            EventBus.Instance?.Unsubscribe<MovesChangedEvent>(OnMovesChanged);
            EventBus.Instance?.Unsubscribe<PuzzleLevelStartedEvent>(OnPuzzleLevelStarted);
            EventBus.Instance?.Unsubscribe<PuzzleLevelCompletedEvent>(OnPuzzleLevelComplete);
            
            base.OnDestroy();
        }
        
        private void Update()
        {
            // Update timer if it's a timed level
            if (timerSlider != null && timerSlider.gameObject.activeInHierarchy)
            {
                UpdateTimer();
            }
        }
        
        #region Button Setup
        
        private void SetupButtons()
        {
            if (pauseButton != null)
                pauseButton.onClick.AddListener(OnPauseButtonClick);
                
            if (homeButton != null)
                homeButton.onClick.AddListener(OnHomeButtonClick);
            
            // Setup powerup buttons
            for (int i = 0; i < powerupButtons.Length; i++)
            {
                if (powerupButtons[i] != null)
                {
                    int powerupIndex = i; // Capture for lambda
                    powerupButtons[i].onClick.AddListener(() => OnPowerupButtonClick(powerupIndex));
                }
            }
        }
        
        private void CleanupButtons()
        {
            if (pauseButton != null)
                pauseButton.onClick.RemoveListener(OnPauseButtonClick);
                
            if (homeButton != null)
                homeButton.onClick.RemoveListener(OnHomeButtonClick);
            
            // Cleanup powerup buttons
            for (int i = 0; i < powerupButtons.Length; i++)
            {
                if (powerupButtons[i] != null)
                {
                    powerupButtons[i].onClick.RemoveAllListeners();
                }
            }
        }
        
        #endregion
        
        #region Button Handlers
        
        private void OnPauseButtonClick()
        {
            EventBus.Instance?.Publish(new ButtonClickEvent("Pause", screenName));
            
            // Pause the game
            EventBus.Instance?.Publish(new GameStateChangedEvent(GameState.Playing, GameState.Paused));
            
            // Show pause popup
            EventBus.Instance?.Publish(new ShowPopupEvent("PausePopup"));
        }
        
        private void OnHomeButtonClick()
        {
            EventBus.Instance?.Publish(new ButtonClickEvent("Home", screenName));
            
            // Show confirmation popup with proper data and actions
            var confirmationData = new ConfirmationData
            {
                title = "Return to Main Menu",
                message = "Are you sure you want to return to the main menu?\n\nYour current progress in this level will be lost.",
                confirmButtonText = "Yes, Leave",
                cancelButtonText = "Cancel",
                showCancelButton = true,
                onConfirm = OnConfirmReturnToMenu,
                onCancel = null // Just close the popup
            };
            
            EventBus.Instance?.Publish(new ShowPopupEvent("ConfirmationPopup", confirmationData));
        }
        
        private void OnPowerupButtonClick(int powerupIndex)
        {
            EventBus.Instance?.Publish(new ButtonClickEvent($"Powerup_{powerupIndex}", screenName));
            
            // TODO: Implement powerup usage
            Debug.Log($"Powerup {powerupIndex} clicked");
        }
        
        /// <summary>
        /// Handle the confirmation to return to main menu
        /// </summary>
        private void OnConfirmReturnToMenu()
        {
            // Change game state to main menu
            EventBus.Instance?.Publish(new GameStateChangedEvent(GameState.Playing, GameState.MainMenu));
            
            // Show the main menu screen
            EventBus.Instance?.Publish(new ShowScreenEvent("MainMenu"));
            
            if (puzzleManager != null)
            {
                // Reset the puzzle manager state
                puzzleManager.ResetGameState();
            }
        }
        
        #endregion
        
        #region Event Handlers
        
        private void OnGameStateChanged(GameStateChangedEvent evt)
        {
            switch (evt.NewState)
            {
                case GameState.Playing:
                    // Make sure HUD is visible during gameplay
                    if (!IsVisible)
                    {
                        Show();
                    }
                    RefreshUI();
                    break;
                    
                case GameState.Paused:
                    // Could dim the HUD or show pause overlay
                    break;
                    
                case GameState.MainMenu:
                case GameState.Building:
                    // Hide HUD when not in gameplay
                    Hide();
                    break;
            }
        }
        
        private void OnScoreChanged(ScoreChangedEvent evt)
        {
            currentScore = evt.NewScore;
            UpdateScoreDisplay();
        }
        
        private void OnMovesChanged(MovesChangedEvent evt)
        {
            currentMoves = evt.RemainingMoves;
            UpdateMovesDisplay();
        }
        
        private void OnPuzzleLevelStarted(PuzzleLevelStartedEvent evt)
        {
            // Reset and update UI for new level
            ResetForNewLevel();
            
            // Setup goals for the new level
            if (puzzleManager != null && puzzleManager.CurrentLevel != null)
            {
                SetupGoals(puzzleManager.CurrentLevel);
            }
        }
        
        private void OnPuzzleLevelComplete(PuzzleLevelCompletedEvent evt)
        {
            // Level completed, could show celebration or automatically transition
            Debug.Log($"Level {evt.LevelId} completed! Score: {evt.Score}, Stars: {evt.Stars}");
        }
        
        #endregion
        
        #region UI Updates
        
        public void RefreshUI()
        {
            // Ensure we have current values from PuzzleManager
            SynchronizeWithPuzzleManager();
            
            // Update all UI elements
            UpdateScoreDisplay();
            UpdateMovesDisplay();
            UpdateLevelDisplay();
            UpdateResourceDisplays();
            UpdatePowerupButtons();
            UpdateProgress();
        }
        
        /// <summary>
        /// Synchronize local UI state with PuzzleManager
        /// </summary>
        private void SynchronizeWithPuzzleManager()
        {
            if (puzzleManager != null)
            {
                currentScore = puzzleManager.CurrentScore;
                currentMoves = puzzleManager.MovesRemaining;
                remainingTime = puzzleManager.TimeRemaining;
            }
        }
        
        /// <summary>
        /// Reset UI state for a new level
        /// </summary>
        public void ResetForNewLevel()
        {
            // Reset local state
            currentScore = 0;
            currentMoves = 0;
            remainingTime = 0f;
            
            // Clear goal visuals
            if (goalContainer != null)
            {
                foreach (Transform child in goalContainer)
                {
                    Destroy(child.gameObject);
                }
            }
            
            // Synchronize with PuzzleManager and refresh UI
            SynchronizeWithPuzzleManager();
            RefreshUI();
        }
        
        private void UpdateScoreDisplay()
        {
            if (scoreText != null)
            {
                scoreText.text = FormatScore(currentScore);
            }
        }
        
        private void UpdateMovesDisplay()
        {
            if (movesText != null)
            {
                // Color code based on remaining moves
                Color textColor = Color.white;
                if (currentMoves <= 3)
                    textColor = Color.red;
                else if (currentMoves <= 5)
                    textColor = Color.yellow;
                
                movesText.text = currentMoves.ToString();
                movesText.color = textColor;
            }
        }
        
        private void UpdateLevelDisplay()
        {
            if (levelText != null && puzzleManager != null && puzzleManager.CurrentLevel != null)
            {
                levelText.text = $"Level {puzzleManager.CurrentLevel.LevelId}";
            }
        }
        
        private void UpdateResourceDisplays()
        {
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
        }
        
        private void UpdatePowerupButtons()
        {
            // TODO: Update powerup counts and button states
            for (int i = 0; i < powerupButtons.Length && i < powerupCountTexts.Length; i++)
            {
                if (powerupButtons[i] != null && powerupCountTexts[i] != null)
                {
                    // Placeholder values - replace with actual powerup counts
                    int powerupCount = 0; // Get from powerup manager
                    powerupCountTexts[i].text = powerupCount.ToString();
                    powerupButtons[i].interactable = powerupCount > 0;
                }
            }
        }
        
        private void UpdateProgress()
        {
            if (levelProgressSlider != null && puzzleManager != null)
            {
                // Calculate progress based on score or goals completed
                float progress = CalculateLevelProgress();
                levelProgressSlider.value = progress;
                
                if (progressText != null)
                {
                    progressText.text = $"{Mathf.RoundToInt(progress * 100)}%";
                }
            }
        }
        
        private void UpdateTimer()
        {
            if (puzzleManager != null && puzzleManager.CurrentLevel != null && puzzleManager.CurrentLevel.TimeLimit > 0)
            {
                remainingTime = puzzleManager.TimeRemaining;
                float maxTime = puzzleManager.CurrentLevel.TimeLimit;
                
                if (timerSlider != null)
                {
                    timerSlider.value = remainingTime / maxTime;
                    
                    // Color code the timer
                    var fillImage = timerSlider.fillRect.GetComponent<Image>();
                    if (fillImage != null)
                    {
                        if (remainingTime < maxTime * 0.2f)
                            fillImage.color = Color.red;
                        else if (remainingTime < maxTime * 0.5f)
                            fillImage.color = Color.yellow;
                        else
                            fillImage.color = Color.green;
                    }
                }
            }
        }
        
        #endregion
        
        #region Goal Management
        
        private void SetupGoals(PuzzleLevelData levelData)
        {
            if (goalPanel == null || goalContainer == null || goalItemPrefab == null)
                return;
            
            // Clear existing goals
            foreach (Transform child in goalContainer)
            {
                Destroy(child.gameObject);
            }
            
            // Create goal items
            if (levelData != null && levelData.Goals != null)
            {
                foreach (var goal in levelData.Goals)
                {
                    CreateGoalItem(goal);
                }
                
                goalPanel.SetActive(levelData.Goals.Length > 0);
            }
        }
        
        private void CreateGoalItem(LevelGoal goal)
        {
            GameObject goalItem = Instantiate(goalItemPrefab, goalContainer);
            
            // Setup goal item UI
            var goalText = goalItem.GetComponentInChildren<TextMeshProUGUI>();
            var goalImage = goalItem.GetComponentInChildren<Image>();
            
            if (goalText != null)
            {
                goalText.text = $"0/{goal.TargetAmount}"; // TODO: Track current progress
            }
            
            // TODO: Set appropriate icon based on goal type
        }
        
        #endregion
        
        #region Utility Methods
        
        private string FormatScore(int score)
        {
            if (score >= 1000000)
                return $"{score / 1000000f:F1}M";
            else if (score >= 1000)
                return $"{score / 1000f:F1}K";
            else
                return score.ToString();
        }
        
        private float CalculateLevelProgress()
        {
            // Simple progress calculation based on score
            // Replace with actual goal-based progress
            if (puzzleManager?.CurrentLevel?.ScoreTarget1Star > 0)
            {
                return Mathf.Clamp01((float)currentScore / puzzleManager.CurrentLevel.ScoreTarget1Star);
            }
            
            return 0f;
        }
        
        #endregion
        
        #region Screen Overrides
        
        protected override void OnShowComplete()
        {
            base.OnShowComplete();
            RefreshUI();
        }
        
        #endregion
    }
} 