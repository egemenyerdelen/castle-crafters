using System.Collections.Generic;
using UnityEngine;
using _CastleCrafters.Scripts.Events;
using _CastleCrafters.Scripts.Data.Resources;
using _CastleCrafters.Scripts.Events.GameEvents;
using _CastleCrafters.Scripts.UI.Components;

namespace _CastleCrafters.Scripts.Core.Managers
{
    /// <summary>
    /// Manages player's token/resource inventory with save/load and event broadcasting
    /// </summary>
    public class TokenInventory : Singleton<TokenInventory>
    {
        [Header("Starting Resources")]
        [SerializeField] private List<StartingResource> startingResources = new List<StartingResource>
        {
            // Default starting resources to ensure players can build homes
            new StartingResource { ResourceType = ResourceType.Gold, Amount = 500 },
            new StartingResource { ResourceType = ResourceType.Wood, Amount = 200 },
            new StartingResource { ResourceType = ResourceType.Stone, Amount = 200 }
        };
        
        [Header("Debug")]
        [SerializeField] private bool debugMode = false;
        [SerializeField] private bool logTransactions = true;
        
        // Current token amounts
        private Dictionary<ResourceType, int> tokenAmounts = new Dictionary<ResourceType, int>();
        
        // Token data references (loaded from Resources folder)
        private Dictionary<ResourceType, TokenData> tokenDataCache = new Dictionary<ResourceType, TokenData>();
        
        // Save key for PlayerPrefs
        private const string SAVE_KEY_PREFIX = "TokenInventory_";
        
        #region Unity Lifecycle
        
        protected override void Awake()
        {
            base.Awake();
            Debug.Log("[TokenInventory] Awake() called - initializing");
            InitializeTokens();
            LoadFromSave();
            Debug.Log("[TokenInventory] Initialization complete");
        }
        
        private void Start()
        {
            Debug.Log("[TokenInventory] Start() called");
            
            // Subscribe to game events
            EventBus.Instance.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            
            // Log current amounts for debugging
            if (debugMode)
            {
                Debug.Log("[TokenInventory] Current resource amounts:");
                foreach (var kvp in tokenAmounts)
                {
                    Debug.Log($"  {kvp.Key}: {kvp.Value}");
                }
            }
        }
        
        protected override void OnDestroy()
        {
            // Unsubscribe from events
            if (EventBus.Instance != null)
            {
                EventBus.Instance.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            }
            
            SaveToPlayerPrefs();
            base.OnDestroy();
        }
        
        #endregion
        
        #region Initialization
        
        private void InitializeTokens()
        {
            // Initialize all resource types to 0
            foreach (ResourceType resourceType in System.Enum.GetValues(typeof(ResourceType)))
            {
                tokenAmounts[resourceType] = 0;
            }
            
            // Apply starting resources
            foreach (var startingResource in startingResources)
            {
                tokenAmounts[startingResource.ResourceType] = startingResource.Amount;
            }
            
            // Load token data
            LoadTokenData();
            
            if (debugMode)
            {
                Debug.Log($"[TokenInventory] Initialized with {tokenAmounts.Count} resource types");
            }
        }
        
        private void LoadTokenData()
        {
            // Load all TokenData assets from Resources folder
            TokenData[] tokenDataAssets = Resources.LoadAll<TokenData>("TokenData");
            
            foreach (var tokenData in tokenDataAssets)
            {
                tokenDataCache[tokenData.ResourceType] = tokenData;
            }
            
            if (debugMode)
            {
                Debug.Log($"[TokenInventory] Loaded {tokenDataCache.Count} token data assets");
            }
        }
        
        #endregion
        
        #region Public Interface - Query
        
        /// <summary>
        /// Get the current amount of a specific resource
        /// </summary>
        public int GetTokenAmount(ResourceType resourceType)
        {
            int amount = tokenAmounts.ContainsKey(resourceType) ? tokenAmounts[resourceType] : 0;
            if (debugMode)
            {
                Debug.Log($"[TokenInventory] GetTokenAmount({resourceType}) = {amount}");
            }
            return amount;
        }
        
        /// <summary>
        /// Check if the player has enough of a specific resource
        /// </summary>
        public bool HasEnough(ResourceType resourceType, int amount)
        {
            return GetTokenAmount(resourceType) >= amount;
        }
        
        /// <summary>
        /// Check if the player has enough resources for multiple requirements
        /// </summary>
        public bool HasEnoughResources(Dictionary<ResourceType, int> requirements)
        {
            foreach (var requirement in requirements)
            {
                if (!HasEnough(requirement.Key, requirement.Value))
                    return false;
            }
            return true;
        }
        
