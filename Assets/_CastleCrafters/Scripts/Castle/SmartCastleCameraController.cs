using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using _CastleCrafters.Scripts.Core.Managers;
using _CastleCrafters.Scripts.Events;
using _CastleCrafters.Scripts.Events.GameEvents;

namespace _CastleCrafters.Scripts.Castle
{
    /// <summary>
    /// Smart camera controller that only activates in castle building areas
    /// Automatically enables/disables based on game state to prevent conflicts
    /// </summary>
    public class SmartCastleCameraController : MonoBehaviour
    {
        [Header("Camera Movement Settings")]
        [SerializeField] private float panSpeed = 2f;
        [SerializeField] private float touchPanSpeed = 1.5f;
        [SerializeField] private float smoothTime = 0.1f;
        [SerializeField] private bool invertPanDirection = false;
        
        [Header("Zoom Settings")]
        [SerializeField] private bool enableZoom = true;
        [SerializeField] private float zoomSpeed = 2f;
        [SerializeField] private float minZoom = 3f;
        [SerializeField] private float maxZoom = 15f;
        [SerializeField] private float zoomSmoothTime = 0.1f;
        
        [Header("Boundary Settings")]
        [SerializeField] private float boundaryPadding = 2f;
        [SerializeField] private bool showBoundariesInGizmos = true;
        
        [Header("Input Settings")]
        [SerializeField] private bool requireMouseButton = true;
        [SerializeField] private int mouseButtonForPan = 1; // Right mouse button
        [SerializeField] private float minSwipeDistance = 0.1f;
        [SerializeField] private bool allowLeftClickPanWhenNotBuilding = true;
        
        [Header("Context Control")]
        [SerializeField] private bool onlyActiveInBuildingState = true;
        [SerializeField] private bool debugMode = false;
        
        // Components
        private Camera _camera;
        private CastleManager _castleManager;
        private BuildingInputHandler _inputHandler;
        
        // State management
        private bool _isControllerActive = false;
        private bool _hasCastleDependencies = false;
        
        // Pan state
        private Vector3 _targetPosition;
        private Vector3 _panVelocity;
        private bool _isPanning = false;
        private Vector3 _lastMousePosition;
        private Vector3 _panStartPosition;
        
        // Zoom state
        private float _targetZoom;
        private float _zoomVelocity;
        
        // Touch input state
        private bool _isTouchPanning = false;
        private Vector2 _lastTouchPosition;
        private int _activeTouchId = -1;
        
        // Boundaries
        private Bounds _cameraBounds;
        private bool _boundsCalculated = false;
        
        #region Unity Lifecycle
        
        private void Awake()
        {
            _camera = GetComponent<Camera>();
            if (_camera == null)
                _camera = Camera.main;
                
            if (_camera == null)
            {
                Debug.LogError("[SmartCastleCameraController] No camera found!");
                enabled = false;
                return;
            }
            
            // Initialize but don't activate yet
            _targetPosition = transform.position;
            _targetZoom = _camera.orthographicSize;
            
            if (debugMode)
                Debug.Log("[SmartCastleCameraController] Initialized, waiting for proper game state...");
        }
        
        private void Start()
        {
            // Subscribe to game state changes
            if (EventBus.Instance != null)
            {
                EventBus.Instance.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            }
            
            // Try to find dependencies (they might not exist yet)
            TryFindDependencies();
            
            // Check current game state
            CheckGameStateAndActivate();
        }
        
        private void OnDestroy()
        {
            // Unsubscribe from events
            if (EventBus.Instance != null)
            {
                EventBus.Instance.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            }
        }
        
        private void Update()
        {
            // Only process input if controller is active
            if (!_isControllerActive)
                return;
                
            HandleInput();
            UpdateCameraMovement();
            UpdateCameraZoom();
        }
        
        #endregion
        
        #region Context Management
        
        /// <summary>
        /// Try to find castle-specific dependencies
        /// </summary>
        private void TryFindDependencies()
        {
            try
            {
                _castleManager = CastleManager.Instance;
                _inputHandler = FindFirstObjectByType<BuildingInputHandler>();
                
                _hasCastleDependencies = (_castleManager != null);
                
                if (debugMode)
                {
                    Debug.Log($"[SmartCastleCameraController] Dependencies found: Castle={_castleManager != null}, Input={_inputHandler != null}");
                }
            }
            catch (System.Exception e)
            {
                if (debugMode)
                    Debug.LogWarning($"[SmartCastleCameraController] Failed to find dependencies: {e.Message}");
                _hasCastleDependencies = false;
            }
        }
        
