using System.Collections;
using _CastleCrafters.Scripts.Core.Managers;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using _CastleCrafters.Scripts.Events;
using _CastleCrafters.Scripts.Events.GameEvents;

namespace _CastleCrafters.Scripts.Castle
{
    /// <summary>
    /// Handles user input for castle building placement and interaction
    /// </summary>
    public class BuildingInputHandler : MonoBehaviour
    {
        [Header("Input Settings")]
        [SerializeField] private LayerMask groundLayerMask = 1;
        [SerializeField] private LayerMask buildingLayerMask = 1;
        [SerializeField] private float doubleClickTime = 0.3f;
        
        [Header("Visual Feedback")]
        [SerializeField] private GameObject gridVisualizationPrefab;
        [SerializeField] private Material validPlacementMaterial;
        [SerializeField] private Material invalidPlacementMaterial;
        
        // Input system
        private Camera _mainCamera;
        private CastleManager _castleManager;
        
        // Mouse/Touch tracking
        private float _lastClickTime = 0f;
        private Vector2Int _lastGridPosition;
        private Vector2Int _currentGridPosition;
        
        // Visual feedback
        private GameObject _gridVisualization;
        private GameObject _placementIndicator;
        
        
        // Public properties for camera controller
        public bool IsBuildingModeActive => _castleManager != null && _castleManager.IsInBuildingMode;
        public bool ShouldPreventCameraPanning { get; private set; } = false;
        
        #region Unity Lifecycle
        
        private void Awake()
        {
            // Try to find main camera
            _mainCamera = Camera.main;
            if (_mainCamera == null)
            {
                Debug.LogWarning("Camera.main is null, searching for any camera...");
                _mainCamera = FindFirstObjectByType<Camera>();
            }
            
            if (_mainCamera == null)
            {
                Debug.LogError("No camera found! BuildingInputHandler will not work properly.");
            }
            else
            {
                Debug.Log($"BuildingInputHandler using camera: {_mainCamera.name}");
            }
        }
        
        private void Start()
        {
            _castleManager = CastleManager.Instance;
            
            // Subscribe to events
            EventBus.Instance?.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            
            // Create grid visualization if prefab is provided
            if (gridVisualizationPrefab != null)
            {
                _gridVisualization = Instantiate(gridVisualizationPrefab);
                _gridVisualization.SetActive(false);
            }
            
            // Debug ground layer setup
            Debug.Log($"BuildingInputHandler groundLayerMask: {groundLayerMask.value} (Layer names: {LayerMaskToString(groundLayerMask)})");
        }
        
        private string LayerMaskToString(LayerMask mask)
        {
            var result = "";
            for (var i = 0; i < 32; i++)
            {
                if ((mask & (1 << i)) != 0)
                {
                    if (result != "") result += ", ";
                    result += LayerMask.LayerToName(i);
                }
            }
            return result == "" ? "None" : result;
        }
        
        private void Update()
        {
            HandleInput();
            UpdateVisualFeedback();
        }
        
        private void OnDestroy()
        {
            if (EventBus.Instance != null)
            {
                EventBus.Instance.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            }
        }
        
        #endregion
        
        
        #region Coroutines
        
        private System.Collections.IEnumerator ResetCameraPanningPrevention()
        {
            yield return null; // Wait one frame
            ShouldPreventCameraPanning = false;
        }
        
        #endregion
        
        #region Input Handling
        
        private void HandleInput()
        {
            if (_castleManager == null)
                return;
                
            // Ensure we have a valid camera
            if (_mainCamera == null)
            {
                _mainCamera = Camera.main ?? FindFirstObjectByType<Camera>();
                if (_mainCamera == null)
                {
                    Debug.LogError("Still no camera found! Input will not work.");
                    return;
                }
            }
                
            // Handle mouse/touch input
            if (Mouse.current != null)
            {
                HandleMouseInput();
            }
            
            // Handle touch input for mobile devices
            if (Touchscreen.current != null)
            {
                HandleTouchInput();
            }
            
            // Handle keyboard shortcuts
            HandleKeyboardInput();
        }
        