        /// <summary>
        /// Get all current token amounts
        /// </summary>
        public Dictionary<ResourceType, int> GetAllTokenAmounts()
        {
            return new Dictionary<ResourceType, int>(tokenAmounts);
        }
        
        /// <summary>
        /// Get TokenData for a specific resource type
        /// </summary>
        public TokenData GetTokenData(ResourceType resourceType)
        {
            return tokenDataCache.ContainsKey(resourceType) ? tokenDataCache[resourceType] : null;
        }
        
        #endregion
        
        #region Public Interface - Transactions
        
        /// <summary>
        /// Add tokens to inventory
        /// </summary>
        public bool AddTokens(ResourceType resourceType, int amount, string source = "Unknown")
        {
            if (amount <= 0) 
            {
                if (debugMode) Debug.LogWarning($"[TokenInventory] Attempted to add non-positive amount: {amount}");
                return false;
            }
            
            int previousAmount = GetTokenAmount(resourceType);
            
            // Check max stack size if token data exists
            TokenData tokenData = GetTokenData(resourceType);
            if (tokenData != null)
            {
                int maxAddable = tokenData.GetMaxAddable(previousAmount);
                amount = Mathf.Min(amount, maxAddable);
                
                if (amount <= 0)
                {
                    if (debugMode) Debug.LogWarning($"[TokenInventory] Cannot add {resourceType}, inventory full");
                    return false;
                }
            }
            
            tokenAmounts[resourceType] = previousAmount + amount;
            
            // Log transaction
            if (logTransactions)
            {
                Debug.Log($"[TokenInventory] Added {amount} {resourceType} from {source}. Total: {tokenAmounts[resourceType]}");
            }
            
            // Broadcast events
            EventBus.Instance?.Publish(new ResourceChangedEvent(resourceType, previousAmount, tokenAmounts[resourceType]));
            EventBus.Instance?.Publish(new ResourceEarnedEvent(resourceType, amount, source));
            
            return true;
        }
        
        /// <summary>
        /// Remove tokens from inventory
        /// </summary>
        public bool SpendTokens(ResourceType resourceType, int amount, string purpose = "Unknown")
        {
            if (amount <= 0)
            {
                if (debugMode) Debug.LogWarning($"[TokenInventory] Attempted to spend non-positive amount: {amount}");
                return false;
            }
            
            if (!HasEnough(resourceType, amount))
            {
                if (debugMode) Debug.LogWarning($"[TokenInventory] Not enough {resourceType}. Have: {GetTokenAmount(resourceType)}, Need: {amount}");
                return false;
            }
            
            int previousAmount = GetTokenAmount(resourceType);
            tokenAmounts[resourceType] = previousAmount - amount;
            
            // Log transaction
            if (logTransactions)
            {
                Debug.Log($"[TokenInventory] Spent {amount} {resourceType} for {purpose}. Remaining: {tokenAmounts[resourceType]}");
            }
            
            // Broadcast events
            EventBus.Instance?.Publish(new ResourceChangedEvent(resourceType, previousAmount, tokenAmounts[resourceType]));
            EventBus.Instance?.Publish(new ResourceSpentEvent(resourceType, amount, purpose));
            
            return true;
        }
        
        /// <summary>
        /// Spend multiple resources at once
        /// </summary>
        public bool SpendMultipleResources(Dictionary<ResourceType, int> costs, string purpose = "Unknown")
        {
            // First check if we have enough of everything
            if (!HasEnoughResources(costs))
            {
                if (debugMode)
                {
                    Debug.LogWarning($"[TokenInventory] Cannot afford {purpose}. Missing resources:");
                    foreach (var cost in costs)
                    {
                        if (!HasEnough(cost.Key, cost.Value))
                        {
                            Debug.LogWarning($"  - {cost.Key}: Have {GetTokenAmount(cost.Key)}, Need {cost.Value}");
                        }
                    }
                }
                return false;
            }
            
            // Spend all resources
            foreach (var cost in costs)
            {
                SpendTokens(cost.Key, cost.Value, purpose);
            }
            
            return true;
        }
        
        #endregion
        
        #region Save/Load System
        
        private void SaveToPlayerPrefs()
        {
            foreach (var tokenAmount in tokenAmounts)
            {
                string key = SAVE_KEY_PREFIX + tokenAmount.Key.ToString();
                PlayerPrefs.SetInt(key, tokenAmount.Value);
            }
            
            PlayerPrefs.Save();
            
            if (debugMode)
            {
                Debug.Log("[TokenInventory] Saved to PlayerPrefs");
            }
        }
        
