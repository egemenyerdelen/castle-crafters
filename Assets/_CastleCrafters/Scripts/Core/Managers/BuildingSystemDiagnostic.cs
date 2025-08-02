using UnityEngine;
using _CastleCrafters.Scripts.Castle;
using _CastleCrafters.Scripts.Core.Managers;
using _CastleCrafters.Scripts.Data.Buildings;
using _CastleCrafters.Scripts.Events.GameEvents;

namespace _CastleCrafters.Scripts.Core.Managers
{
    /// <summary>
    /// Diagnostic tool to identify and fix building system issues
    /// </summary>
    public class BuildingSystemDiagnostic : MonoBehaviour
    {
        [Header("Debug Controls")]
        [SerializeField] private bool runDiagnosticOnStart = true;
        [SerializeField] private bool debugMode = true;
        
        [Header("Quick Fixes")]
        [SerializeField] private bool giveResourcesForTesting = false;
        [SerializeField] private int testGoldAmount = 1000;
        [SerializeField] private int testWoodAmount = 500;
        [SerializeField] private int testStoneAmount = 500;
        
        private void Start()
        {
            if (runDiagnosticOnStart)
            {
                // Wait a frame for all systems to initialize
                Invoke(nameof(RunFullDiagnostic), 0.5f);
            }
        }
        
        /// <summary>
        /// Run comprehensive diagnostic of the building system
        /// </summary>
        [ContextMenu("Run Full Diagnostic")]
        public void RunFullDiagnostic()
        {
            Debug.Log("=== BUILDING SYSTEM DIAGNOSTIC ===");
            
            CheckCastleManager();
            CheckTokenInventory();
            CheckBuildingData();
            CheckResources();
            CheckHomeBuildings();
            
            Debug.Log("=== DIAGNOSTIC COMPLETE ===");
        }
        
        /// <summary>
        /// Give test resources for building homes
        /// </summary>
        [ContextMenu("Give Test Resources")]
        public void GiveTestResources()
        {
            var tokenInventory = TokenInventory.Instance;
            if (tokenInventory != null)
            {
                tokenInventory.AddTokens(ResourceType.Gold, testGoldAmount);
                tokenInventory.AddTokens(ResourceType.Wood, testWoodAmount);
                tokenInventory.AddTokens(ResourceType.Stone, testStoneAmount);
                
                Debug.Log($"[Diagnostic] Added test resources: {testGoldAmount} Gold, {testWoodAmount} Wood, {testStoneAmount} Stone");
            }
            else
            {
                Debug.LogError("[Diagnostic] TokenInventory not found!");
            }
        }
        
        /// <summary>
        /// Force start building placement for house_level1
        /// </summary>
        [ContextMenu("Test Home Building")]
        public void TestHomeBuildingPlacement()
        {
            var castleManager = CastleManager.Instance;
            if (castleManager != null)
            {
                Debug.Log("[Diagnostic] Attempting to start building placement for house_level1");
                castleManager.StartBuildingPlacement("house_level1");
            }
            else
            {
                Debug.LogError("[Diagnostic] CastleManager not found!");
            }
        }
        
        private void CheckCastleManager()
        {
            Debug.Log("--- Checking CastleManager ---");
            
            var castleManager = CastleManager.Instance;
            if (castleManager == null)
            {
                Debug.LogError("❌ CastleManager.Instance is NULL! The singleton is not properly initialized.");
                return;
            }
            
            Debug.Log("✅ CastleManager found");
            
            var availableBuildings = castleManager.AvailableBuildings;
            if (availableBuildings == null || availableBuildings.Length == 0)
            {
                Debug.LogError("❌ CastleManager.AvailableBuildings is empty! No buildings configured.");
                return;
            }
            
            Debug.Log($"✅ Found {availableBuildings.Length} available buildings");
            
            // List all available buildings
            foreach (var building in availableBuildings)
            {
                if (building != null)
                {
                    Debug.Log($"  - {building.BuildingId}: {building.DisplayName}");
                }
                else
                {
                    Debug.LogWarning("  - NULL building data found in array");
                }
            }
        }
        
        private void CheckTokenInventory()
        {
            Debug.Log("--- Checking TokenInventory ---");
            
            var tokenInventory = TokenInventory.Instance;
            if (tokenInventory == null)
            {
                Debug.LogError("❌ TokenInventory.Instance is NULL!");
                return;
            }
            
            Debug.Log("✅ TokenInventory found");
            
            // Check current resource amounts
            var gold = tokenInventory.GetTokenAmount(ResourceType.Gold);
            var wood = tokenInventory.GetTokenAmount(ResourceType.Wood);
            var stone = tokenInventory.GetTokenAmount(ResourceType.Stone);
            
            Debug.Log($"Current Resources: Gold={gold}, Wood={wood}, Stone={stone}");
            
            // Check if player has enough for basic house
            bool canAffordHouse = gold >= 50 && wood >= 15 && stone >= 10;
            Debug.Log($"Can afford House Level 1 (50G, 15W, 10S): {(canAffordHouse ? "✅ YES" : "❌ NO")}");
            
            if (!canAffordHouse && giveResourcesForTesting)
            {
                Debug.Log("Giving test resources...");
                GiveTestResources();
            }
        }
        
