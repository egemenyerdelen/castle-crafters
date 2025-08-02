using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using _CastleCrafters.Scripts.Castle;
using _CastleCrafters.Scripts.Core.Managers;

namespace _CastleCrafters.Scripts.Core.Managers
{
    /// <summary>
    /// Mobile-specific diagnostic tool for building system issues
    /// </summary>
    public class MobileBuildingDiagnostic : MonoBehaviour
    {
        [Header("Debug Settings")]
        [SerializeField] private bool enableTouchLogging = true;
        [SerializeField] private bool showTouchDebugInfo = true;
        [SerializeField] private bool logUIDetection = true;
        
        [Header("Visual Debug")]
        [SerializeField] private bool showTouchIndicator = true;
        [SerializeField] private GameObject touchIndicatorPrefab;
        
        private GameObject currentTouchIndicator;
        private CastleManager castleManager;
        private Camera mainCamera;
        
        private void Start()
        {
            castleManager = CastleManager.Instance;
            mainCamera = Camera.main ?? FindFirstObjectByType<Camera>();
            
            if (enableTouchLogging)
            {
                Debug.Log("[Mobile Diagnostic] Started mobile building diagnostic");
                LogMobileCapabilities();
            }
        }
        
        private void Update()
        {
            if (enableTouchLogging)
            {
                CheckTouchInput();
            }
            
            if (showTouchDebugInfo)
            {
                UpdateTouchDebugInfo();
            }
        }
        
        /// <summary>
        /// Log mobile device capabilities
        /// </summary>
        [ContextMenu("Log Mobile Capabilities")]
        public void LogMobileCapabilities()
        {
            Debug.Log("=== MOBILE BUILDING DIAGNOSTIC ===");
            
            // Check input devices
            var touchscreen = Touchscreen.current;
            var mouse = Mouse.current;
            
            Debug.Log($"Touchscreen available: {touchscreen != null}");
            Debug.Log($"Mouse available: {mouse != null}");
            Debug.Log($"Platform: {Application.platform}");
            Debug.Log($"Is mobile platform: {Application.isMobilePlatform}");
            
            if (touchscreen != null)
            {
                Debug.Log($"Touch count: {touchscreen.touches.Count}");
                Debug.Log($"Primary touch available: {touchscreen.primaryTouch != null}");
            }
            
            // Check EventSystem
            if (EventSystem.current != null)
            {
                Debug.Log($"EventSystem found: {EventSystem.current.name}");
            }
            else
            {
                Debug.LogError("❌ No EventSystem found! This will cause UI detection issues.");
            }
            
            // Check CastleManager
            if (castleManager != null)
            {
                Debug.Log($"CastleManager found: ✅");
                Debug.Log($"Building mode: {castleManager.IsInBuildingMode}");
            }
            else
            {
                Debug.LogError("❌ CastleManager not found!");
            }
            
            // Check Camera
            if (mainCamera != null)
            {
                Debug.Log($"Main camera found: ✅ ({mainCamera.name})");
            }
            else
            {
                Debug.LogError("❌ Main camera not found!");
            }
        }
        
        /// <summary>
        /// Check and log touch input details
        /// </summary>
        private void CheckTouchInput()
        {
            var touchscreen = Touchscreen.current;
            if (touchscreen == null) return;
            
            if (touchscreen.touches.Count > 0)
            {
                var primaryTouch = touchscreen.primaryTouch;
                var phase = primaryTouch.phase.ReadValue();
                var position = primaryTouch.position.ReadValue();
                
                                 if (phase == UnityEngine.InputSystem.TouchPhase.Began)
                {
                                         Debug.Log($"[Mobile] Touch began at screen position: {position}");
                     
                     // Check if over UI
                     bool overUI = IsPointerOverUI(primaryTouch.touchId.ReadValue());
                    Debug.Log($"[Mobile] Touch over UI: {overUI}");
                    
                    // Convert to world position
                    if (mainCamera != null)
                    {
                        var worldPos = mainCamera.ScreenToWorldPoint(new Vector3(position.x, position.y, 0));
                        Debug.Log($"[Mobile] World position: {worldPos}");
                        
                        if (castleManager != null)
                        {
                            var gridPos = castleManager.WorldToGridPosition(worldPos);
                            Debug.Log($"[Mobile] Grid position: {gridPos}");
                            Debug.Log($"[Mobile] Building mode: {castleManager.IsInBuildingMode}");
                        }
                    }
                }
            }
        }
        
