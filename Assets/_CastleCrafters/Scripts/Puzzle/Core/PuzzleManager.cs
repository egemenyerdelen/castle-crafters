using UnityEngine;
using _CastleCrafters.Scripts.Core;
using _CastleCrafters.Scripts.Core.Managers;
using _CastleCrafters.Scripts.Events;
using _CastleCrafters.Scripts.Data.Levels;
using _CastleCrafters.Scripts.Events.GameEvents;
using _CastleCrafters.Scripts.Puzzle.Board;
using _CastleCrafters.Scripts.Puzzle.Input;
using _CastleCrafters.Scripts.UI.Core;

namespace _CastleCrafters.Scripts.Puzzle.Core
{
    /// <summary>
    /// Central controller for the puzzle game system
    /// </summary>
    public class PuzzleManager : Singleton<PuzzleManager>
    {
        [Header("Current Level")]
        [SerializeField] private PuzzleLevelData currentLevel;
        
        [Header("Game State")]
        [SerializeField] private int currentScore = 0;
        [SerializeField] private int movesRemaining = 0;
        [SerializeField] private float timeRemaining = 0f;
        [SerializeField] private bool isGameActive = false;
        
        [Header("Components")]
        [SerializeField] private PuzzleBoard puzzleBoard;
        [SerializeField] private PuzzleInput puzzleInput;
        
        [Header("Debug")]
        [SerializeField] private bool debugMode = false;
        
        // Game statistics
        private int totalMatches = 0;
        private int currentCombo = 0;
        private float lastMatchTime = 0f;
        
        // Level completion state
        private bool levelGoalsMet = false;
        private bool waitingForMatchesToComplete = false;
        
        #region Properties
        
        public PuzzleLevelData CurrentLevel => currentLevel;
        public int CurrentScore => currentScore;
        public int MovesRemaining => movesRemaining;
        public float TimeRemaining => timeRemaining;
        public bool IsGameActive => isGameActive;
        public int TotalMatches => totalMatches;
        public int CurrentCombo => currentCombo;
        
        #endregion
        
        #region Unity Lifecycle
        
        private void Start()
        {
            // Subscribe to events
            EventBus.Instance.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Instance.Subscribe<MatchMadeEvent>(OnMatchMade);
            EventBus.Instance.Subscribe<LoadLevelEvent>(OnLoadLevelEvent);
            
            if (debugMode)
                Debug.Log("[PuzzleManager] Initialized and subscribed to events");
        }
        
        private void OnEnable()
        {
            // Just log that the puzzle manager is now active
            // Level will be started only when explicitly requested via LoadLevelEvent
            if (debugMode)
                Debug.Log("[PuzzleManager] Puzzle area activated - ready to receive level load requests");
        }
        
        private void Update()
        {
            if (isGameActive && currentLevel != null)
            {
                UpdateTimer();
                CheckWinConditions();
            }
        }
        
        protected override void OnDestroy()
        {
            // Unsubscribe from events
            if (EventBus.Instance != null)
            {
                EventBus.Instance.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
                EventBus.Instance.Unsubscribe<MatchMadeEvent>(OnMatchMade);
                EventBus.Instance.Unsubscribe<LoadLevelEvent>(OnLoadLevelEvent);
            }
            
            base.OnDestroy();
        }
        
        #endregion
        
        #region Public Interface
        
        /// <summary>
        /// Start a new puzzle level
        /// </summary>
        public void StartLevel(PuzzleLevelData levelData)
        {
            if (levelData == null)
            {
                Debug.LogError("[PuzzleManager] Cannot start level - levelData is null");
                return;
            }
            
            currentLevel = levelData;
            InitializeLevel();
            
            if (debugMode)
                Debug.Log($"[PuzzleManager] Started level: {levelData.LevelName}");
        }
        
        /// <summary>
        /// Make a move (swap two tiles)
        /// </summary>
        public bool MakeMove(Vector2Int pos1, Vector2Int pos2)
        {
            if (!isGameActive || movesRemaining <= 0)
                return false;
            
            if (puzzleBoard != null && puzzleBoard.SwapTiles(pos1, pos2))
            {
                int previousMoves = movesRemaining;
                movesRemaining--;
                
                // Broadcast moves changed event
                EventBus.Instance?.Publish(new MovesChangedEvent(previousMoves, movesRemaining));
                
                if (debugMode)
                    Debug.Log($"[PuzzleManager] Move made: {pos1} <-> {pos2}. Moves remaining: {movesRemaining}");
                
                return true;
            }
            
            return false;
        }
        
        /// <summary>
        /// Add score to current total
        /// </summary>
        public void AddScore(int points)
        {
            int previousScore = currentScore;
            currentScore += points;
            
            if (debugMode)
                Debug.Log($"[PuzzleManager] Score added: +{points}. Total: {currentScore}");
            
            // Broadcast score change event
            EventBus.Instance?.Publish(new ScoreChangedEvent(previousScore, currentScore));
        }
        
