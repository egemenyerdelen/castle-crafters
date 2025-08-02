using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using _CastleCrafters.Scripts.Core.Managers;
using _CastleCrafters.Scripts.Events;
using _CastleCrafters.Scripts.Events.GameEvents;

namespace _CastleCrafters.Scripts.Core
{
    /// <summary>
    /// Global camera controller that works across all game areas
    /// Handles panning, zooming, and boundaries for different areas
    /// </summary>
    public class GlobalCameraController : MonoBehaviour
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
        [SerializeField] private bool enableBoundaries = true;
        
        [Header("Input Settings")]
        [SerializeField] private bool requireMouseButton = true;
        [SerializeField] private int mouseButtonForPan = 1; // Right mouse button
        [SerializeField] private float minSwipeDistance = 0.1f;
        [SerializeField] private bool allowLeftClickPanWhenNotBuilding = true;
        
        [Header("Area-Specific Settings")]
        [SerializeField] private LayerMask castleLayerMask = -1;
        [SerializeField] private LayerMask puzzleLayerMask = -1;
        [SerializeField] private LayerMask menuLayerMask = -1;
        
        // Components
        private Camera _camera;
        private GameAreaManager _gameAreaManager;
        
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
        
        // Current area state
        private GameState _currentGameState;
        
        #region Unity Lifecycle
        
        private void Awake()
        {
            _camera = GetComponent<Camera>();
            if (_camera == null)
                _camera = Camera.main;
                
            if (_camera == null)
            {
                Debug.LogError("GlobalCameraController: No camera found!");
                enabled = false;
                return;
            }
        }
        
        private void Start()
        {
            _gameAreaManager = GameAreaManager.Instance;
            
            // Initialize target values
            _targetPosition = transform.position;
            _targetZoom = _camera.orthographicSize;
            
            // Subscribe to game state changes
            if (EventBus.Instance != null)
            {
                EventBus.Instance.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            }
            
            // Set initial state
            _currentGameState = GameState.MainMenu;
            CalculateCameraBounds();
        }
        
        private void OnDestroy()
        {
            if (EventBus.Instance != null)
            {
                EventBus.Instance.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            }
        }
        
        private void Update()
        {
            HandleInput();
            UpdateCameraMovement();
            UpdateCameraZoom();
        }
        
        #endregion
        
        #region Input Handling
        
        private void HandleInput()
        {
            // Only handle input if we're not in a restricted state
            if (ShouldRestrictInput())
                return;
            
            HandleMouseInput();
            HandleTouchInput();
            
            if (enableZoom)
                HandleZoomInput();
        }
        
        private bool ShouldRestrictInput()
        {
            // Check if pointer is over UI
            if (IsPointerOverUI())
                return true;
            
            // Check if any area-specific restrictions apply
            return false;
        }
        
        private bool IsPointerOverUI()
        {
            if (EventSystem.current == null)
                return false;
                
            return EventSystem.current.IsPointerOverGameObject();
        }
        
        private void HandleMouseInput()
        {
            if (Mouse.current == null)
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
                if (allowLeftClickPanWhenNotBuilding && !IsInBuildingMode())
                {
                    shouldPan = shouldPan || Mouse.current.leftButton.isPressed;
                }
            }
            else
            {
                // Free panning mode
                shouldPan = Mouse.current.leftButton.isPressed;
            }
            