        private void HandleMouseInput()
        {
            // Don't handle building input if pointer is over UI
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;
                
            // Skip mouse input if we have active touch input (prevent conflicts on mobile)
            if (Touchscreen.current != null && Touchscreen.current.touches.Count > 0)
                return;
                
            var mousePosition = Mouse.current.position.ReadValue();
            var worldPosition = GetWorldPositionFromScreen(mousePosition);
            
            if (worldPosition.HasValue)
            {
                var newGridPosition = _castleManager.WorldToGridPosition(worldPosition.Value);
                
                // Clamp grid position to valid bounds
                var gridSize = _castleManager.CastleGridSize;
                newGridPosition.x = Mathf.Clamp(newGridPosition.x, 0, gridSize.x - 1);
                newGridPosition.y = Mathf.Clamp(newGridPosition.y, 0, gridSize.y - 1);
                
                // Update current grid position and preview if in building mode
                if (newGridPosition != _currentGridPosition)
                {
                    _currentGridPosition = newGridPosition;
                    
                    // Update placement preview position if in building mode
                    if (_castleManager.IsInBuildingMode)
                    {
                        _castleManager.UpdatePlacementPreviewPosition(_currentGridPosition);
                    }
                }
                
                // Handle mouse click
                if (Mouse.current.leftButton.wasPressedThisFrame)
                {
                    HandleMouseClick();
                }
                
                // Handle right click for cancellation
                if (Mouse.current.rightButton.wasPressedThisFrame)
                {
                    HandleRightClick();
                }
            }
        }
        
        private void HandleTouchInput()
        {
            // Don't handle touch input if pointer is over UI (for mobile)
            if (IsTouchOverUI())
            {
                Debug.Log("[Touch] Touch input blocked - over UI");
                return;
            }
                
            var touchscreen = Touchscreen.current;
            if (touchscreen.touches.Count == 0)
                return;
                
            // Get the primary touch (first finger)
            var primaryTouch = touchscreen.primaryTouch;
            
            // Only handle single finger touches for building placement
            if (touchscreen.touches.Count > 1)
            {
                Debug.Log("[Touch] Multi-touch detected, ignoring for building placement");
                return;
            }
                
            var touchPosition = primaryTouch.position.ReadValue();
            var worldPosition = GetWorldPositionFromScreen(touchPosition);
            
            Debug.Log($"[Touch] Touch position: {touchPosition}, World position: {worldPosition}");
            
            if (worldPosition.HasValue)
            {
                var newGridPosition = _castleManager.WorldToGridPosition(worldPosition.Value);
                
                // Clamp grid position to valid bounds
                var gridSize = _castleManager.CastleGridSize;
                newGridPosition.x = Mathf.Clamp(newGridPosition.x, 0, gridSize.x - 1);
                newGridPosition.y = Mathf.Clamp(newGridPosition.y, 0, gridSize.y - 1);
                
                // Update current grid position and preview if in building mode
                if (newGridPosition != _currentGridPosition)
                {
                    _currentGridPosition = newGridPosition;
                    
                    Debug.Log($"[Touch] Updated grid position to: {_currentGridPosition}");
                    
                    // Update placement preview position if in building mode
                    if (_castleManager.IsInBuildingMode)
                    {
                        _castleManager.UpdatePlacementPreviewPosition(_currentGridPosition);
                        Debug.Log($"[Touch] Updated preview position in building mode");
                    }
                }
                
                // Handle touch tap (equivalent to mouse click)
                if (primaryTouch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Began)
                {
                    Debug.Log($"[Touch] Touch began at grid position {_currentGridPosition}, building mode: {_castleManager.IsInBuildingMode}");
                    HandleTouchTap();
                }
            }
            else
            {
                Debug.LogWarning("[Touch] Could not convert touch position to world position");
            }
        }
        