        /// <summary>
        /// Update visual debug information
        /// </summary>
        private void UpdateTouchDebugInfo()
        {
            var touchscreen = Touchscreen.current;
            if (touchscreen == null) return;
            
            if (showTouchIndicator && touchscreen.touches.Count > 0)
            {
                var primaryTouch = touchscreen.primaryTouch;
                var touchPosition = primaryTouch.position.ReadValue();
                
                // Show touch indicator
                if (currentTouchIndicator == null && touchIndicatorPrefab != null)
                {
                    currentTouchIndicator = Instantiate(touchIndicatorPrefab);
                }
                
                if (currentTouchIndicator != null && mainCamera != null)
                {
                    var worldPos = mainCamera.ScreenToWorldPoint(new Vector3(touchPosition.x, touchPosition.y, 10f));
                    currentTouchIndicator.transform.position = worldPos;
                    currentTouchIndicator.SetActive(true);
                }
            }
            else if (currentTouchIndicator != null)
            {
                currentTouchIndicator.SetActive(false);
            }
        }
        
        /// <summary>
        /// Check if pointer is over UI (mobile-friendly)
        /// </summary>
        private bool IsPointerOverUI(int touchId = -1)
        {
            if (EventSystem.current == null)
                return false;
                
            if (touchId >= 0)
            {
                return EventSystem.current.IsPointerOverGameObject(touchId);
            }
            else
            {
                return EventSystem.current.IsPointerOverGameObject();
            }
        }
        
        /// <summary>
        /// Force start building mode for testing
        /// </summary>
        [ContextMenu("Test Building Mode")]
        public void TestBuildingMode()
        {
            if (castleManager != null)
            {
                Debug.Log("[Mobile] Force starting building mode for house_level1");
                castleManager.StartBuildingPlacement("house_level1");
            }
            else
            {
                Debug.LogError("[Mobile] CastleManager not found!");
            }
        }
        
        /// <summary>
        /// Test touch coordinate conversion
        /// </summary>
        [ContextMenu("Test Touch Coordinates")]
        public void TestTouchCoordinates()
        {
            var touchscreen = Touchscreen.current;
            if (touchscreen != null && touchscreen.touches.Count > 0)
            {
                var primaryTouch = touchscreen.primaryTouch;
                var screenPos = primaryTouch.position.ReadValue();
                
                Debug.Log($"[Mobile Test] Screen position: {screenPos}");
                Debug.Log($"[Mobile Test] Screen size: {Screen.width}x{Screen.height}");
                
                if (mainCamera != null)
                {
                    var worldPos = mainCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, 0));
                    Debug.Log($"[Mobile Test] World position: {worldPos}");
                    
                    if (castleManager != null)
                    {
                        var gridPos = castleManager.WorldToGridPosition(worldPos);
                        Debug.Log($"[Mobile Test] Grid position: {gridPos}");
                        Debug.Log($"[Mobile Test] Grid size: {castleManager.CastleGridSize}");
                    }
                }
            }
            else
            {
                Debug.Log("[Mobile Test] No touch input detected");
            }
        }
        
        /// <summary>
        /// Show debugging information on screen
        /// </summary>
        private void OnGUI()
        {
            if (!showTouchDebugInfo) return;
            
            var touchscreen = Touchscreen.current;
            if (touchscreen == null) return;
            
            GUILayout.BeginArea(new Rect(10, 10, 300, 200));
            GUILayout.Label("Mobile Building Debug", new GUIStyle(GUI.skin.label) { fontSize = 16 });
            
            GUILayout.Label($"Touch count: {touchscreen.touches.Count}");
            
            if (touchscreen.touches.Count > 0)
            {
                var primaryTouch = touchscreen.primaryTouch;
                var position = primaryTouch.position.ReadValue();
                var phase = primaryTouch.phase.ReadValue();
                
                GUILayout.Label($"Touch position: {position}");
                                 GUILayout.Label($"Touch phase: {phase}");
                 
                 bool overUI = IsPointerOverUI(primaryTouch.touchId.ReadValue());
                GUILayout.Label($"Over UI: {overUI}");
                
                if (castleManager != null)
                {
                    GUILayout.Label($"Building mode: {castleManager.IsInBuildingMode}");
                }
            }
            
            GUILayout.EndArea();
        }
    }
} 