        private void CheckBuildingData()
        {
            Debug.Log("--- Checking Building Data ---");
            
            // Try to load house building data from Resources
            var houseLvl1 = Resources.Load<BuildingData>("BuildingData/House_Level1");
            if (houseLvl1 == null)
            {
                Debug.LogError("❌ House_Level1 BuildingData not found in Resources/BuildingData/!");
                return;
            }
            
            Debug.Log("✅ House_Level1 BuildingData found");
            Debug.Log($"  BuildingId: {houseLvl1.BuildingId}");
            Debug.Log($"  DisplayName: {houseLvl1.DisplayName}");
            Debug.Log($"  IsUnlocked: {houseLvl1.IsUnlocked}");
            
            var cost = houseLvl1.GetUpgradeCost(0); // Level 0->1 is building cost
            if (cost != null)
            {
                Debug.Log($"  Cost: {cost.GoldCost} Gold");
                foreach (var resourceCost in cost.ResourceCosts)
                {
                    Debug.Log($"    + {resourceCost.Amount} {resourceCost.ResourceType}");
                }
            }
            else
            {
                Debug.LogWarning("  No cost data found (might be free)");
            }
        }
        
        private void CheckResources()
        {
            Debug.Log("--- Checking Resource Types ---");
            
            // Verify resource types are properly defined
            var resourceTypes = System.Enum.GetValues(typeof(ResourceType));
            Debug.Log($"Available Resource Types ({resourceTypes.Length}):");
            
            foreach (ResourceType resourceType in resourceTypes)
            {
                Debug.Log($"  {(int)resourceType}: {resourceType}");
            }
        }
        
        private void CheckHomeBuildings()
        {
            Debug.Log("--- Checking Home Building Setup ---");
            
            var castleManager = CastleManager.Instance;
            if (castleManager == null) return;
            
            // Check if home buildings are in available buildings
            string[] homeIds = { "house_level1", "house_level2", "house_level3", "house_level4" };
            
            foreach (string homeId in homeIds)
            {
                var buildingData = castleManager.GetBuildingData(homeId);
                if (buildingData != null)
                {
                    Debug.Log($"✅ {homeId} is available in CastleManager");
                    
                    // Test affordability
                    var tokenInventory = TokenInventory.Instance;
                    if (tokenInventory != null)
                    {
                        var cost = buildingData.GetUpgradeCost(0);
                        if (cost != null)
                        {
                            bool canAfford = true;
                            string costStr = $"{cost.GoldCost}G";
                            
                            if (tokenInventory.GetTokenAmount(ResourceType.Gold) < cost.GoldCost)
                                canAfford = false;
                                
                            foreach (var resourceCost in cost.ResourceCosts)
                            {
                                costStr += $", {resourceCost.Amount}{resourceCost.ResourceType}";
                                if (tokenInventory.GetTokenAmount(resourceCost.ResourceType) < resourceCost.Amount)
                                    canAfford = false;
                            }
                            
                            Debug.Log($"  Cost: {costStr} - Can Afford: {(canAfford ? "✅" : "❌")}");
                        }
                    }
                }
                else
                {
                    Debug.LogError($"❌ {homeId} NOT found in CastleManager.AvailableBuildings!");
                }
            }
        }
        
        /// <summary>
        /// Reset player resources to test building with fresh resources
        /// </summary>
        [ContextMenu("Reset Resources To Default")]
        public void ResetResourcesToDefault()
        {
            var tokenInventory = TokenInventory.Instance;
            if (tokenInventory != null)
            {
                tokenInventory.ResetToDefaults();
                Debug.Log("[Diagnostic] Reset resources to default starting amounts");
            }
        }
        
        /// <summary>
        /// Check if UI buttons are properly setup
        /// </summary>
        [ContextMenu("Check UI Building Buttons")]
        public void CheckUIBuildingButtons()
        {
            Debug.Log("--- Checking UI Building Buttons ---");
            
            var buildingButtons = FindObjectsByType<_CastleCrafters.Scripts.UI.Components.BuildingButton>(FindObjectsSortMode.None);
            Debug.Log($"Found {buildingButtons.Length} BuildingButton components");
            
            foreach (var button in buildingButtons)
            {
                Debug.Log($"  BuildingButton: {button.name}");
            }
            
            // Also check for regular buttons in building panel
            var allButtons = FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None);
            int buildingRelatedButtons = 0;
            
            foreach (var button in allButtons)
            {
                if (button.name.ToLower().Contains("building") || button.name.ToLower().Contains("house"))
                {
                    buildingRelatedButtons++;
                    Debug.Log($"  Potential building button: {button.name}");
                }
            }
            
            Debug.Log($"Found {buildingRelatedButtons} potential building-related buttons");
        }
    }
} 