        /// <summary>
        /// Check current game state and activate/deactivate accordingly
        /// </summary>
        private void CheckGameStateAndActivate()
        {
            if (!onlyActiveInBuildingState)
            {
                // Always active mode
                ActivateController();
                return;
            }
            
            // Get current game state
            GameState currentState = GameState.Loading;
            if (GameManager.Instance != null)
            {
                currentState = GameManager.Instance.CurrentState;
            }
            
            // Only activate in Building state
            if (currentState == GameState.Building)
            {
                ActivateController();
            }
            else
            {
                DeactivateController();
            }
        }
        
        /// <summary>
        /// Activate the camera controller
        /// </summary>
        private void ActivateController()
        {
            if (_isControllerActive)
                return;
                
            // Try to find dependencies again (they might be available now)
            TryFindDependencies();
            
            if (!_hasCastleDependencies)
            {
                if (debugMode)
                    Debug.LogWarning("[SmartCastleCameraController] Cannot activate: Castle dependencies not found!");
                return;
            }
            
            _isControllerActive = true;
            
            // PRESERVE current camera orthographic size (don't change it!)
            _targetZoom = _camera.orthographicSize;
            
            // Initialize camera boundaries
            CalculateCameraBounds();
            ClampCameraPosition();
            
            if (debugMode)
                Debug.Log($"[SmartCastleCameraController] Controller ACTIVATED - Preserving ortho size: {_camera.orthographicSize:F1}");
        }
        
        /// <summary>
        /// Deactivate the camera controller
        /// </summary>
        private void DeactivateController()
        {
            if (!_isControllerActive)
                return;
                
            _isControllerActive = false;
            
            // Stop any ongoing panning
            _isPanning = false;
            _isTouchPanning = false;
            
            if (debugMode)
                Debug.Log("[SmartCastleCameraController] Controller DEACTIVATED - Castle camera controls disabled");
        }
        
        #endregion
        
        #region Event Handlers
        
        private void OnGameStateChanged(GameStateChangedEvent evt)
        {
            if (debugMode)
                Debug.Log($"[SmartCastleCameraController] Game state changed: {evt.PreviousState} -> {evt.NewState}");
            
            if (!onlyActiveInBuildingState)
                return;
                
            // Activate only in Building state
            if (evt.NewState == GameState.Building)
            {
                ActivateController();
            }
            else
            {
                DeactivateController();
            }
        }
        
        #endregion
        
        #region Input Handling (Same as original, but only when active)
        
        private void HandleInput()
        {
            // Handle mouse input
            if (Mouse.current != null)
            {
                HandleMouseInput();
            }
            
            // Handle touch input
            if (Touchscreen.current != null)
            {
                HandleTouchInput();
            }
            
            // Handle zoom input
            if (enableZoom)
            {
                HandleZoomInput();
            }
        }
        
