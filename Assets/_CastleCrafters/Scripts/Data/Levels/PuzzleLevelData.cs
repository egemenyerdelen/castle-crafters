using System.Collections.Generic;
using UnityEngine;
using _CastleCrafters.Scripts.Events;
using _CastleCrafters.Scripts.Events.GameEvents;

namespace _CastleCrafters.Scripts.Data.Levels
{
    /// <summary>
    /// ScriptableObject that defines a puzzle level configuration
    /// </summary>
    [CreateAssetMenu(fileName = "New Puzzle Level", menuName = "Castle Crafters/Levels/Puzzle Level")]
    public class PuzzleLevelData : ScriptableObject
    {
        [Header("Basic Info")]
        [SerializeField] private int levelId;
        [SerializeField] private string levelName = "Level 1";
        [SerializeField] private string description = "Match tiles to earn resources!";
        
        [Header("Board Configuration")]
        [SerializeField, Range(5, 10)] private int boardWidth = 8;
        [SerializeField, Range(5, 10)] private int boardHeight = 8;
        [SerializeField] private TileType[] availableTileTypes = { TileType.Wood, TileType.Stone, TileType.Gold };
        
        [Header("Level Goals")]
        [SerializeField] private LevelGoal[] goals;
        [SerializeField] private int movesLimit = 30;
        [SerializeField] private int timeLimit = 0; // 0 = no time limit
        
        [Header("Scoring")]
        [SerializeField] private int scoreTarget1Star = 1000;
        [SerializeField] private int scoreTarget2Star = 2000;
        [SerializeField] private int scoreTarget3Star = 3000;
        [SerializeField] private int baseMatchScore = 100;
        [SerializeField] private float comboMultiplier = 1.5f;
        
        [Header("Rewards")]
        [SerializeField] private LevelReward[] completionRewards;
        [SerializeField] private LevelReward[] starBonusRewards;
        
        #region Properties
        
        public int LevelId => levelId;
        public string LevelName => levelName;
        public string Description => description;
        public int BoardWidth => boardWidth;
        public int BoardHeight => boardHeight;
        public TileType[] AvailableTileTypes => availableTileTypes;
        public LevelGoal[] Goals => goals;
        public int MovesLimit => movesLimit;
        public int TimeLimit => timeLimit;
        public int ScoreTarget1Star => scoreTarget1Star;
        public int ScoreTarget2Star => scoreTarget2Star;
        public int ScoreTarget3Star => scoreTarget3Star;
        public int BaseMatchScore => baseMatchScore;
        public float ComboMultiplier => comboMultiplier;
        public LevelReward[] CompletionRewards => completionRewards;
        public LevelReward[] StarBonusRewards => starBonusRewards;
        
        #endregion
        
        #region Public Methods
        
        /// <summary>
        /// Get star rating based on score
        /// </summary>
        public int GetStarRating(int score)
        {
            if (score >= scoreTarget3Star) return 3;
            if (score >= scoreTarget2Star) return 2;
            if (score >= scoreTarget1Star) return 1;
            return 0;
        }
        
        /// <summary>
        /// Get total reward value for completion
        /// </summary>
        public Dictionary<ResourceType, int> GetTotalRewards(int starRating)
        {
            var totalRewards = new Dictionary<ResourceType, int>();
            
            // Add completion rewards
            foreach (var reward in completionRewards)
            {
                if (!totalRewards.ContainsKey(reward.ResourceType))
                    totalRewards[reward.ResourceType] = 0;
                totalRewards[reward.ResourceType] += reward.Amount;
            }
            
            return totalRewards;
        }
        
        #endregion
        
        #region Validation
        
        private void OnValidate()
        {
            // Ensure level ID is positive
            if (levelId < 1) levelId = 1;
            
            // Ensure board dimensions are valid
            if (boardWidth < 5) boardWidth = 5;
            if (boardHeight < 5) boardHeight = 5;
            
            // Ensure we have at least 3 tile types for match-3
            if (availableTileTypes == null || availableTileTypes.Length < 3)
            {
                availableTileTypes = new TileType[] { TileType.Wood, TileType.Stone, TileType.Gold };
            }
            
            // Ensure moves limit is reasonable
            if (movesLimit < 1) movesLimit = 30;
            
            // Ensure star targets are in ascending order
            if (scoreTarget2Star <= scoreTarget1Star)
                scoreTarget2Star = scoreTarget1Star + 500;
            if (scoreTarget3Star <= scoreTarget2Star)
                scoreTarget3Star = scoreTarget2Star + 500;
                
            // Ensure level name is set
            if (string.IsNullOrEmpty(levelName))
                levelName = $"Level {levelId}";
        }
        
        #endregion
    }
    
    #region Supporting Data Structures
    
    /// <summary>
    /// Defines different tile types in the puzzle
    /// </summary>
    public enum TileType
    {
        Wood = 0,
        Stone = 1,
        Gold = 2,
        Gems = 3,
        Water = 4,
        Fire = 5
    }
    
    /// <summary>
    /// Defines level objectives
    /// </summary>
    [System.Serializable]
    public class LevelGoal
    {
        [SerializeField] private LevelGoalType goalType = LevelGoalType.Score;
        [SerializeField] private int targetAmount = 1000;
        [SerializeField] private string description = "Reach target score";
        
        public LevelGoalType GoalType => goalType;
        public int TargetAmount => targetAmount;
        public string Description => description;
    }
    
    /// <summary>
    /// Types of level goals
    /// </summary>
    public enum LevelGoalType
    {
        Score,           // Reach target score
        Matches,         // Make X matches
        TileType         // Clear X tiles of specific type
    }
    
    /// <summary>
    /// Defines level completion rewards
    /// </summary>
    [System.Serializable]
    public class LevelReward
    {
        [SerializeField] private ResourceType resourceType = ResourceType.Wood;
        [SerializeField] private int amount = 10;
        
        public ResourceType ResourceType => resourceType;
        public int Amount => amount;
    }
    
    #endregion
}