        private void HandleTouchTap()
        {
            // Prevent camera panning while handling building touches
            ShouldPreventCameraPanning = true;
            
            Debug.Log($"[Touch] HandleTouchTap called - Building mode: {_castleManager.IsInBuildingMode}");
            
            if (_castleManager.IsInBuildingMode)
            {
                // Ensure preview is at the touched position
                _castleManager.UpdatePlacementPreviewPosition(_currentGridPosition);
                
                Debug.Log($"[Touch] Attempting to place building at grid position: {_currentGridPosition}");
                
                // Try to place building
                var success = _castleManager.TryPlaceBuilding(_currentGridPosition);

                Debug.Log(success 
                    ? $"[Touch] ✅ Building placed successfully at {_currentGridPosition}" 
                    : $"[Touch] ❌ Cannot place building at {_currentGridPosition}");
                    
                // Add haptic feedback for mobile
                if (success)
                {
                    // Light haptic feedback on successful placement
                    #if UNITY_ANDROID || UNITY_IOS
                    Handheld.Vibrate();
                    Debug.Log("[Touch] Haptic feedback triggered");
                    #endif
                }
                else
                {
                    // Log additional info for failed placement
                    Debug.Log($"[Touch] Placement failed - Grid size: {_castleManager.CastleGridSize}, Current building: {(_castleManager.IsInBuildingMode ? "Available" : "None")}");
                }
            }
            else
            {
                Debug.Log("[Touch] Not in building mode, checking for building selection");
                // Check for building selection with touch
                HandleTouchBuildingSelection();
            }
            
            // Reset camera panning prevention after a frame
            StartCoroutine(ResetCameraPanningPrevention());
        }
        
        private void HandleTouchBuildingSelection()
        {
            // Use touch position instead of mouse position
            var touchPosition = Touchscreen.current.primaryTouch.position.ReadValue();
            var ray = _mainCamera.ScreenPointToRay(touchPosition);

            if (Physics.Raycast(ray, out var hit, Mathf.Infinity, buildingLayerMask))
            {
                var building = hit.collider.GetComponent<Building>();
                if (building != null)
                {
                    // For touch, we don't have double-click, so just select
                    building.SelectBuilding();
                    Debug.Log($"[Touch] Selected building: {building.BuildingData?.DisplayName}");
                }
            }
        }
        
        private void HandleMouseClick()
        {
            // Prevent camera panning while handling building clicks
            ShouldPreventCameraPanning = true;
            
            if (_castleManager.IsInBuildingMode)
            {
                // Ensure preview is at the clicked position
                _castleManager.UpdatePlacementPreviewPosition(_currentGridPosition);
                
                // Try to place building
                var success = _castleManager.TryPlaceBuilding(_currentGridPosition);

                Debug.Log(success 
                    ? $"Building placed at {_currentGridPosition}" : "Cannot place building at this location");
                // Could add visual/audio feedback for invalid placement
            }
            else
            {
                // Check for building selection
                HandleBuildingSelection();
            }
            
            // Reset camera panning prevention after a frame
            StartCoroutine(ResetCameraPanningPrevention());
        }
        
        private void HandleRightClick()
        {
            if (_castleManager.IsInBuildingMode)
            {
                _castleManager.CancelBuildingPlacement();
                Debug.Log("Building placement cancelled");
            }
            else
            {
                // Deselect all buildings
                var allBuildings = FindObjectsByType<Building>(FindObjectsSortMode.None);
                foreach (var building in allBuildings)
                {
                    building.DeselectBuilding();
                }
                
                EventBus.Instance?.Publish(new HideUIEvent("BuildingInfo"));
            }
        }
        