        private void HandleMouseInput()
        {
            if (Mouse.current == null)
                return;
            
            // Don't handle mouse input if pointer is over UI
            if (IsPointerOverUI())
                return;
                
            var mousePosition = Mouse.current.position.ReadValue();
            var worldMousePosition = _camera.ScreenToWorldPoint(new Vector3(mousePosition.x, mousePosition.y, _camera.nearClipPlane));
            
            // Check if we should start panning
            bool shouldPan = false;
            
            if (requireMouseButton)
            {
                // Use specific mouse button for panning
                switch (mouseButtonForPan)
                {
                    case 0: // Left mouse button
                        shouldPan = Mouse.current.leftButton.isPressed;
                        break;
                    case 1: // Right mouse button
                        shouldPan = Mouse.current.rightButton.isPressed;
                        break;
                    case 2: // Middle mouse button
                        shouldPan = Mouse.current.middleButton.isPressed;
                        break;
                }
                
                // Also allow left click panning when not in building mode
                if (allowLeftClickPanWhenNotBuilding && _inputHandler != null && !_inputHandler.IsBuildingModeActive)
                {
                    shouldPan = shouldPan || Mouse.current.leftButton.isPressed;
                }
            }
            else
            {
                // Free panning mode - any mouse movement
                shouldPan = Mouse.current.leftButton.isPressed;
            }
            
            // Don't pan if input handler is preventing it
            if (_inputHandler != null && _inputHandler.ShouldPreventCameraPanning)
            {
                shouldPan = false;
            }
            
            if (shouldPan && !_isTouchPanning)
            {
                if (!_isPanning)
                {
                    // Start panning
                    _isPanning = true;
                    _panStartPosition = worldMousePosition;
                    _lastMousePosition = worldMousePosition;
                }
                else
                {
                    // Continue panning
                    var deltaPosition = worldMousePosition - _lastMousePosition;
                    
                    // Apply inversion if needed
                    if (invertPanDirection)
                        deltaPosition = -deltaPosition;
                    
                    // Only pan if we've moved enough distance
                    if (deltaPosition.magnitude > minSwipeDistance)
                    {
                        PanCamera(-deltaPosition * panSpeed);
                    }
                    
                    _lastMousePosition = worldMousePosition;
                }
            }
            else
            {
                // Stop panning
                if (_isPanning)
                {
                    _isPanning = false;
                }
            }
        }
        
        private void HandleTouchInput()
        {
            if (Touchscreen.current == null)
                return;
                
            // Handle single finger panning using primary touch
            var primaryTouch = Touchscreen.current.primaryTouch;
            
            if (primaryTouch.press.isPressed)
            {
                var touchPhase = primaryTouch.phase.ReadValue();
                var touchId = primaryTouch.touchId.ReadValue();
                
                if (touchPhase == UnityEngine.InputSystem.TouchPhase.Began)
                {
                    // Don't start touch panning if touch is over UI
                    if (IsTouchOverUI(touchId))
                        return;
                        
                    _isTouchPanning = true;
                    _activeTouchId = touchId;
                    _lastTouchPosition = primaryTouch.position.ReadValue();
                    _panStartPosition = GetWorldTouchPosition(primaryTouch.position.ReadValue());
                }
                else if (touchPhase == UnityEngine.InputSystem.TouchPhase.Moved && 
                         _isTouchPanning && touchId == _activeTouchId)
                {
                    var currentTouchPosition = primaryTouch.position.ReadValue();
                    var deltaPosition = currentTouchPosition - _lastTouchPosition;
                    
                    // Improved touch sensitivity
                    float touchSensitivity = 0.5f;
                    
                    // Convert screen space delta to world space with improved calculation
                    var worldDelta = GetWorldTouchDelta(deltaPosition);
                    
                    // Apply inversion if needed
                    if (invertPanDirection)
                        worldDelta = -worldDelta;
                    
                    // Use adaptive minimum swipe distance for better touch responsiveness
                    float adaptiveMinSwipeDistance = minSwipeDistance * touchSensitivity;
                    
                    // Only pan if we've moved enough distance
                    if (worldDelta.magnitude > adaptiveMinSwipeDistance)
                    {
                        PanCamera(-worldDelta * touchPanSpeed);
                    }
                    
                    _lastTouchPosition = currentTouchPosition;
                }
                else if (touchPhase == UnityEngine.InputSystem.TouchPhase.Ended ||
                         touchPhase == UnityEngine.InputSystem.TouchPhase.Canceled)
                {
                    // Touch ended or canceled
                    _isTouchPanning = false;
                    _activeTouchId = -1;
                }
            }
            else if (_isTouchPanning)
            {
                // Touch ended
                _isTouchPanning = false;
                _activeTouchId = -1;
            }
        }
        
