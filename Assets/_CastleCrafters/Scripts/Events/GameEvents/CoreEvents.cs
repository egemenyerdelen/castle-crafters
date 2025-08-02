using _CastleCrafters.Scripts.Core.Managers;

namespace _CastleCrafters.Scripts.Events.GameEvents
{
    #region Game State Events
    
    /// <summary>
    /// Fired when the game state changes
    /// </summary>
    public struct GameStateChangedEvent : IGameEvent
    {
        public GameState PreviousState { get; }
        public GameState NewState { get; }
        
        public GameStateChangedEvent(GameState previousState, GameState newState)
        {
            PreviousState = previousState;
            NewState = newState;
        }
    }
    
    /// <summary>
    /// Fired when the game is paused
    /// </summary>
    public struct GamePausedEvent : IGameEvent
    {
        public bool IsPaused { get; }
        
        public GamePausedEvent(bool isPaused)
        {
            IsPaused = isPaused;
        }
    }
    
    #endregion
    
    #region Resource Events
    
    /// <summary>
    /// Fired when player resources change
    /// </summary>
    public struct ResourceChangedEvent : IGameEvent
    {
        public ResourceType ResourceType { get; }
        public int PreviousAmount { get; }
        public int NewAmount { get; }
        public int Change { get; }
        
        public ResourceChangedEvent(ResourceType resourceType, int previousAmount, int newAmount)
        {
            ResourceType = resourceType;
            PreviousAmount = previousAmount;
            NewAmount = newAmount;
            Change = newAmount - previousAmount;
        }
    }
    
    /// <summary>
    /// Fired when resources are earned (puzzle completion, etc.)
    /// </summary>
    public struct ResourceEarnedEvent : IGameEvent
    {
        public ResourceType ResourceType { get; }
        public int Amount { get; }
        public string Source { get; }
        
        public ResourceEarnedEvent(ResourceType resourceType, int amount, string source = "Unknown")
        {
            ResourceType = resourceType;
            Amount = amount;
            Source = source;
        }
    }
    
    /// <summary>
    /// Fired when resources are spent (building, upgrades, etc.)
    /// </summary>
    public struct ResourceSpentEvent : IGameEvent
    {
        public ResourceType ResourceType { get; }
        public int Amount { get; }
        public string Purpose { get; }
        
        public ResourceSpentEvent(ResourceType resourceType, int amount, string purpose = "Unknown")
        {
            ResourceType = resourceType;
            Amount = amount;
            Purpose = purpose;
        }
    }
    
    #endregion
    
    #region Puzzle Events
    
    /// <summary>
    /// Fired when a puzzle level starts
    /// </summary>
    public struct PuzzleLevelStartedEvent : IGameEvent
    {
        public int LevelId { get; }
        public string LevelName { get; }
        
        public PuzzleLevelStartedEvent(int levelId, string levelName = "")
        {
            LevelId = levelId;
            LevelName = levelName;
        }
    }
    
    /// <summary>
    /// Fired when a puzzle level is completed
    /// </summary>
    public struct PuzzleLevelCompletedEvent : IGameEvent
    {
        public int LevelId { get; }
        public int Score { get; }
        public int Stars { get; }
        public bool IsNewRecord { get; }
        
        public PuzzleLevelCompletedEvent(int levelId, int score, int stars, bool isNewRecord = false)
        {
            LevelId = levelId;
            Score = score;
            Stars = stars;
            IsNewRecord = isNewRecord;
        }
    }
    
    /// <summary>
    /// Fired when a match is made in the puzzle
    /// </summary>
    public struct MatchMadeEvent : IGameEvent
    {
        public int TileCount { get; }
        public int Score { get; }
        public bool IsSpecialMatch { get; }
        
        public MatchMadeEvent(int tileCount, int score, bool isSpecialMatch = false)
        {
            TileCount = tileCount;
            Score = score;
            IsSpecialMatch = isSpecialMatch;
        }
    }
    