        private void HandleBuildingSelection()
        {
            var ray = _mainCamera.ScreenPointToRay(Mouse.current.position.ReadValue());

            if (Physics.Raycast(ray, out var hit, Mathf.Infinity, buildingLayerMask))
            {
                var building = hit.collider.GetComponent<Building>();
                if (building != null)
                {
                    // Check for double-click for quick upgrade
                    var isDoubleClick = Time.time - _lastClickTime < doubleClickTime && 
                                        _currentGridPosition == _lastGridPosition;
                    
                    _lastClickTime = Time.time;
                    _lastGridPosition = _currentGridPosition;
                    
                    if (isDoubleClick && building.CanUpgrade())
                    {
                        building.UpgradeBuilding();
                    }
                    else
                    {
                        // Regular selection
                        building.SelectBuilding();
                    }
                }
            }
        }
        
        private void HandleKeyboardInput()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
                return;
                
            // ESC to cancel building placement
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (_castleManager.IsInBuildingMode)
                {
                    _castleManager.CancelBuildingPlacement();
                }
            }
            
            // Arrow keys to move placement preview in building mode
            if (_castleManager.IsInBuildingMode)
            {
                var moveDirection = Vector2Int.zero;
                
                if (keyboard.upArrowKey.wasPressedThisFrame)
                    moveDirection.y = 1;
                else if (keyboard.downArrowKey.wasPressedThisFrame)
                    moveDirection.y = -1;
                else if (keyboard.leftArrowKey.wasPressedThisFrame)
                    moveDirection.x = -1;
                else if (keyboard.rightArrowKey.wasPressedThisFrame)
                    moveDirection.x = 1;
                
                if (moveDirection != Vector2Int.zero)
                {
                    var newPosition = _castleManager.CurrentPreviewPosition + moveDirection;
                    
                    // Clamp to grid bounds
                    var gridSize = _castleManager.CastleGridSize;
                    newPosition.x = Mathf.Clamp(newPosition.x, 0, gridSize.x - 1);
                    newPosition.y = Mathf.Clamp(newPosition.y, 0, gridSize.y - 1);
                    
                    _castleManager.MovePlacementPreviewTo(newPosition);
                    _currentGridPosition = newPosition; // Update our current position tracker
                }
                
                // Enter or Space to place building
                if (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)
                {
                    _castleManager.TryPlaceBuilding(_castleManager.CurrentPreviewPosition);
                }
            }
            
