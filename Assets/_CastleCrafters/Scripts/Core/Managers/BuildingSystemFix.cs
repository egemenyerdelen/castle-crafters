using UnityEngine;
using _CastleCrafters.Scripts.Castle;
using _CastleCrafters.Scripts.Core.Managers;
using _CastleCrafters.Scripts.Data.Buildings;
using _CastleCrafters.Scripts.Events.GameEvents;

namespace _CastleCrafters.Scripts.Core.Managers
{
    /// <summary>
    /// Automatic fix for common building system issues
    /// </summary>
    public class BuildingSystemFix : MonoBehaviour
    {
        [Header("Auto Fix Settings")]
        [SerializeField] private bool autoFixOnStart = true;
        [SerializeField] private bool giveStartingResources = true;
        [SerializeField] private bool ensureBuildingDataSetup = true;
        
        [Header("Starting Resources (if missing)")]
        [SerializeField] private int startingGold = 500;
        [SerializeField] private int startingWood = 200;
        [SerializeField] private int startingStone = 200;
        
        private void Start()
        {
            if (autoFixOnStart)
            {
                // Wait for all systems to initialize
                Invoke(nameof(ApplyFixes), 1f);
            }
        }
        
        /// <summary>
        /// Apply all available fixes for building system issues
        /// </summary>
        [ContextMenu("Apply All Fixes")]
        public void ApplyFixes()
        {
            Debug.Log("=== APPLYING BUILDING SYSTEM FIXES ===");
            
            FixTokenInventoryResources();
            FixCastleManagerSetup();
            FixBuildingDataReferences();
            
            Debug.Log("=== FIXES APPLIED ===");
        }
        
        /// <summary>
        /// Fix insufficient resources issue
        /// </summary>
        [ContextMenu("Fix Resources")]
        public void FixTokenInventoryResources()
        {
            Debug.Log("--- Fixing Token Inventory Resources ---");
            
            var tokenInventory = TokenInventory.Instance;
            if (tokenInventory == null)
            {
                Debug.LogError("❌ TokenInventory not found! Cannot fix resources.");
                return;
            }
            
            // Check current resources
            var currentGold = tokenInventory.GetTokenAmount(ResourceType.Gold);
            var currentWood = tokenInventory.GetTokenAmount(ResourceType.Wood);
            var currentStone = tokenInventory.GetTokenAmount(ResourceType.Stone);
            
            Debug.Log($"Current resources: Gold={currentGold}, Wood={currentWood}, Stone={currentStone}");
            
            // Check if player can afford at least one house (50G, 15W, 10S)
            bool canAffordHouse = currentGold >= 50 && currentWood >= 15 && currentStone >= 10;
            
            if (!canAffordHouse && giveStartingResources)
            {
                Debug.Log("Player cannot afford home buildings. Adding starting resources...");
                
                // Give enough resources to build several homes
                if (currentGold < startingGold)
                {
                    int goldToAdd = startingGold - currentGold;
                    tokenInventory.AddTokens(ResourceType.Gold, goldToAdd);
                    Debug.Log($"✅ Added {goldToAdd} Gold");
                }
                
                if (currentWood < startingWood)
                {
                    int woodToAdd = startingWood - currentWood;
                    tokenInventory.AddTokens(ResourceType.Wood, woodToAdd);
                    Debug.Log($"✅ Added {woodToAdd} Wood");
                }
                
                if (currentStone < startingStone)
                {
                    int stoneToAdd = startingStone - currentStone;
                    tokenInventory.AddTokens(ResourceType.Stone, stoneToAdd);
                    Debug.Log($"✅ Added {stoneToAdd} Stone");
                }
                
                // Force save the new resources
                tokenInventory.ForceSave();
                Debug.Log("✅ Resources saved to PlayerPrefs");
            }
            else if (canAffordHouse)
            {
                Debug.Log("✅ Player already has sufficient resources for home buildings");
            }
        }
        
        /// <summary>
        /// Fix CastleManager building data setup
        /// </summary>
        [ContextMenu("Fix CastleManager Setup")]
        public void FixCastleManagerSetup()
        {
            Debug.Log("--- Fixing CastleManager Setup ---");
            
            var castleManager = CastleManager.Instance;
            if (castleManager == null)
            {
                Debug.LogError("❌ CastleManager not found! Cannot fix setup.");
                return;
            }
            
            var availableBuildings = castleManager.AvailableBuildings;
            if (availableBuildings == null || availableBuildings.Length == 0)
            {
                Debug.LogError("❌ CastleManager.AvailableBuildings is empty!");
                Debug.LogError("MANUAL FIX REQUIRED: Add building data assets to CastleManager's 'Available Buildings' array in the inspector.");
                Debug.LogError("Required buildings: House_Level1, House_Level2, House_Level3, House_Level4");
                return;
            }
            
            Debug.Log($"✅ CastleManager has {availableBuildings.Length} available buildings");
            
            // Check if home buildings are included
            bool hasHomes = false;
            foreach (var building in availableBuildings)
            {
                if (building != null && building.BuildingId.StartsWith("house_"))
                {
                    hasHomes = true;
                    Debug.Log($"✅ Found home building: {building.BuildingId}");
                }
            }
            
            if (!hasHomes)
            {
                Debug.LogError("❌ No home buildings found in CastleManager.AvailableBuildings!");
                Debug.LogError("MANUAL FIX REQUIRED: Add House_Level1, House_Level2, etc. to CastleManager's 'Available Buildings' array");
            }
        }
        
