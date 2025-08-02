using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using _CastleCrafters.Scripts.Castle;

namespace _CastleCrafters.Scripts.Core.Managers
{
    /// <summary>
    /// Comprehensive fix and validation for mobile building input issues
    /// This script addresses the touch input problems on mobile devices
    /// </summary>
    public class MobileBuildingFix : MonoBehaviour
    {
        [Header("Debug Settings")]
        [SerializeField] private bool enableDebugMode = true;
        [SerializeField] private bool showOnScreenDebug = false;
        
        [Header("Validation")]
        [SerializeField] private bool autoValidateOnStart = true;
        
        private CastleManager _castleManager;
        private BuildingInputHandler _inputHandler;
        private Camera _mainCamera;
        private Canvas _debugCanvas;
        private UnityEngine.UI.Text _debugText;
        
        #region Unity Lifecycle
        
        private void Start()
        {
            // Get required components
            _castleManager = CastleManager.Instance;
            _inputHandler = FindFirstObjectByType<BuildingInputHandler>();
            _mainCamera = Camera.main ?? FindFirstObjectByType<Camera>();
            
            if (autoValidateOnStart)
            {
                ValidateSystemComponents();
                ValidateInputSystemConfiguration();
            }
            
            if (showOnScreenDebug)
            {
                CreateDebugUI();
            }
        }
        
        private void Update()
        {
            if (showOnScreenDebug && _debugText != null)
            {
                UpdateDebugDisplay();
            }
        }
        
        #endregion
        
        #region Validation Methods
        
        /// <summary>
        /// Validate all required system components
        /// </summary>
        [ContextMenu("Validate System Components")]
        public void ValidateSystemComponents()
        {
            Debug.Log("=== MOBILE BUILDING FIX: SYSTEM VALIDATION ===");
            
            bool allValid = true;
            
            // Check CastleManager
            if (_castleManager == null)
            {
                Debug.LogError("❌ CastleManager not found! Building placement will not work.");
                allValid = false;
            }
            else
            {
                Debug.Log("✅ CastleManager found");
            }
            
            // Check BuildingInputHandler
            if (_inputHandler == null)
            {
                Debug.LogError("❌ BuildingInputHandler not found! Touch input will not work.");
                allValid = false;
            }
            else
            {
                Debug.Log("✅ BuildingInputHandler found");
            }
            
            // Check Camera
            if (_mainCamera == null)
            {
                Debug.LogError("❌ Main Camera not found! World position calculations will fail.");
                allValid = false;
            }
            else
            {
                Debug.Log($"✅ Main Camera found: {_mainCamera.name}");
                ValidateCameraConfiguration();
            }
            
            // Check EventSystem
            if (EventSystem.current == null)
            {
                Debug.LogError("❌ EventSystem not found! UI touch detection will fail.");
                allValid = false;
            }
            else
            {
                Debug.Log($"✅ EventSystem found: {EventSystem.current.name}");
            }
            
            Debug.Log($"=== VALIDATION RESULT: {(allValid ? "✅ ALL SYSTEMS VALID" : "❌ ISSUES FOUND")} ===");
        }
        
        /// <summary>
        /// Validate camera configuration for proper 2D world calculations
        /// </summary>
        private void ValidateCameraConfiguration()
        {
            if (_mainCamera == null) return;
            
            Debug.Log("--- Camera Configuration ---");
            Debug.Log($"Camera Type: {(_mainCamera.orthographic ? "Orthographic" : "Perspective")}");
            Debug.Log($"Camera Position: {_mainCamera.transform.position}");
            Debug.Log($"Camera Rotation: {_mainCamera.transform.rotation.eulerAngles}");
            
            if (_mainCamera.orthographic)
            {
                Debug.Log($"Orthographic Size: {_mainCamera.orthographicSize}");
            }
            else
            {
                Debug.Log($"Field of View: {_mainCamera.fieldOfView}");
                Debug.LogWarning("⚠️ Perspective camera detected. 2D building games typically use Orthographic cameras.");
            }
            
            Debug.Log($"Near Clip Plane: {_mainCamera.nearClipPlane}");
            Debug.Log($"Far Clip Plane: {_mainCamera.farClipPlane}");
        }
        
        /// <summary>
        /// Validate Input System configuration
        /// </summary>
        [ContextMenu("Validate Input System")]
        public void ValidateInputSystemConfiguration()
        {
            Debug.Log("=== INPUT SYSTEM VALIDATION ===");
            
            // Check available input devices
            var touchscreen = Touchscreen.current;
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            
            Debug.Log($"Platform: {Application.platform}");
            Debug.Log($"Is Mobile Platform: {Application.isMobilePlatform}");
            Debug.Log($"Touchscreen Available: {touchscreen != null}");
            Debug.Log($"Mouse Available: {mouse != null}");
            Debug.Log($"Keyboard Available: {keyboard != null}");
            
            if (touchscreen != null)
            {
                Debug.Log($"Touch Support: ✅");
                Debug.Log($"Active Touches: {touchscreen.touches.Count}");
            }
            else if (Application.isMobilePlatform)
            {
                Debug.LogWarning("⚠️ Mobile platform but no touchscreen detected!");
            }
            
            // Check Input System backend
            #if ENABLE_INPUT_SYSTEM
            Debug.Log("✅ New Input System is enabled");
            #else
            Debug.LogWarning("⚠️ New Input System not enabled - using legacy Input Manager");
            #endif
            
            #if ENABLE_LEGACY_INPUT_MANAGER
            Debug.Log("⚠️ Legacy Input Manager is also enabled (dual mode)");
            #endif
        }
        
