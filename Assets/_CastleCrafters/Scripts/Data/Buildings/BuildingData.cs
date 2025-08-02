using System.Collections.Generic;
using UnityEngine;
using _CastleCrafters.Scripts.Events;
using _CastleCrafters.Scripts.Events.GameEvents;

namespace _CastleCrafters.Scripts.Data.Buildings
{
    /// <summary>
    /// ScriptableObject that defines a building type in the castle
    /// </summary>
    [CreateAssetMenu(fileName = "New Building", menuName = "Castle Crafters/Buildings/Building Data")]
    public class BuildingData : ScriptableObject
    {
        [Header("Basic Info")]
        [SerializeField] private string buildingId = "";
        [SerializeField] private string displayName = "Building";
        [SerializeField] private string description = "A castle building";
        [SerializeField] private BuildingCategory category = BuildingCategory.Residential;
        
        [Header("Visual")]
        [SerializeField] private Sprite buildingIcon;
        [SerializeField] private GameObject buildingPrefab;
        [SerializeField] private Sprite[] levelSprites; // Different sprites for each level
        
        [Header("Grid Placement")]
        [SerializeField] private Vector2Int gridSize = Vector2Int.one;
        [SerializeField] private bool canRotate = false;
        [SerializeField] private bool canMove = true;
        
        [Header("Progression")]
        [SerializeField, Min(1)] private int maxLevel = 5;
        [SerializeField] private BuildingCost[] upgradeCosts;
        [SerializeField] private BuildingReward[] levelRewards;
        
        [Header("Game Balance")]
        [SerializeField] private bool isUnlocked = false;
        [SerializeField] private int unlockLevel = 1;
        [SerializeField] private int experienceReward = 10;
        
        [Header("Audio & Effects")]
        [SerializeField] private AudioClip placementSound;
        [SerializeField] private AudioClip upgradeSound;
        [SerializeField] private GameObject placementEffect;
        [SerializeField] private GameObject upgradeEffect;
        
        #region Properties
        
        public string BuildingId => buildingId;
        public string DisplayName => displayName;
        public string Description => description;
        public BuildingCategory Category => category;
        public Sprite BuildingIcon => buildingIcon;
        public GameObject BuildingPrefab => buildingPrefab;
        public Vector2Int GridSize => gridSize;
        public bool CanRotate => canRotate;
        public bool CanMove => canMove;
        public int MaxLevel => maxLevel;
        public bool IsUnlocked => isUnlocked;
        public int UnlockLevel => unlockLevel;
        public int ExperienceReward => experienceReward;
        public AudioClip PlacementSound => placementSound;
        public AudioClip UpgradeSound => upgradeSound;
        public GameObject PlacementEffect => placementEffect;
        public GameObject UpgradeEffect => upgradeEffect;
        
        #endregion
        
        #region Public Methods
        
        /// <summary>
        /// Get the sprite for a specific building level
        /// </summary>
        public Sprite GetSpriteForLevel(int level)
        {
            if (levelSprites == null || levelSprites.Length == 0)
                return buildingIcon;
                
            int index = Mathf.Clamp(level - 1, 0, levelSprites.Length - 1);
            return levelSprites[index] != null ? levelSprites[index] : buildingIcon;
        }
        
        /// <summary>
        /// Get the upgrade cost for a specific level
        /// </summary>
        public BuildingCost GetUpgradeCost(int fromLevel)
        {
            if (upgradeCosts == null || fromLevel < 1 || fromLevel >= maxLevel)
                return null;
                
            int index = fromLevel - 1;
            return index < upgradeCosts.Length ? upgradeCosts[index] : null;
        }
        
        /// <summary>
        /// Get the reward for reaching a specific level
        /// </summary>
        public BuildingReward GetLevelReward(int level)
        {
            if (levelRewards == null || level < 1 || level > maxLevel)
                return null;
                
            int index = level - 1;
            return index < levelRewards.Length ? levelRewards[index] : null;
        }
        
        /// <summary>
        /// Check if the building can be upgraded from current level
        /// </summary>
        public bool CanUpgrade(int currentLevel)
        {
            return currentLevel < maxLevel && GetUpgradeCost(currentLevel) != null;
        }
        
        /// <summary>
        /// Get all required resources for an upgrade
        /// </summary>
        public Dictionary<ResourceType, int> GetUpgradeRequirements(int fromLevel)
        {
            var cost = GetUpgradeCost(fromLevel);
            var requirements = new Dictionary<ResourceType, int>();
            
            if (cost != null)
            {
                foreach (var resourceCost in cost.ResourceCosts)
                {
                    requirements[resourceCost.ResourceType] = resourceCost.Amount;
                }
            }
            
            return requirements;
        }
        
        #endregion
        
        #region Validation
        
        private void OnValidate()
        {
            // Generate building ID if empty
            if (string.IsNullOrEmpty(buildingId))
            {
                buildingId = name.Replace(" ", "").Replace("(", "").Replace(")", "").ToLower();
            }
            
            // Ensure display name is set
            if (string.IsNullOrEmpty(displayName) || displayName == "Building")
            {
                displayName = name;
            }
            
            // Ensure max level is reasonable
            if (maxLevel < 1)
                maxLevel = 1;
                
            // Ensure grid size is valid
            if (gridSize.x < 1) gridSize.x = 1;
            if (gridSize.y < 1) gridSize.y = 1;
            
            // Ensure arrays are proper size
            if (upgradeCosts != null && upgradeCosts.Length != maxLevel - 1)
            {
                System.Array.Resize(ref upgradeCosts, maxLevel - 1);
            }
            
            if (levelRewards != null && levelRewards.Length != maxLevel)
            {
                System.Array.Resize(ref levelRewards, maxLevel);
            }
        }
        
        #endregion
    }
    
    /// <summary>
    /// Defines the cost to upgrade a building
    /// </summary>
    [System.Serializable]
    public class BuildingCost
    {
        [SerializeField] private ResourceCost[] resourceCosts;
        [SerializeField] private int goldCost = 0;
        [SerializeField] private float buildTime = 0f; // For future use
        
        public ResourceCost[] ResourceCosts => resourceCosts;
        public int GoldCost => goldCost;
        public float BuildTime => buildTime;
    }
    
    /// <summary>
    /// Defines a resource cost
    /// </summary>
    [System.Serializable]
    public class ResourceCost
    {
        [SerializeField] private ResourceType resourceType = ResourceType.Wood;
        [SerializeField, Min(0)] private int amount = 1;
        
        public ResourceType ResourceType => resourceType;
        public int Amount => amount;
    }
    
    /// <summary>
    /// Defines rewards for reaching a building level
    /// </summary>
    [System.Serializable]
    public class BuildingReward
    {
        [SerializeField] private int experienceReward = 0;
        [SerializeField] private ResourceCost[] resourceRewards;
        [SerializeField] private string[] unlockedFeatures;
        
        public int ExperienceReward => experienceReward;
        public ResourceCost[] ResourceRewards => resourceRewards;
        public string[] UnlockedFeatures => unlockedFeatures;
    }
    
    /// <summary>
    /// Categories for organizing buildings
    /// </summary>
    public enum BuildingCategory
    {
        Residential,
        Commercial,
        Military,
        Decoration,
        Infrastructure,
        Special
    }
} 