            if (shouldPan)
            {
                if (!_isPanning)
                {
                    _isPanning = true;
                    _lastMousePosition = worldMousePosition;
                    _panStartPosition = transform.position;
                }
                else
                {
                    var deltaPosition = worldMousePosition - _lastMousePosition;
                    
                    if (invertPanDirection)
                        deltaPosition = -deltaPosition;
                    
                    PanCamera(-deltaPosition * panSpeed);
                    _lastMousePosition = worldMousePosition;
                }
            }
            else
            {
                _isPanning = false;
            }
        }
        
        private void HandleTouchInput()
        {
            if (Touchscreen.current == null)
                return;
            
            var touches = Touchscreen.current.touches;
            if (touches.Count == 0)
                return;
            
            var primaryTouch = touches[0];
            
            if (primaryTouch.isInProgress)
            {
                if (!_isTouchPanning)
                {
                    _isTouchPanning = true;
                    _lastTouchPosition = primaryTouch.position.ReadValue();
                    _activeTouchId = primaryTouch.touchId.ReadValue();
                }
                else if (_activeTouchId == primaryTouch.touchId.ReadValue())
                {
                    var currentTouchPosition = primaryTouch.position.ReadValue();
                    var deltaPosition = currentTouchPosition - _lastTouchPosition;
                    
                    // Convert screen space delta to world space
                    var worldDelta = _camera.ScreenToWorldPoint(new Vector3(deltaPosition.x, deltaPosition.y, _camera.nearClipPlane)) - 
                                   _camera.ScreenToWorldPoint(Vector3.zero);
                    
                    // Apply inversion if needed
                    if (invertPanDirection)
                        worldDelta = -worldDelta;
                    
                    // Only pan if we've moved enough distance
                    if (worldDelta.magnitude > minSwipeDistance)
                    {
                        PanCamera(-worldDelta * touchPanSpeed);
                    }
                    
                    _lastTouchPosition = currentTouchPosition;
                }
            }
            else if (_isTouchPanning)
            {
                // Touch ended
                _isTouchPanning = false;
                _activeTouchId = -1;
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
            
            if (enableBoundaries)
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
                if (enableBoundaries)
                {
                    CalculateCameraBounds();
                    ClampCameraPosition();
                }
            }
        }
        
        #endregion
        
        #region Boundary Management
        
        private void CalculateCameraBounds()
        {
            if (!enableBoundaries)
            {
                _boundsCalculated = false;
                return;
            }
            
            // Calculate bounds based on current game state
            switch (_currentGameState)
            {
                case GameState.Building:
                    CalculateCastleBounds();
                    break;
                case GameState.Playing:
                    CalculatePuzzleBounds();
                    break;
                case GameState.MainMenu:
                    CalculateMenuBounds();
                    break;
                default:
                    // Default loose bounds
                    CalculateDefaultBounds();
                    break;
            }
        }
        
        private void CalculateCastleBounds()
        {
            // Use castle manager's grid size if available
            var castleManager = FindFirstObjectByType<Castle.CastleManager>();
            if (castleManager != null)
            {
                var gridSize = castleManager.CastleGridSize;
                var cellSize = castleManager.CellSize;
                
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
                
                // Ensure min is not greater than max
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
            else
            {
                CalculateDefaultBounds();
            }
        }
        
        private void CalculatePuzzleBounds()
        {
            // Use puzzle board bounds if available
            var puzzleBoard = FindFirstObjectByType<Puzzle.Board.PuzzleBoard>();
            if (puzzleBoard != null)
            {
                // Calculate bounds based on puzzle board dimensions
                var boardWidth = puzzleBoard.BoardWidth;
                var boardHeight = puzzleBoard.BoardHeight;
                
                // For puzzle, allow looser bounds
                var cameraHeight = _camera.orthographicSize * 2f;
                var cameraWidth = cameraHeight * _camera.aspect;
                
                var minX = -(cameraWidth / 2f) - boundaryPadding;
                var maxX = boardWidth + (cameraWidth / 2f) + boundaryPadding;
                var minY = -(cameraHeight / 2f) - boundaryPadding;
                var maxY = boardHeight + (cameraHeight / 2f) + boundaryPadding;
                
                var boundsCenter = new Vector3((minX + maxX) / 2f, (minY + maxY) / 2f, transform.position.z);
                var boundsSize = new Vector3(maxX - minX, maxY - minY, 0);
                
                _cameraBounds = new Bounds(boundsCenter, boundsSize);
                _boundsCalculated = true;
            }
            else
            {
                CalculateDefaultBounds();
            }
        }
        
        private void CalculateMenuBounds()
        {
            // For menu, use very loose bounds or disable boundaries
            CalculateDefaultBounds();
        }
        
        private void CalculateDefaultBounds()
        {
            // Default loose bounds
            var cameraHeight = _camera.orthographicSize * 2f;
            var cameraWidth = cameraHeight * _camera.aspect;
            
            var boundsSize = new Vector3(cameraWidth * 3f, cameraHeight * 3f, 0);
            _cameraBounds = new Bounds(Vector3.zero, boundsSize);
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
            
            if (enableBoundaries)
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
        /// Set zoom level
        /// </summary>
        public void SetZoom(float zoom, bool immediate = false)
        {
            _targetZoom = Mathf.Clamp(zoom, minZoom, maxZoom);
            
            if (immediate)
            {
                _camera.orthographicSize = _targetZoom;
                
                if (enableBoundaries)
                {
                    CalculateCameraBounds();
                    ClampCameraPosition();
                }
            }
        }
        
        /// <summary>
        /// Enable or disable camera boundaries
        /// </summary>
        public void SetBoundariesEnabled(bool enabled)
        {
            enableBoundaries = enabled;
            if (enabled)
            {
                CalculateCameraBounds();
                ClampCameraPosition();
            }
        }
        
        /// <summary>
        /// Check if currently in building mode (to restrict certain inputs)
        /// </summary>
        private bool IsInBuildingMode()
        {
            var castleManager = FindFirstObjectByType<Castle.CastleManager>();
            return castleManager != null && castleManager.IsInBuildingMode;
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
                t = Mathf.SmoothStep(0f, 1f, t);
                
                transform.position = Vector3.Lerp(startPosition, _targetPosition, t);
                yield return null;
            }
            
            transform.position = _targetPosition;
        }
        
        #endregion
        
        #region Event Handlers
        
        private void OnGameStateChanged(GameStateChangedEvent eventData)
        {
            _currentGameState = eventData.NewState;
            
            // Recalculate bounds when game state changes
            if (enableBoundaries)
            {
                CalculateCameraBounds();
                ClampCameraPosition();
            }
        }
        
        #endregion
        
        #region Gizmos
        
        private void OnDrawGizmos()
        {
            if (!showBoundariesInGizmos || !_boundsCalculated)
                return;
                
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(_cameraBounds.center, _cameraBounds.size);
        }
        
        #endregion
    }
} 