        #endregion
        
        #region Testing Methods
        
        /// <summary>
        /// Test touch input conversion without requiring actual building mode
        /// </summary>
        [ContextMenu("Test Touch Conversion")]
        public void TestTouchConversion()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("Touch conversion test requires Play mode");
                return;
            }
            
            var touchscreen = Touchscreen.current;
            if (touchscreen == null)
            {
                Debug.Log("No touchscreen available for testing");
                return;
            }
            
            if (touchscreen.touches.Count == 0)
            {
                Debug.Log("No active touches - tap the screen to test");
                return;
            }
            
            var primaryTouch = touchscreen.primaryTouch;
            var touchPosition = primaryTouch.position.ReadValue();
            
            // Test world position conversion
            var worldPosition = _mainCamera.ScreenToWorldPoint(new Vector3(touchPosition.x, touchPosition.y, _mainCamera.nearClipPlane));
            worldPosition.z = 0f;
            
            Debug.Log($"✅ Touch Conversion Test:");
            Debug.Log($"   Screen: {touchPosition}");
            Debug.Log($"   World: {worldPosition}");
            
            if (_castleManager != null)
            {
                var gridPosition = _castleManager.WorldToGridPosition(worldPosition);
                Debug.Log($"   Grid: {gridPosition}");
                
                // Test if position is valid for building
                var canPlace = _castleManager.CastleGrid.CanPlaceBuilding(gridPosition, Vector2Int.one);
                Debug.Log($"   Can Place Building: {canPlace}");
            }
        }
        
        /// <summary>
        /// Force start building mode for testing
        /// </summary>
        [ContextMenu("Force Start House Building")]
        public void ForceStartHouseBuilding()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("Building test requires Play mode");
                return;
            }
            
            if (_castleManager == null)
            {
                Debug.LogError("CastleManager not found!");
                return;
            }
            
            Debug.Log("🏠 Force starting house building mode...");
            _castleManager.StartBuildingPlacement("house_level1");
            
            if (_castleManager.IsInBuildingMode)
            {
                Debug.Log("✅ Building mode started successfully!");
                Debug.Log("💡 Now tap on the screen to test building placement");
            }
            else
            {
                Debug.LogError("❌ Failed to start building mode");
            }
        }
        
        #endregion
        
        #region Debug UI
        
        /// <summary>
        /// Create on-screen debug UI for mobile testing
        /// </summary>
        private void CreateDebugUI()
        {
            // Create a canvas for debug text
            GameObject canvasGO = new GameObject("Debug Canvas");
            _debugCanvas = canvasGO.AddComponent<Canvas>();
            _debugCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _debugCanvas.sortingOrder = 999;
            
            var canvasScaler = canvasGO.AddComponent<UnityEngine.UI.CanvasScaler>();
            canvasScaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasScaler.referenceResolution = new Vector2(1920, 1080);
            
            canvasGO.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            
            // Create debug text
            GameObject textGO = new GameObject("Debug Text");
            textGO.transform.SetParent(canvasGO.transform, false);
            
            _debugText = textGO.AddComponent<UnityEngine.UI.Text>();
            _debugText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            _debugText.fontSize = 24;
            _debugText.color = Color.white;
            _debugText.alignment = TextAnchor.UpperLeft;
            
            var rectTransform = textGO.GetComponent<RectTransform>();
            rectTransform.anchorMin = new Vector2(0, 1);
            rectTransform.anchorMax = new Vector2(1, 1);
            rectTransform.offsetMin = new Vector2(10, -300);
            rectTransform.offsetMax = new Vector2(-10, -10);
        }
        
        /// <summary>
        /// Update on-screen debug display
        /// </summary>
        private void UpdateDebugDisplay()
        {
            if (_debugText == null) return;
            
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("=== MOBILE BUILDING DEBUG ===");
            sb.AppendLine($"Platform: {Application.platform}");
            
            var touchscreen = Touchscreen.current;
            if (touchscreen != null)
            {
                sb.AppendLine($"Touches: {touchscreen.touches.Count}");
                if (touchscreen.touches.Count > 0)
                {
                    var touch = touchscreen.primaryTouch;
                    sb.AppendLine($"Touch Pos: {touch.position.ReadValue()}");
                    sb.AppendLine($"Touch Phase: {touch.phase.ReadValue()}");
                }
            }
            else
            {
                sb.AppendLine("No Touchscreen");
            }
            
            sb.AppendLine($"Building Mode: {(_castleManager?.IsInBuildingMode ?? false)}");
            sb.AppendLine($"EventSystem: {(EventSystem.current != null ? "OK" : "MISSING")}");
            sb.AppendLine($"Camera: {(_mainCamera != null ? _mainCamera.name : "MISSING")}");
            
            _debugText.text = sb.ToString();
        }
        
        #endregion
    }
} 