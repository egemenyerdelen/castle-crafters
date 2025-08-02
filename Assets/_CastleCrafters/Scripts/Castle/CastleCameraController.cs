using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using _CastleCrafters.Scripts.Core.Managers;

namespace _CastleCrafters.Scripts.Castle
{
    /// <summary>
    /// Handles camera panning with mouse and touch input for the castle building scene
    /// Provides boundary restrictions to keep the camera within the building area
    /// </summary>
    public class CastleCameraController : MonoBehaviour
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
        [SerializeField] private int mouseButtonForPan = 1; // Right mouse button (0=left, 1=right, 2=middle)
        [SerializeField] private float minSwipeDistance = 0.1f;
        [SerializeField] private bool allowLeftClickPanWhenNotBuilding = true;
        
        // Components
        private Camera _camera;
        private CastleManager _castleManager;
        private BuildingInputHandler _inputHandler;
        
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
        
        // Pinch zoom state
        private float _initialPinchDistance = 0f;
        
        #region Unity Lifecycle
        
        private void Awake()
        {
            _camera = GetComponent<Camera>();
            if (_camera == null)
                _camera = Camera.main;
                
            if (_camera == null)
            {
                Debug.LogError("CastleCameraController: No camera found!");
                enabled = false;
                return;
            }
        }
        
        private void Start()
        {
            _castleManager = CastleManager.Instance;
            _inputHandler = FindFirstObjectByType<BuildingInputHandler>();
            
            // Initialize target values
            _targetPosition = transform.position;
            _targetZoom = _camera.orthographicSize;
            
            // Calculate camera boundaries
            CalculateCameraBounds();
            
            // Clamp initial position to bounds
            ClampCameraPosition();
        }
        
        private void Update()
        {
            HandleInput();
            UpdateCameraMovement();
            UpdateCameraZoom();
        }
        
        #endregion
        
        #region UI Detection
        
        /// <summary>
        /// Check if the pointer is over a UI element (mouse position)
        /// </summary>
        private bool IsPointerOverUI()
        {
            if (EventSystem.current == null)
                return false;
                
            // Check for mouse
            return EventSystem.current.IsPointerOverGameObject();
        }
        
        /// <summary>
        /// Check if the touch is over a UI element (touch with specific ID)
        /// </summary>
        private bool IsTouchOverUI(int touchId)
        {
            if (EventSystem.current == null)
                return false;
                
            // Check for touch with specific ID
            return EventSystem.current.IsPointerOverGameObject(touchId);
        }
        
        #endregion
        
        #region Input Handling
        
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
                    
                    // Improved touch sensitivity - use a lower threshold for better responsiveness
                    float touchSensitivity = 0.5f;
                    
                    // Convert screen space delta to world space with improved calculation
                    var worldDelta = GetWorldTouchDelta(deltaPosition);
                    
                    // Apply inversion if needed
                    if (invertPanDirection)
                        worldDelta = -worldDelta;
                    
                    // Use lower minimum swipe distance for better touch responsiveness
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
            
            // Handle multi-touch pinch to zoom
            HandleTouchZoom();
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
        
        /// <summary>
        /// Handle multi-touch pinch to zoom
        /// </summary>
        private void HandleTouchZoom()
        {
            if (!enableZoom || Touchscreen.current == null)
                return;
                
            var touches = Touchscreen.current.touches;
            if (touches.Count >= 2)
            {
                var touch1 = touches[0];
                var touch2 = touches[1];
                
                if (touch1.isInProgress && touch2.isInProgress)
                {
                    // Calculate current distance between touches
                    Vector2 touch1Pos = touch1.position.ReadValue();
                    Vector2 touch2Pos = touch2.position.ReadValue();
                    float currentDistance = Vector2.Distance(touch1Pos, touch2Pos);
                    
                    // Store initial distance when both touches start
                    if (touch1.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Began ||
                        touch2.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Began)
                    {
                        _initialPinchDistance = currentDistance;
                    }
                    
                    // Calculate zoom based on pinch gesture
                    if (_initialPinchDistance > 0)
                    {
                        float deltaDistance = currentDistance - _initialPinchDistance;
                        float zoomInput = deltaDistance * zoomSpeed * 0.001f; // Adjust multiplier for sensitivity
                        
                        if (Mathf.Abs(zoomInput) > 0.01f)
                        {
                            _targetZoom = Mathf.Clamp(_targetZoom - zoomInput, minZoom, maxZoom);
                            _initialPinchDistance = currentDistance; // Update for next frame
                        }
                    }
                }
            }
            else
            {
                // Reset pinch distance when not pinching
                _initialPinchDistance = 0f;
            }
        }
        
        private void HandleZoomInput()
        {
            float zoomInput = 0f;
            
            // Mouse wheel zoom
            if (Mouse.current != null && Mouse.current.scroll.ReadValue().magnitude > 0)
            {
                zoomInput = -Mouse.current.scroll.ReadValue().y * zoomSpeed * 0.1f;
            }
            
            // Touch pinch zoom (simplified - you might want to enhance this)
            // For now, we'll skip complex pinch gesture handling as it requires more advanced touch processing
            
            if (Mathf.Abs(zoomInput) > 0.01f)
            {
                _targetZoom = Mathf.Clamp(_targetZoom + zoomInput, minZoom, maxZoom);
            }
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
        /// Focus the camera on a specific world position
        /// </summary>
        public void FocusOnPosition(Vector3 worldPosition, float transitionTime = 1f)
        {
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
            if (_castleManager == null) return;
            
            var worldPosition = _castleManager.GridToWorldPosition(gridPosition);
            FocusOnPosition(worldPosition, transitionTime);
        }
        
        /// <summary>
        /// Reset camera to center of the castle
        /// </summary>
        public void ResetToCenter()
        {
            if (_castleManager == null) return;
            
            var gridSize = _castleManager.CastleGridSize;
            var centerGridPos = new Vector2Int(gridSize.x / 2, gridSize.y / 2);
            FocusOnGridPosition(centerGridPos);
        }
        
        /// <summary>
        /// Set zoom level
        /// </summary>
        public void SetZoom(float zoom, bool immediate = false)
        {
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
        
        #region Gizmos
        
        private void OnDrawGizmos()
        {
            if (!showBoundariesInGizmos || !_boundsCalculated)
                return;
                
            // Draw camera bounds
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(_cameraBounds.center, _cameraBounds.size);
            
            // Draw castle area
            if (_castleManager != null)
            {
                var gridSize = _castleManager.CastleGridSize;
                var cellSize = _castleManager.CellSize;
                var worldSize = new Vector3(gridSize.x * cellSize, gridSize.y * cellSize, 0);
                var worldCenter = worldSize / 2f;
                
                Gizmos.color = Color.green;
                Gizmos.DrawWireCube(worldCenter, worldSize);
            }
        }
        
        #endregion
    }
}