        /// <summary>
        /// Pause the current game
        /// </summary>
        public void PauseGame()
        {
            isGameActive = false;
            
            if (debugMode)
                Debug.Log("[PuzzleManager] Game paused");
        }
        
        /// <summary>
        /// Resume the current game
        /// </summary>
        public void ResumeGame()
        {
            isGameActive = true;
            
            if (debugMode)
                Debug.Log("[PuzzleManager] Game resumed");
        }
        
        /// <summary>
        /// Manually reset the game state (useful for testing or manual resets)
        /// </summary>
        public void ResetGameState()
        {
            currentScore = 0;
            movesRemaining = currentLevel?.MovesLimit ?? 0;
            timeRemaining = currentLevel?.TimeLimit ?? 0f;
            totalMatches = 0;
            currentCombo = 0;
            lastMatchTime = 0f;
            isGameActive = false;
            
            // Reset level completion state
            levelGoalsMet = false;
            waitingForMatchesToComplete = false;
            
            // Clear input selection
            if (puzzleInput != null)
            {
                puzzleInput.DisableInput();
            }
            
            // Broadcast state change events
            EventBus.Instance?.Publish(new ScoreChangedEvent(currentScore, 0));
            EventBus.Instance?.Publish(new MovesChangedEvent(movesRemaining, 0));
            
            if (debugMode)
                Debug.Log("[PuzzleManager] Game state manually reset");
        }
        
        #endregion
        
        #region Private Methods
        
        private void InitializeLevel()
        {
            // Initialize game state - this resets all values for the new level
            currentScore = 0;
            movesRemaining = currentLevel.MovesLimit;
            timeRemaining = currentLevel.TimeLimit;
            totalMatches = 0;
            currentCombo = 0;
            isGameActive = true;
            
            // Reset level completion state
            levelGoalsMet = false;
            waitingForMatchesToComplete = false;
            
            // Initialize board
            if (puzzleBoard != null)
            {
                puzzleBoard.InitializeBoard(currentLevel);
            }
            
            // Enable input
            if (puzzleInput != null)
            {
                puzzleInput.EnableInput();
            }
            
            // Broadcast level start event
            EventBus.Instance?.Publish(new PuzzleLevelStartedEvent(currentLevel.LevelId, currentLevel.LevelName));
        }
        
        private void UpdateTimer()
        {
            if (currentLevel.TimeLimit > 0)
            {
                timeRemaining -= Time.deltaTime;
                
                if (timeRemaining <= 0f)
                {
                    timeRemaining = 0f;
                    
                    // Wait for matches to complete before ending due to time limit
                    // This ensures cascading matches from the final move are processed
                    if (puzzleBoard != null && puzzleBoard.IsProcessing)
                    {
                        if (debugMode)
                            Debug.Log("[PuzzleManager] Time's up! Waiting for board to finish processing matches...");
                        return;
                    }
                    
                    // Reset any pending completion state since time ran out
                    waitingForMatchesToComplete = false;
                    levelGoalsMet = false;
                    
                    EndGame(false); // Time's up!
                }
            }
        }
        
        /// <summary>
        /// Check if the level should be completed.
        /// This method ensures that level completion waits for all cascading matches to finish
        /// before showing the victory popup, creating a better player experience.
        /// 
        /// Flow:
        /// 1. If goals are met but board is processing matches -> wait
        /// 2. When board finishes processing and goals are still met -> complete level
        /// 3. If moves run out, complete immediately regardless of match processing
        /// </summary>
        private void CheckWinConditions()
        {
            // Check if level goals are met
            bool goalsCurrentlyMet = IsLevelCompleted();
            
            // Don't check win conditions while board is still processing matches
            // This ensures all cascading matches complete before showing level completion
            if (puzzleBoard != null && puzzleBoard.IsProcessing)
            {
                if (goalsCurrentlyMet && !waitingForMatchesToComplete)
                {
                    levelGoalsMet = true;
                    waitingForMatchesToComplete = true;
                    if (debugMode)
                        Debug.Log("[PuzzleManager] Level goals met! Waiting for board to finish processing matches...");
                }
                return;
            }
            
            // If we were waiting for matches to complete and goals are still met, complete the level
            if (waitingForMatchesToComplete && levelGoalsMet && goalsCurrentlyMet)
            {
                waitingForMatchesToComplete = false;
                levelGoalsMet = false;
                
                if (debugMode)
                    Debug.Log("[PuzzleManager] Board finished processing matches - completing level now!");
                    
                EndGame(true);
                return;
            }
            
            // Check if moves are exhausted
            if (movesRemaining <= 0)
            {
                // Reset pending completion state since game is ending due to no moves
                waitingForMatchesToComplete = false;
                levelGoalsMet = false;
                EndGame(goalsCurrentlyMet);
                return;
            }
            
            // Check if level goals are met and board is not processing
            // Only end game if we're not already waiting for matches to complete
            if (goalsCurrentlyMet && !waitingForMatchesToComplete)
            {
                EndGame(true);
            }
        }
        