    #endregion
    
    #region Building Events
    
    /// <summary>
    /// Fired when a building is placed in the castle
    /// </summary>
    public struct BuildingPlacedEvent : IGameEvent
    {
        public string BuildingId { get; }
        public int BuildingLevel { get; }
        
        public BuildingPlacedEvent(string buildingId, int buildingLevel = 1)
        {
            BuildingId = buildingId;
            BuildingLevel = buildingLevel;
        }
    }
    
    /// <summary>
    /// Fired when a building is upgraded
    /// </summary>
    public struct BuildingUpgradedEvent : IGameEvent
    {
        public string BuildingId { get; }
        public int PreviousLevel { get; }
        public int NewLevel { get; }
        
        public BuildingUpgradedEvent(string buildingId, int previousLevel, int newLevel)
        {
            BuildingId = buildingId;
            PreviousLevel = previousLevel;
            NewLevel = newLevel;
        }
    }
    
    /// <summary>
    /// Fired when a building is selected for interaction
    /// </summary>
    public struct BuildingSelectedEvent : IGameEvent
    {
        public string UniqueBuildingId { get; }
        public string BuildingId { get; }
        public int Level { get; }
        
        public BuildingSelectedEvent(string uniqueBuildingId, string buildingId, int level)
        {
            UniqueBuildingId = uniqueBuildingId;
            BuildingId = buildingId;
            Level = level;
        }
    }
    
    /// <summary>
    /// Fired when building placement mode is started
    /// </summary>
    public struct BuildingPlacementStartedEvent : IGameEvent
    {
        public string BuildingId { get; }
        
        public BuildingPlacementStartedEvent(string buildingId)
        {
            BuildingId = buildingId;
        }
    }
    
    /// <summary>
    /// Fired when building placement mode is cancelled
    /// </summary>
    public struct BuildingPlacementCancelledEvent : IGameEvent
    {
        // No explicit constructor needed - struct has implicit parameterless constructor
    }
    
    #endregion
    
    #region Score Events
    
    /// <summary>
    /// Fired when the player's score changes in a puzzle
    /// </summary>
    public struct ScoreChangedEvent : IGameEvent
    {
        public int PreviousScore { get; }
        public int NewScore { get; }
        public int Change { get; }
        
        public ScoreChangedEvent(int previousScore, int newScore)
        {
            PreviousScore = previousScore;
            NewScore = newScore;
            Change = newScore - previousScore;
        }
    }
    
    /// <summary>
    /// Fired when the remaining moves change in a puzzle
    /// </summary>
    public struct MovesChangedEvent : IGameEvent
    {
        public int PreviousMoves { get; }
        public int RemainingMoves { get; }
        public int MovesUsed { get; }
        
        public MovesChangedEvent(int previousMoves, int remainingMoves)
        {
            PreviousMoves = previousMoves;
            RemainingMoves = remainingMoves;
            MovesUsed = previousMoves - remainingMoves;
        }
    }
    
    #endregion
    
    #region UI Events
    
    /// <summary>
    /// Fired when a UI panel should be shown
    /// </summary>
    public struct ShowUIEvent : IGameEvent
    {
        public string PanelName { get; }
        public object Data { get; }
        
        public ShowUIEvent(string panelName, object data = null)
        {
            PanelName = panelName;
            Data = data;
        }
    }
    
    /// <summary>
    /// Fired when a UI panel should be hidden
    /// </summary>
    public struct HideUIEvent : IGameEvent
    {
        public string PanelName { get; }
        
        public HideUIEvent(string panelName)
        {
            PanelName = panelName;
        }
    }
    
    #endregion
    
    /// <summary>
    /// Enum for different resource types in the game
    /// </summary>
    public enum ResourceType
    {
        Wood,
        Stone,
        Gold,
        Gems,
        Experience
    }
} 