        /// <summary>
        /// Fix building data references and ensure they're properly loaded
        /// </summary>
        [ContextMenu("Fix Building Data References")]
        public void FixBuildingDataReferences()
        {
            Debug.Log("--- Fixing Building Data References ---");
            
            // Try to load all house building data from Resources
            string[] houseFiles = { "House_Level1", "House_Level2", "House_Level3", "House_Level4" };
            
            foreach (string houseFile in houseFiles)
            {
                var buildingData = Resources.Load<BuildingData>($"BuildingData/{houseFile}");
                if (buildingData != null)
                {
                    Debug.Log($"✅ {houseFile} found in Resources/BuildingData/");
                    
                    // Verify the building is properly configured
                    if (string.IsNullOrEmpty(buildingData.BuildingId))
                    {
                        Debug.LogError($"❌ {houseFile} has empty BuildingId!");
                    }
                    
                    if (!buildingData.IsUnlocked)
                    {
                        Debug.LogWarning($"⚠️ {houseFile} is not unlocked (IsUnlocked = false)");
                    }
                    
                    var cost = buildingData.GetUpgradeCost(0);
                    if (cost == null)
                    {
                        Debug.LogWarning($"⚠️ {houseFile} has no upgrade cost defined");
                    }
                }
                else
                {
                    Debug.LogError($"❌ {houseFile} NOT found in Resources/BuildingData/!");
                }
            }
        }
        
        /// <summary>
        /// Enable debug mode on TokenInventory for better troubleshooting
        /// </summary>
        [ContextMenu("Enable Debug Logging")]
        public void EnableDebugLogging()
        {
            var tokenInventory = TokenInventory.Instance;
            if (tokenInventory != null)
            {
                // We can't directly access the debugMode field, but we can suggest it
                Debug.Log("💡 SUGGESTION: Enable 'Debug Mode' on TokenInventory component for detailed logging");
                Debug.Log("💡 SUGGESTION: Enable 'Log Transactions' on TokenInventory component to track resource changes");
            }
            
            var castleManager = CastleManager.Instance;
            if (castleManager != null)
            {
                Debug.Log("💡 SUGGESTION: Check CastleManager console logs for building placement errors");
            }
        }
        
        /// <summary>
        /// Test building placement after fixes
        /// </summary>
        [ContextMenu("Test Home Building After Fix")]
        public void TestHomeBuildingAfterFix()
        {
            Debug.Log("--- Testing Home Building After Fix ---");
            
            var castleManager = CastleManager.Instance;
            var tokenInventory = TokenInventory.Instance;
            
            if (castleManager == null || tokenInventory == null)
            {
                Debug.LogError("❌ Required systems not found!");
                return;
            }
            
            // Check if we can afford a house
            var gold = tokenInventory.GetTokenAmount(ResourceType.Gold);
            var wood = tokenInventory.GetTokenAmount(ResourceType.Wood);
            var stone = tokenInventory.GetTokenAmount(ResourceType.Stone);
            
            bool canAfford = gold >= 50 && wood >= 15 && stone >= 10;
            Debug.Log($"Current resources: Gold={gold}, Wood={wood}, Stone={stone}");
            Debug.Log($"Can afford House Level 1: {(canAfford ? "✅ YES" : "❌ NO")}");
            
            if (canAfford)
            {
                Debug.Log("🏠 Attempting to start home building placement...");
                try
                {
                    castleManager.StartBuildingPlacement("house_level1");
                    Debug.Log("✅ Building placement started successfully!");
                    Debug.Log("💡 You should now be able to place a home by clicking on the castle grid.");
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"❌ Error starting building placement: {e.Message}");
                }
            }
        }
        
        /// <summary>
        /// Show manual steps to complete the fix
        /// </summary>
        [ContextMenu("Show Manual Fix Steps")]
        public void ShowManualFixSteps()
        {
            Debug.Log("=== MANUAL FIX STEPS (if automatic fixes don't work) ===");
            Debug.Log("1. Find the CastleManager GameObject in your scene");
            Debug.Log("2. In the Inspector, locate the 'Available Buildings' array");
            Debug.Log("3. Set the array size to at least 4");
            Debug.Log("4. Drag the following assets from Resources/BuildingData/ into the array:");
            Debug.Log("   - House_Level1");
            Debug.Log("   - House_Level2");
            Debug.Log("   - House_Level3");
            Debug.Log("   - House_Level4");
            Debug.Log("5. Check each BuildingData asset has:");
            Debug.Log("   - IsUnlocked = true");
            Debug.Log("   - Proper BuildingId (house_level1, house_level2, etc.)");
            Debug.Log("   - Upgrade costs defined in the array");
            Debug.Log("6. Make sure TokenInventory has sufficient starting resources");
            Debug.Log("7. Test by entering Building mode and clicking a home button");
            Debug.Log("===============================================");
        }
    }
} 