            // Number keys for quick building selection (if implemented)
            for (var i = 1; i <= 9; i++)
            {
                var key = (Key)((int)Key.Digit1 + i - 1);
                if (keyboard[key].wasPressedThisFrame)
                {
                    HandleQuickBuildingSelection(i);
                }
            }
        }
        
        #endregion
        
        #region Visual Feedback
        
        private void UpdateVisualFeedback()
        {
            if (_castleManager == null)
                return;
                
            if (_castleManager.IsInBuildingMode)
            {
                UpdatePlacementIndicator();
                ShowGridVisualization(true);
            }
            else
            {
                ShowGridVisualization(false);
                HidePlacementIndicator();
            }
        }
        
        private void UpdatePlacementIndicator()
        {
            // The placement preview is now handled directly by CastleManager
            // This method can be used for additional visual indicators if needed
            
            if (_placementIndicator != null)
            {
                var worldPosition = _castleManager.GridToWorldPosition(_currentGridPosition);
                _placementIndicator.transform.position = worldPosition;
                _placementIndicator.SetActive(true);
            }
        }
        
        private void ShowGridVisualization(bool show)
        {
            if (_gridVisualization != null)
            {
                _gridVisualization.SetActive(show);
            }
        }
        
        private void HidePlacementIndicator()
        {
            if (_placementIndicator != null)
            {
                _placementIndicator.SetActive(false);
            }
        }
        
        #endregion
        
        #region Utility Methods
        
        /// <summary>
        /// Check if touch input is over UI elements (mobile-friendly)
        /// </summary>
        private bool IsTouchOverUI()
        {
            if (EventSystem.current == null)
                return false;
                
            // For touch input, check if any finger is over UI
            if (Touchscreen.current != null && Touchscreen.current.touches.Count > 0)
            {
                var primaryTouch = Touchscreen.current.primaryTouch;
                if (primaryTouch.isInProgress)
                {
                    // For mobile touch input, use -1 for primary touch or no parameter
                    // The New Input System's touchId is different from legacy Unity finger IDs
                    // so we use the default touch detection for mobile
                    return EventSystem.current.IsPointerOverGameObject(-1);
                }
            }
            
            // Fallback to mouse-based detection (for editor/mouse input)
            return EventSystem.current.IsPointerOverGameObject();
        }
        
        private Vector3? GetWorldPositionFromScreen(Vector2 screenPosition)
        {
            if (_mainCamera == null)
            {
                Debug.LogError("Main camera is null in GetWorldPositionFromScreen!");
                return null;
            }
            
            // For 2D games, we can use direct screen-to-world conversion
            var worldPosition = _mainCamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, _mainCamera.nearClipPlane));
            
            // For 2D, we typically want Z=0 or the camera's Z position
            worldPosition.z = 0f;
            
            Debug.Log($"[Input] Screen {screenPosition} -> World {worldPosition} (Camera: {_mainCamera.name})");
            
            return worldPosition;
        }
        
        private void HandleQuickBuildingSelection(int buildingIndex)
        {
            // This would allow quick selection of buildings via number keys
            // Implementation depends on your UI system and available buildings
            Debug.Log($"Quick building selection: {buildingIndex}");
        }
        
        #endregion
        
        #region Mobile Diagnostics
        
        /// <summary>
        /// Comprehensive diagnostic for mobile building input issues
        /// Call this method to debug touch input problems
        /// </summary>
        [ContextMenu("Run Mobile Building Diagnostic")]
        public void RunMobileBuildingDiagnostic()
        {
            Debug.Log("=== MOBILE BUILDING INPUT DIAGNOSTIC ===");
            
            // Check input devices
            var touchscreen = Touchscreen.current;
            var mouse = Mouse.current;
            
            Debug.Log($"Platform: {Application.platform}");
            Debug.Log($"Is mobile platform: {Application.isMobilePlatform}");
            Debug.Log($"Touchscreen available: {touchscreen != null}");
            Debug.Log($"Mouse available: {mouse != null}");
            
            if (touchscreen != null)
            {
                Debug.Log($"Touch count: {touchscreen.touches.Count}");
                Debug.Log($"Primary touch available: {touchscreen.primaryTouch != null}");
                if (touchscreen.primaryTouch != null)
                {
                    Debug.Log($"Primary touch in progress: {touchscreen.primaryTouch.isInProgress}");
                    Debug.Log($"Primary touch position: {touchscreen.primaryTouch.position.ReadValue()}");
                }
            }
            
            // Check EventSystem
            if (EventSystem.current != null)
            {
                Debug.Log($"EventSystem found: ✅ ({EventSystem.current.name})");
                Debug.Log($"Touch over UI result: {IsTouchOverUI()}");
            }
            else
            {
                Debug.LogError("❌ No EventSystem found! This will cause UI detection issues.");
            }
            
            // Check CastleManager
            if (_castleManager != null)
            {
                Debug.Log($"CastleManager found: ✅");
                Debug.Log($"Building mode: {_castleManager.IsInBuildingMode}");
                Debug.Log($"Grid size: {_castleManager.CastleGridSize}");
                Debug.Log($"Current preview position: {_castleManager.CurrentPreviewPosition}");
            }
            else
            {
                Debug.LogError("❌ CastleManager not found!");
            }
            
            // Check Camera
            if (_mainCamera != null)
            {
                Debug.Log($"Main camera found: ✅ ({_mainCamera.name})");
                Debug.Log($"Camera position: {_mainCamera.transform.position}");
                Debug.Log($"Camera orthographic: {_mainCamera.orthographic}");
                Debug.Log($"Camera orthographic size: {_mainCamera.orthographicSize}");
            }
            else
            {
                Debug.LogError("❌ Main camera not found!");
            }
            
            Debug.Log("=== END DIAGNOSTIC ===");
        }
        
        /// <summary>
        /// Test touch to world position conversion
        /// </summary>
        [ContextMenu("Test Touch Position Conversion")]
        public void TestTouchPositionConversion()
        {
            if (Touchscreen.current == null)
            {
                Debug.Log("No touchscreen available for testing");
                return;
            }
            
            if (Touchscreen.current.touches.Count == 0)
            {
                Debug.Log("No active touches for testing");
                return;
            }
            
            var primaryTouch = Touchscreen.current.primaryTouch;
            var touchPosition = primaryTouch.position.ReadValue();
            var worldPosition = GetWorldPositionFromScreen(touchPosition);
            
            if (worldPosition.HasValue)
            {
                var gridPosition = _castleManager?.WorldToGridPosition(worldPosition.Value) ?? Vector2Int.zero;
                Debug.Log($"✅ Touch conversion test successful:");
                Debug.Log($"   Touch: {touchPosition}");
                Debug.Log($"   World: {worldPosition.Value}");
                Debug.Log($"   Grid: {gridPosition}");
            }
            else
            {
                Debug.LogError("❌ Touch conversion test failed!");
            }
        }
        
        #endregion
        
        #region Event Handlers
        
        private void OnGameStateChanged(GameStateChangedEvent eventData)
        {
            // Update input handling based on game state
            enabled = eventData.NewState == GameState.Building || eventData.NewState == GameState.Playing;
        }
        
        #endregion
        
        #region Debug
        
        private void OnDrawGizmos()
        {
            if (_castleManager == null)
                return;
                
            // Draw 2D grid (X,Y axes)
            Gizmos.color = Color.white * 0.3f;
            var gridSize = _castleManager.CastleGridSize;
            var cellSize = _castleManager.CellSize;
            
            // Draw vertical lines (X axis)
            for (var x = 0; x <= gridSize.x; x++)
            {
                var start = new Vector3(x * cellSize, 0, 0);
                var end = new Vector3(x * cellSize, gridSize.y * cellSize, 0);
                Gizmos.DrawLine(start, end);
            }
            
            // Draw horizontal lines (Y axis)
            for (var y = 0; y <= gridSize.y; y++)
            {
                var start = new Vector3(0, y * cellSize, 0);
                var end = new Vector3(gridSize.x * cellSize, y * cellSize, 0);
                Gizmos.DrawLine(start, end);
            }
            
            // Highlight current grid position
            if (_castleManager.IsInBuildingMode)
            {
                Gizmos.color = Color.yellow;
                var cellCenter = _castleManager.GridToWorldPosition(_currentGridPosition);
                cellCenter += new Vector3(cellSize * 0.5f, cellSize * 0.5f, 0.1f);
                Gizmos.DrawWireCube(cellCenter, new Vector3(cellSize, cellSize, 0.1f));
            }
        }
        
        #endregion
        
        #region Debug Helpers
        
        /// <summary>
        /// Debug method to check for null variables in BuildingInputHandler
        /// </summary>
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        public void DebugCheckNullVariables()
        {
            Debug.Log("=== BuildingInputHandler Debug Check ===");
            Debug.Log($"mainCamera: {(_mainCamera == null ? "NULL" : "OK")}");
            Debug.Log($"castleManager: {(_castleManager == null ? "NULL" : "OK")}");
            Debug.Log($"gridVisualization: {(_gridVisualization == null ? "NULL" : "OK")}");
            Debug.Log($"placementIndicator: {(_placementIndicator == null ? "NULL" : "OK")}");
            Debug.Log($"currentGridPosition: {_currentGridPosition}");
            
            if (_mainCamera == null)
            {
                Debug.LogError("Main camera is null - input won't work properly");
            }
            
            if (_castleManager == null)
            {
                Debug.LogError("CastleManager.Instance is null - input won't work");
            }
        }
        
        #endregion
    }
} 