        private bool IsLevelCompleted()
        {
            if (currentLevel.Goals == null) return false;
            
            foreach (var goal in currentLevel.Goals)
            {
                switch (goal.GoalType)
                {
                    case LevelGoalType.Score:
                        if (currentScore < goal.TargetAmount)
                            return false;
                        break;
                    case LevelGoalType.Matches:
                        if (totalMatches < goal.TargetAmount)
                            return false;
                        break;
                    // Add more goal types as needed
                }
            }
            
            return true;
        }
        
        private void EndGame(bool isWin)
        {
            isGameActive = false;
            
            // Disable input
            if (puzzleInput != null)
            {
                puzzleInput.DisableInput();
            }
            
            if (isWin)
            {
                int starRating = currentLevel.GetStarRating(currentScore);
                CompleteLevel(starRating);
            }
            else
            {
                FailLevel();
            }
        }
        
        private void CompleteLevel(int starRating)
        {
            if (debugMode)
                Debug.Log($"[PuzzleManager] Level completed! Stars: {starRating}, Score: {currentScore}");
            
            // Award rewards
            var rewards = currentLevel.GetTotalRewards(starRating);
            foreach (var reward in rewards)
            {
                TokenInventory.Instance?.AddTokens(reward.Key, reward.Value, "Level Completion");
            }
            
            // Check if this is a new record
            string scoreKey = $"Level_{currentLevel.LevelId}_BestScore";
            int previousBestScore = PlayerPrefs.GetInt(scoreKey, 0);
            bool isNewRecord = currentScore > previousBestScore;
            
            // Broadcast completion event
            EventBus.Instance?.Publish(new PuzzleLevelCompletedEvent(
                currentLevel.LevelId, currentScore, starRating, isNewRecord));
            
            // Show level complete popup
            EventBus.Instance?.Publish(new ShowPopupEvent("LevelCompletePopup", new LevelCompleteData
            {
                Level = currentLevel.LevelId,
                World = 1, // Extract from level name if needed
                Score = currentScore,
                Stars = starRating,
                IsNewRecord = isNewRecord
            }));
        }
        
        private void FailLevel()
        {
            if (debugMode)
                Debug.Log($"[PuzzleManager] Level failed. Score: {currentScore}");
            
            // Broadcast failure event (could add a separate event type)
        }
        
        #endregion
        
        #region Event Handlers
        
        private void OnGameStateChanged(GameStateChangedEvent gameStateEvent)
        {
            switch (gameStateEvent.NewState)
            {
                case GameState.Playing:
                    ResumeGame();
                    break;
                case GameState.Paused:
                    PauseGame();
                    break;
                case GameState.MainMenu:
                    isGameActive = false;
                    break;
            }
        }
        
        private void OnMatchMade(MatchMadeEvent matchEvent)
        {
            totalMatches++;
            
            // Calculate combo multiplier
            if (Time.time - lastMatchTime < 2f) // 2 second combo window
            {
                currentCombo++;
            }
            else
            {
                currentCombo = 1;
            }
            
            lastMatchTime = Time.time;
            
            // Calculate score with combo multiplier
            int baseScore = matchEvent.Score;
            float comboMultiplier = 1f + (currentCombo - 1) * (currentLevel.ComboMultiplier - 1f);
            int finalScore = Mathf.RoundToInt(baseScore * comboMultiplier);
            
            AddScore(finalScore);
            
            if (debugMode)
                Debug.Log($"[PuzzleManager] Match processed: Base={baseScore}, Combo={currentCombo}x, Final={finalScore}");
        }
        
        private void OnLoadLevelEvent(LoadLevelEvent loadLevelEvent)
        {
            if (debugMode)
                Debug.Log($"[PuzzleManager] Loading level: {loadLevelEvent.LevelName}");
            
            // Try to load the level from Resources
            PuzzleLevelData levelData = Resources.Load<PuzzleLevelData>($"LevelData/{loadLevelEvent.LevelName}");
            
            if (levelData != null)
            {
                // Switch to playing state first
                EventBus.Instance?.Publish(new GameStateChangedEvent(GameState.MainMenu, GameState.Playing));
                
                // Start the level with a delay to ensure puzzle area is fully active
                StartCoroutine(DelayedLevelStart(levelData));
            }
            else
            {
                Debug.LogError($"[PuzzleManager] Could not load level: {loadLevelEvent.LevelName}");
            }
        }
        
        private System.Collections.IEnumerator DelayedLevelStart(PuzzleLevelData levelData)
        {
            // Wait until the puzzle area is active and all components are ready
            while (!gameObject.activeInHierarchy || (puzzleBoard != null && !puzzleBoard.gameObject.activeInHierarchy))
            {
                yield return null;
            }
            
            // Additional frame to ensure everything is properly initialized
            yield return null;
            
            if (debugMode)
                Debug.Log($"[PuzzleManager] Starting level after area activation: {levelData.LevelName}");
            
            StartLevel(levelData);
        }
        
        #endregion
    }
    

}