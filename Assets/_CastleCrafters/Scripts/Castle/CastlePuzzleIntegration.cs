using _CastleCrafters.Scripts.Core.Managers;
using UnityEngine;
using _CastleCrafters.Scripts.Events;
using _CastleCrafters.Scripts.Events.GameEvents;
using _CastleCrafters.Scripts.Data.Resources;

namespace _CastleCrafters.Scripts.Castle
{
    /// <summary>
    /// Manages the integration between puzzle completion and castle building progression
    /// </summary>
    public class CastlePuzzleIntegration : MonoBehaviour
    {
        [Header("Puzzle Rewards")]
        [SerializeField] private bool enableBonusResourcesForHighScores = true;
        [SerializeField] private float bonusMultiplier = 1.5f;
        [SerializeField] private int bonusScoreThreshold = 1000;
        
        [Header("Building Unlocks")]
        [SerializeField] private int levelsPerBuildingUnlock = 5;
        [SerializeField] private string[] buildingUnlockOrder = 
        {
            "house_basic",
            "farm_basic", 
            "workshop_basic",
            "tower_basic"
        };
        
        private CastleManager castleManager;
        private TokenInventory tokenInventory;
        private int completedLevels = 0;
        
        #region Unity Lifecycle
        
        private void Start()
        {
            castleManager = CastleManager.Instance;
            tokenInventory = TokenInventory.Instance;
            
            // Subscribe to puzzle events
            EventBus.Instance?.Subscribe<PuzzleLevelCompletedEvent>(OnPuzzleLevelCompleted);
            EventBus.Instance?.Subscribe<ResourceEarnedEvent>(OnResourceEarned);
        }
        
        private void OnDestroy()
        {
            if (EventBus.Instance != null)
            {
                EventBus.Instance.Unsubscribe<PuzzleLevelCompletedEvent>(OnPuzzleLevelCompleted);
                EventBus.Instance.Unsubscribe<ResourceEarnedEvent>(OnResourceEarned);
            }
        }
        
        #endregion
        
        #region Event Handlers
        
        private void OnPuzzleLevelCompleted(PuzzleLevelCompletedEvent eventData)
        {
            completedLevels++;
            
            Debug.Log($"Puzzle level {eventData.LevelId} completed! Score: {eventData.Score}, Stars: {eventData.Stars}");
            
            // Give bonus resources for high scores
            if (enableBonusResourcesForHighScores && eventData.Score >= bonusScoreThreshold)
            {
                GiveBonusResources(eventData.Score, eventData.Stars);
            }
            
            // Check for building unlocks
            CheckForBuildingUnlocks();
            
            // Suggest building actions
            SuggestBuildingActions();
        }
        
        private void OnResourceEarned(ResourceEarnedEvent eventData)
        {
            // Provide feedback when resources are earned from puzzles
            if (eventData.Source.Contains("Puzzle") || eventData.Source.Contains("Match"))
            {
                Debug.Log($"Earned {eventData.Amount} {eventData.ResourceType} from {eventData.Source}");
                
                // Could trigger UI animations or notifications here
                EventBus.Instance?.Publish(new ShowUIEvent("ResourceEarned", eventData));
            }
        }
        
        #endregion
        
        #region Bonus Systems
        
        private void GiveBonusResources(int score, int stars)
        {
            // Calculate bonus based on score and stars
            int bonusAmount = Mathf.RoundToInt((score / 100f) * bonusMultiplier);
            
            // Give bonus resources based on stars
            switch (stars)
            {
                case 3:
                    // 3 stars: Extra gold and gems
                    tokenInventory.AddTokens(ResourceType.Gold, bonusAmount);
                    tokenInventory.AddTokens(ResourceType.Gems, bonusAmount / 10);
                    break;
                case 2:
                    // 2 stars: Extra wood and stone
                    tokenInventory.AddTokens(ResourceType.Wood, bonusAmount);
                    tokenInventory.AddTokens(ResourceType.Stone, bonusAmount);
                    break;
                case 1:
                    // 1 star: Basic resources
                    tokenInventory.AddTokens(ResourceType.Wood, bonusAmount / 2);
                    break;
            }
            
            Debug.Log($"Bonus resources awarded for {stars}-star completion!");
        }
        