        private void LoadFromSave()
        {
            bool hasAnySave = false;
            
            foreach (ResourceType resourceType in System.Enum.GetValues(typeof(ResourceType)))
            {
                string key = SAVE_KEY_PREFIX + resourceType.ToString();
                
                if (PlayerPrefs.HasKey(key))
                {
                    tokenAmounts[resourceType] = PlayerPrefs.GetInt(key, 0);
                    hasAnySave = true;
                }
            }
            
            if (debugMode)
            {
                string status = hasAnySave ? "Loaded from save" : "No save found, using defaults";
                Debug.Log($"[TokenInventory] {status}");
            }
        }
        
        /// <summary>
        /// Force save current state
        /// </summary>
        public void ForceSave()
        {
            SaveToPlayerPrefs();
        }
        
        /// <summary>
        /// Reset all tokens to starting amounts
        /// </summary>
        public void ResetToDefaults()
        {
            InitializeTokens();
            SaveToPlayerPrefs();
            
            // Broadcast change events for all resources
            foreach (var tokenAmount in tokenAmounts)
            {
                EventBus.Instance?.Publish(new ResourceChangedEvent(tokenAmount.Key, 0, tokenAmount.Value));
            }
            
            if (debugMode)
            {
                Debug.Log("[TokenInventory] Reset to defaults");
            }
        }
        
        #endregion
        
        #region Event Handlers
        
        private void OnGameStateChanged(GameStateChangedEvent gameStateEvent)
        {
            // Save when transitioning to menu or pausing
            if (gameStateEvent.NewState == GameState.MainMenu || gameStateEvent.NewState == GameState.Paused)
            {
                SaveToPlayerPrefs();
            }
        }
        
        #endregion
        
        #region Utility Methods
        
        /// <summary>
        /// Get display text for a resource amount
        /// </summary>
        public string GetDisplayText(ResourceType resourceType, int amount)
        {
            TokenData tokenData = GetTokenData(resourceType);
            return tokenData != null ? tokenData.GetDisplayText(amount) : $"{amount} {resourceType}";
        }
        
        /// <summary>
        /// Get display text for current amount of a resource
        /// </summary>
        public string GetDisplayText(ResourceType resourceType)
        {
            return GetDisplayText(resourceType, GetTokenAmount(resourceType));
        }
        
        #endregion
        
        #if UNITY_EDITOR
        [UnityEditor.MenuItem("Castle Crafters/Debug/Add Test Resources")]
        private static void AddTestResources()
        {
            if (Instance != null)
            {
                Instance.AddTokens(ResourceType.Wood, 100, "Debug");
                Instance.AddTokens(ResourceType.Stone, 75, "Debug");
                Instance.AddTokens(ResourceType.Gold, 50, "Debug");
                Debug.Log("[TokenInventory] Added test resources");
            }
            else
            {
                Debug.LogError("[TokenInventory] Instance is null - cannot add test resources");
            }
        }
        
        [UnityEditor.MenuItem("Castle Crafters/Debug/Reset Inventory")]
        private static void ResetInventoryDebug()
        {
            if (Instance != null)
            {
                Instance.ResetToDefaults();
                Debug.Log("[TokenInventory] Reset to defaults");
            }
            else
            {
                Debug.LogError("[TokenInventory] Instance is null - cannot reset inventory");
            }
        }
        
        [UnityEditor.MenuItem("Castle Crafters/Debug/Test Resource Display")]
        private static void TestResourceDisplay()
        {
            var resourceDisplays = FindObjectsOfType<ResourceDisplay>();
            Debug.Log($"[TokenInventory] Found {resourceDisplays.Length} ResourceDisplay components");
            
            foreach (var display in resourceDisplays)
            {
                Debug.Log($"[TokenInventory] Testing ResourceDisplay for {display.ResourceType}");
                display.RefreshUI();
            }
        }
        #endif
    }
    
    /// <summary>
    /// Defines starting resource amounts
    /// </summary>
    [System.Serializable]
    public class StartingResource
    {
        [SerializeField] private ResourceType resourceType = ResourceType.Wood;
        [SerializeField, Min(0)] private int amount = 0;
        
        public ResourceType ResourceType
        {
            get => resourceType;
            set => resourceType = value;
        }

        public int Amount
        {
            get => amount;
            set => amount = value;
        }
    }
} 