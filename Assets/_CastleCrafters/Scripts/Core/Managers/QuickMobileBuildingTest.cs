using UnityEngine;
using _CastleCrafters.Scripts.Castle;
using _CastleCrafters.Scripts.Core.Managers;

namespace _CastleCrafters.Scripts.Core.Managers
{
    /// <summary>
    /// Quick test script to validate mobile building fix
    /// Add this to any GameObject to test building functionality
    /// </summary>
    public class QuickMobileBuildingTest : MonoBehaviour
    {
        [Header("Quick Test")]
        [SerializeField] private bool autoStartBuilding = true;
        [SerializeField] private string buildingIdToTest = "house_level1";
        
        private void Start()
        {
            if (autoStartBuilding)
            {
                // Wait a frame for everything to initialize
                Invoke(nameof(StartTestBuilding), 0.1f);
            }
        }
        
        /// <summary>
        /// Start building mode for testing
        /// </summary>
        [ContextMenu("Start Test Building")]
        public void StartTestBuilding()
        {
            var castleManager = CastleManager.Instance;
            if (castleManager == null)
            {
                Debug.LogError("❌ CastleManager not found!");
                return;
            }
            
            Debug.Log($"🏠 Starting test building: {buildingIdToTest}");
            castleManager.StartBuildingPlacement(buildingIdToTest);
            
            if (castleManager.IsInBuildingMode)
            {
                Debug.Log("✅ Building mode active! Touch the screen to place building.");
                Debug.Log("📱 Mobile users: Tap anywhere on the castle area to place the building.");
            }
            else
            {
                Debug.LogError("❌ Failed to start building mode. Check console for errors.");
            }
        }
        
        /// <summary>
        /// Run quick diagnostic
        /// </summary>
        [ContextMenu("Run Quick Diagnostic")]
        public void RunQuickDiagnostic()
        {
            Debug.Log("=== QUICK MOBILE BUILDING DIAGNOSTIC ===");
            
            // Check if we're on mobile
            Debug.Log($"Platform: {Application.platform}");
            Debug.Log($"Is Mobile: {Application.isMobilePlatform}");
            
            // Check input system
            var touchscreen = UnityEngine.InputSystem.Touchscreen.current;
            Debug.Log($"Touchscreen Available: {touchscreen != null}");
            
            // Check building system
            var castleManager = CastleManager.Instance;
            Debug.Log($"CastleManager Available: {castleManager != null}");
            
            if (castleManager != null)
            {
                Debug.Log($"Building Mode Active: {castleManager.IsInBuildingMode}");
            }
            
            // Check input handler
            var inputHandler = FindFirstObjectByType<BuildingInputHandler>();
            Debug.Log($"BuildingInputHandler Available: {inputHandler != null}");
            
            Debug.Log("=== END DIAGNOSTIC ===");
        }
    }
} 