        private void CheckForBuildingUnlocks()
        {
            // Check if we should unlock new buildings
            int unlocksEarned = completedLevels / levelsPerBuildingUnlock;
            
            if (unlocksEarned > 0 && unlocksEarned <= buildingUnlockOrder.Length)
            {
                string buildingToUnlock = buildingUnlockOrder[unlocksEarned - 1];
                Debug.Log($"New building unlocked: {buildingToUnlock}");
                
                // Fire unlock event
                EventBus.Instance?.Publish(new ShowUIEvent("BuildingUnlocked", buildingToUnlock));
            }
        }
        
        private void SuggestBuildingActions()
        {
            if (castleManager == null)
                return;
                
            // Check if player has enough resources to build something
            var woodAmount = tokenInventory.GetTokenAmount(ResourceType.Wood);
            var stoneAmount = tokenInventory.GetTokenAmount(ResourceType.Stone);
            var goldAmount = tokenInventory.GetTokenAmount(ResourceType.Gold);
            
            // Simple suggestion system
            if (woodAmount >= 50 && stoneAmount >= 30 && goldAmount >= 20)
            {
                Debug.Log("You have enough resources to build something! Check your building menu.");
                EventBus.Instance?.Publish(new ShowUIEvent("BuildingSuggestion", "You can afford new buildings!"));
            }
            else if (castleManager.PlacedBuildings.Count > 0)
            {
                // Suggest upgrading existing buildings
                bool hasUpgradeableBuildings = false;
                foreach (var building in castleManager.PlacedBuildings.Values)
                {
                    // Check if any building can be upgraded
                    // This would need access to BuildingData to check properly
                    if (building.Level < 5) // Assuming max level is 5
                    {
                        hasUpgradeableBuildings = true;
                        break;
                    }
                }
                
                if (hasUpgradeableBuildings && goldAmount >= 50)
                {
                    Debug.Log("Consider upgrading your existing buildings!");
                    EventBus.Instance?.Publish(new ShowUIEvent("UpgradeSuggestion", "Upgrade available!"));
                }
            }
        }
        
        #endregion
        
        #region Public Methods
        
        /// <summary>
        /// Manually trigger building suggestions (for UI buttons)
        /// </summary>
        public void ShowBuildingSuggestions()
        {
            SuggestBuildingActions();
        }
        
        /// <summary>
        /// Get current completion progress
        /// </summary>
        public int GetCompletedLevels()
        {
            return completedLevels;
        }
        
        /// <summary>
        /// Get next building unlock requirement
        /// </summary>
        public int GetLevelsUntilNextUnlock()
        {
            int nextUnlock = ((completedLevels / levelsPerBuildingUnlock) + 1) * levelsPerBuildingUnlock;
            return nextUnlock - completedLevels;
        }
        
        /// <summary>
        /// Check if a specific building is unlocked
        /// </summary>
        public bool IsBuildingUnlocked(string buildingId)
        {
            int unlocksEarned = completedLevels / levelsPerBuildingUnlock;
            
            for (int i = 0; i < unlocksEarned && i < buildingUnlockOrder.Length; i++)
            {
                if (buildingUnlockOrder[i] == buildingId)
                    return true;
            }
            
            return false;
        }
        
        #endregion
        
        #region Debug
        
        [ContextMenu("Simulate Level Completion")]
        private void SimulateLevelCompletion()
        {
            EventBus.Instance?.Publish(new PuzzleLevelCompletedEvent(1, 1500, 3, false));
        }
        
        [ContextMenu("Add Test Resources")]
        private void AddTestResources()
        {
            tokenInventory.AddTokens(ResourceType.Wood, 100);
            tokenInventory.AddTokens(ResourceType.Stone, 100);
            tokenInventory.AddTokens(ResourceType.Gold, 100);
            Debug.Log("Added test resources!");
        }
        
        #endregion
    }
} 