        /// <summary>
        /// Improved method to get world position from touch screen position
        /// </summary>
        private Vector3 GetWorldTouchPosition(Vector2 screenPosition)
        {
            Vector3 worldPosition = _camera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, _camera.nearClipPlane));
            worldPosition.z = 0f; // Ensure Z is 0 for 2D
            return worldPosition;
        }
        
        /// <summary>
        /// Improved method to convert screen space delta to world space delta
        /// </summary>
        private Vector3 GetWorldTouchDelta(Vector2 screenDelta)
        {
            // Convert screen space delta to world space more accurately
            Vector3 worldDelta = _camera.ScreenToWorldPoint(new Vector3(screenDelta.x, screenDelta.y, _camera.nearClipPlane)) - 
                               _camera.ScreenToWorldPoint(Vector3.zero);
            worldDelta.z = 0f; // Ensure Z is 0 for 2D
            return worldDelta;
        }
        
        private void HandleZoomInput()
        {
            float zoomInput = 0f;
            
            // Mouse wheel zoom
            if (Mouse.current != null && Mouse.current.scroll.ReadValue().magnitude > 0)
            {
                zoomInput = -Mouse.current.scroll.ReadValue().y * zoomSpeed * 0.1f;
            }
            
            if (Mathf.Abs(zoomInput) > 0.01f)
            {
                _targetZoom = Mathf.Clamp(_targetZoom + zoomInput, minZoom, maxZoom);
            }
        }
        
        #endregion
        
        #region UI Detection
        
        private bool IsPointerOverUI()
        {
            if (EventSystem.current == null)
                return false;
                
            return EventSystem.current.IsPointerOverGameObject();
        }
        
        private bool IsTouchOverUI(int touchId)
        {
            if (EventSystem.current == null)
                return false;
                
            return EventSystem.current.IsPointerOverGameObject(touchId);
        }
        
        #endregion
        
        #region Camera Movement
        
        private void PanCamera(Vector3 deltaPosition)
        {
            _targetPosition += deltaPosition;
            ClampCameraPosition();
        }
        
        private void UpdateCameraMovement()
        {
            if (Vector3.Distance(transform.position, _targetPosition) > 0.01f)
            {
                transform.position = Vector3.SmoothDamp(transform.position, _targetPosition, ref _panVelocity, smoothTime);
            }
        }
        
        private void UpdateCameraZoom()
        {
            if (Mathf.Abs(_camera.orthographicSize - _targetZoom) > 0.01f)
            {
                _camera.orthographicSize = Mathf.SmoothDamp(_camera.orthographicSize, _targetZoom, ref _zoomVelocity, zoomSmoothTime);
                
                // Recalculate bounds when zoom changes
                CalculateCameraBounds();
                ClampCameraPosition();
            }
        }
        
        #endregion
        
        #region Boundary Management
        
        private void CalculateCameraBounds()
        {
            if (_castleManager == null)
            {
                _boundsCalculated = false;
                return;
            }
            
            try
            {
                // Get castle grid dimensions
                var gridSize = _castleManager.CastleGridSize;
                var cellSize = _castleManager.CellSize;
                
                // Calculate world bounds of the castle area
                var worldWidth = gridSize.x * cellSize;
                var worldHeight = gridSize.y * cellSize;
                
                // Calculate camera view bounds at current zoom
                var cameraHeight = _camera.orthographicSize * 2f;
                var cameraWidth = cameraHeight * _camera.aspect;
                
                // Calculate the bounds where the camera center can be positioned
                var minX = (cameraWidth / 2f) - boundaryPadding;
                var maxX = worldWidth - (cameraWidth / 2f) + boundaryPadding;
                var minY = (cameraHeight / 2f) - boundaryPadding;
                var maxY = worldHeight - (cameraHeight / 2f) + boundaryPadding;
                
                // Ensure min is not greater than max (for very zoomed out cases)
                if (minX > maxX)
                {
                    var center = (minX + maxX) / 2f;
                    minX = maxX = center;
                }
                if (minY > maxY)
                {
                    var center = (minY + maxY) / 2f;
                    minY = maxY = center;
                }
                
                var boundsCenter = new Vector3((minX + maxX) / 2f, (minY + maxY) / 2f, transform.position.z);
                var boundsSize = new Vector3(Mathf.Max(0, maxX - minX), Mathf.Max(0, maxY - minY), 0);
                
                _cameraBounds = new Bounds(boundsCenter, boundsSize);
                _boundsCalculated = true;
            }
            catch (System.Exception e)
            {
                if (debugMode)
                    Debug.LogWarning($"[SmartCastleCameraController] Error calculating bounds: {e.Message}");
                _boundsCalculated = false;
            }
        }
        
        private void ClampCameraPosition()
        {
            if (!_boundsCalculated)
                return;
                
            var clampedPosition = _targetPosition;
            
            // Clamp to bounds
            if (_cameraBounds.size.x > 0)
                clampedPosition.x = Mathf.Clamp(clampedPosition.x, _cameraBounds.min.x, _cameraBounds.max.x);
            if (_cameraBounds.size.y > 0)
                clampedPosition.y = Mathf.Clamp(clampedPosition.y, _cameraBounds.min.y, _cameraBounds.max.y);
            
            _targetPosition = clampedPosition;
        }
        
        #endregion
        
        #region Public Methods
        
        /// <summary>
        /// Manually activate or deactivate the controller
        /// </summary>
        public void SetControllerActive(bool active)
        {
            if (active)
            {
                ActivateController();
            }
            else
            {
                DeactivateController();
            }
        }
        
        /// <summary>
        /// Check if the controller is currently active
        /// </summary>
        public bool IsControllerActive => _isControllerActive;
        
        /// <summary>
        /// Focus the camera on a specific world position
        /// </summary>
        public void FocusOnPosition(Vector3 worldPosition, float transitionTime = 1f)
        {
            if (!_isControllerActive)
                return;
                
            _targetPosition = new Vector3(worldPosition.x, worldPosition.y, transform.position.z);
            ClampCameraPosition();
            
            if (transitionTime > 0)
            {
                StartCoroutine(SmoothMoveToTarget(transitionTime));
            }
            else
            {
                transform.position = _targetPosition;
            }
        }
        
        /// <summary>
        /// Focus the camera on a grid position
        /// </summary>
        public void FocusOnGridPosition(Vector2Int gridPosition, float transitionTime = 1f)
        {
            if (!_isControllerActive || _castleManager == null)
                return;
            
            var worldPosition = _castleManager.GridToWorldPosition(gridPosition);
            FocusOnPosition(worldPosition, transitionTime);
        }
        
        /// <summary>
        /// Reset camera to center of the castle
        /// </summary>
        public void ResetToCenter()
        {
            if (!_isControllerActive || _castleManager == null)
                return;
            
            var gridSize = _castleManager.CastleGridSize;
            var centerGridPos = new Vector2Int(gridSize.x / 2, gridSize.y / 2);
            FocusOnGridPosition(centerGridPos);
        }
        
        /// <summary>
        /// Set zoom level
        /// </summary>
        public void SetZoom(float zoom, bool immediate = false)
        {
            if (!_isControllerActive)
                return;
                
            _targetZoom = Mathf.Clamp(zoom, minZoom, maxZoom);
            
            if (immediate)
            {
                _camera.orthographicSize = _targetZoom;
                CalculateCameraBounds();
                ClampCameraPosition();
            }
        }
        
        #endregion
        
        #region Coroutines
        
        private System.Collections.IEnumerator SmoothMoveToTarget(float duration)
        {
            var startPosition = transform.position;
            var elapsed = 0f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = elapsed / duration;
                t = Mathf.SmoothStep(0f, 1f, t); // Smooth curve
                
                transform.position = Vector3.Lerp(startPosition, _targetPosition, t);
                yield return null;
            }
            
            transform.position = _targetPosition;
        }
        
        #endregion
        
        #region Debug Visualization
        
        private void OnDrawGizmos()
        {
            if (!showBoundariesInGizmos || !_boundsCalculated)
                return;
                
            // Draw camera bounds
            Gizmos.color = _isControllerActive ? Color.yellow : Color.gray;
            Gizmos.DrawWireCube(_cameraBounds.center, _cameraBounds.size);
            
            // Draw castle area
            if (_castleManager != null)
            {
                var gridSize = _castleManager.CastleGridSize;
                var cellSize = _castleManager.CellSize;
                var worldSize = new Vector3(gridSize.x * cellSize, gridSize.y * cellSize, 0);
                var worldCenter = worldSize / 2f;
                
                Gizmos.color = _isControllerActive ? Color.green : Color.gray;
                Gizmos.DrawWireCube(worldCenter, worldSize);
            }
            
            // Draw controller status
            #if UNITY_EDITOR
            if (debugMode)
            {
                var statusText = _isControllerActive ? "ACTIVE" : "INACTIVE";
                var statusColor = _isControllerActive ? Color.green : Color.red;
                
                UnityEditor.Handles.color = statusColor;
                UnityEditor.Handles.Label(transform.position + Vector3.up * 2f, $"Castle Camera: {statusText}");
            }
            #endif
        }
        
        #endregion
    }
} 