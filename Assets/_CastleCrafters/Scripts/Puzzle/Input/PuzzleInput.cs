using UnityEngine;
using UnityEngine.InputSystem;
using _CastleCrafters.Scripts.Puzzle.Core;
using _CastleCrafters.Scripts.Puzzle.Board;

namespace _CastleCrafters.Scripts.Puzzle.Input
{
    /// <summary>
    /// Handles player input for the puzzle game using Unity's new Input System
    /// </summary>
    public class PuzzleInput : MonoBehaviour
    {
        [Header("Input Settings")]
        [SerializeField] private float minSwipeDistance = 0.5f;
        [SerializeField] private float maxSwipeTime = 1f;
        [SerializeField] private bool enableKeyboardInput = true;
        [SerializeField] private bool enableDirectSwipe = true;
        [SerializeField] private float swipeThreshold = 0.15f; // Reduced for better mobile responsiveness
        [SerializeField] private float touchSensitivity = 0.8f; // New setting for touch sensitivity
        [SerializeField] private float minTouchMovement = 5f; // Minimum pixels to register as movement
        
        [Header("Visual Feedback")]
        [SerializeField] private bool showSelectedTile = true;
        [SerializeField] private GameObject selectionIndicator;
        
        [Header("Debug")]
        [SerializeField] private bool debugMode = false;
        
        // Input Actions
        private InputAction _primaryTouchAction;
        private InputAction _pointerPositionAction;
        private InputAction _keyboardNavigationAction;
        private InputAction _clearSelectionAction;
        
        // Input state
        private bool _inputEnabled = true;
        private PuzzleTile _selectedTile = null;
        private Vector3 _touchStartPosition;
        private float _touchStartTime;
        private bool _isDragging = false;
        private bool _isPointerDown = false;
        
        // Components
        private PuzzleBoard _puzzleBoard;
        private PuzzleManager _puzzleManager;
        private Camera _mainCamera;
        
        #region Unity Lifecycle
        
        private void Awake()
        {
            _puzzleBoard = FindFirstObjectByType<PuzzleBoard>();
            _puzzleManager = FindFirstObjectByType<PuzzleManager>();
            _mainCamera = UnityEngine.Camera.main;
            
            if (_mainCamera == null)
                _mainCamera = FindFirstObjectByType<UnityEngine.Camera>();
            
            SetupInputActions();
        }
        
        private void OnEnable()
        {
            EnableInputActions();
        }
        
        private void OnDisable()
        {
            DisableInputActions();
        }
        
        private void OnDestroy()
        {
            DisableInputActions();
            DisposeInputActions();
        }
        
        #endregion
        
        #region Input System Setup
        
        private void SetupInputActions()
        {
            // Primary touch/click action (left mouse button, touch)
            _primaryTouchAction = new InputAction(
                name: "PrimaryTouch",
                type: InputActionType.Button,
                binding: "<Mouse>/leftButton"
            );
            _primaryTouchAction.AddBinding("<Touchscreen>/touch*/press");
            
            // Pointer position action (mouse position, touch position)
            _pointerPositionAction = new InputAction(
                name: "PointerPosition", 
                type: InputActionType.Value,
                binding: "<Mouse>/position"
            );
            _pointerPositionAction.AddBinding("<Touchscreen>/touch*/position");
            
            // Keyboard navigation (arrow keys)
            if (enableKeyboardInput)
            {
                _keyboardNavigationAction = new InputAction(
                    name: "KeyboardNavigation",
                    type: InputActionType.Button
                );
                _keyboardNavigationAction.AddBinding("<Keyboard>/upArrow");
                _keyboardNavigationAction.AddBinding("<Keyboard>/downArrow");
                _keyboardNavigationAction.AddBinding("<Keyboard>/leftArrow");
                _keyboardNavigationAction.AddBinding("<Keyboard>/rightArrow");
                
                // Clear selection action (space)
                _clearSelectionAction = new InputAction(
                    name: "ClearSelection",
                    type: InputActionType.Button,
                    binding: "<Keyboard>/space"
                );
            }
            
            // Set up callbacks
            _primaryTouchAction.started += OnTouchStarted;
            _primaryTouchAction.canceled += OnTouchEnded;
            
            if (enableKeyboardInput)
            {
                _keyboardNavigationAction.performed += OnKeyboardNavigation;
                _clearSelectionAction.performed += OnClearSelection;
            }
        }
        
        private void EnableInputActions()
        {
            _primaryTouchAction?.Enable();
            _pointerPositionAction?.Enable();
            
            if (enableKeyboardInput)
            {
                _keyboardNavigationAction?.Enable();
                _clearSelectionAction?.Enable();
            }
        }
        
        private void DisableInputActions()
        {
            _primaryTouchAction?.Disable();
            _pointerPositionAction?.Disable();
            
            if (enableKeyboardInput)
            {
                _keyboardNavigationAction?.Disable();
                _clearSelectionAction?.Disable();
            }
        }
        
        private void DisposeInputActions()
        {
            _primaryTouchAction?.Dispose();
            _pointerPositionAction?.Dispose();
            _keyboardNavigationAction?.Dispose();
            _clearSelectionAction?.Dispose();
        }
        
        #endregion
        
        #region Input Callbacks
        
        private void OnTouchStarted(InputAction.CallbackContext context)
        {
            if (!_inputEnabled || _puzzleManager == null || !_puzzleManager.IsGameActive)
                return;
            
            StartTouch();
        }
        
        private void OnTouchEnded(InputAction.CallbackContext context)
        {
            if (!_inputEnabled || _puzzleManager == null || !_puzzleManager.IsGameActive)
                return;
            
            EndTouch();
        }
        
        private void OnKeyboardNavigation(InputAction.CallbackContext context)
        {
            if (!_inputEnabled || !enableKeyboardInput || _selectedTile == null)
                return;
            
            string keyPressed = context.control.name;
            HandleKeyboardNavigation(keyPressed);
        }
        
        private void OnClearSelection(InputAction.CallbackContext context)
        {
            if (!_inputEnabled || !enableKeyboardInput)
                return;
            
            ClearSelection();
        }
        
        #endregion
        
        #region Public Interface
        
        /// <summary>
        /// Enable input handling
        /// </summary>
        public void EnableInput()
        {
            _inputEnabled = true;
            
            if (debugMode)
                Debug.Log("[PuzzleInput] Input enabled");
        }
        
        /// <summary>
        /// Disable input handling
        /// </summary>
        public void DisableInput()
        {
            _inputEnabled = false;
            ClearSelection();
            
            if (debugMode)
                Debug.Log("[PuzzleInput] Input disabled");
        }
        
        /// <summary>
        /// Called when a tile is clicked (from PuzzleTile.OnMouseDown)
        /// </summary>
        public void OnTileClicked(PuzzleTile tile)
        {
            if (!_inputEnabled || tile == null)
                return;
            
            if (_selectedTile == null)
            {
                // First selection
                SelectTile(tile);
            }
            else if (_selectedTile == tile)
            {
                // Clicking same tile - deselect
                ClearSelection();
            }
            else
            {
                // Second selection - attempt swap
                AttemptSwap(_selectedTile, tile);
            }
        }
        
        #endregion
        
        #region Private Methods
        
        private void Update()
        {
            // Handle dragging detection (only while pointer is down)
            if (_isPointerDown && !_isDragging)
            {
                UpdateTouch();
            }
        }
        
        private void StartTouch()
        {
            _touchStartPosition = GetWorldPointerPosition();
            _touchStartTime = Time.time;
            _isDragging = false;
            _isPointerDown = true;
            
            if (debugMode)
                Debug.Log($"[PuzzleInput] Touch started at {_touchStartPosition}");
        }
        
        private void UpdateTouch()
        {
            Vector3 currentPosition = GetWorldPointerPosition();
            float distance = Vector3.Distance(_touchStartPosition, currentPosition);
            
            // Improved touch sensitivity calculation
            float adaptiveSwipeThreshold = swipeThreshold * touchSensitivity;
            
            if (distance > adaptiveSwipeThreshold && !_isDragging)
            {
                _isDragging = true;
                
                // Determine swipe direction with improved accuracy
                Vector3 swipeDirection = (currentPosition - _touchStartPosition).normalized;
                
                if (_selectedTile != null)
                {
                    // If tile is selected, swipe from selected tile
                    Vector2Int targetGridPos = GetSwipeTarget(_selectedTile.GridPosition, swipeDirection);
                    
                    PuzzleTile targetTile = _puzzleBoard?.GetTile(targetGridPos);
                    if (targetTile != null)
                    {
                        AttemptSwap(_selectedTile, targetTile);
                        
                        if (debugMode)
                            Debug.Log($"[PuzzleInput] Swipe detected from selected tile: {swipeDirection}");
                    }
                }
                else if (enableDirectSwipe)
                {
                    // No tile selected - try to find tile at swipe start position and perform direct swipe
                    HandleDirectSwipe(_touchStartPosition, swipeDirection);
                }
            }
        }
        
        private void EndTouch()
        {
            _isPointerDown = false;
            
            if (!_isDragging && Time.time - _touchStartTime < maxSwipeTime)
            {
                // This was a tap, not a swipe
                HandleTap();
            }
            
            _isDragging = false;
            
            if (debugMode)
                Debug.Log("[PuzzleInput] Touch ended");
        }
        
        private void HandleTap()
        {
            Vector3 worldPos = GetWorldPointerPosition();
            
            if (_puzzleBoard != null)
            {
                Vector2Int gridPos = _puzzleBoard.WorldToGrid(worldPos);
                PuzzleTile tappedTile = _puzzleBoard.GetTile(gridPos);
                
                if (tappedTile != null)
                {
                    OnTileClicked(tappedTile);
                    
                    if (debugMode)
                        Debug.Log($"[PuzzleInput] Tap detected on tile at {gridPos}");
                }
            }
        }
        
        private void HandleDirectSwipe(Vector3 startPosition, Vector3 swipeDirection)
        {
            if (_puzzleBoard == null)
            {
                if (debugMode)
                    Debug.Log("[PuzzleInput] Cannot handle direct swipe - puzzle board is null");
                return;
            }
                
            // Find the tile at the swipe start position
            Vector2Int startGridPos = _puzzleBoard.WorldToGrid(startPosition);
            PuzzleTile startTile = _puzzleBoard.GetTile(startGridPos);
            
            if (startTile == null)
            {
                if (debugMode)
                    Debug.Log($"[PuzzleInput] No tile found at swipe start position {startGridPos}");
                return;
            }
                
            // Get target position based on swipe direction
            Vector2Int targetGridPos = GetSwipeTarget(startGridPos, swipeDirection);
            PuzzleTile targetTile = _puzzleBoard.GetTile(targetGridPos);
            
            if (targetTile != null)
            {
                if (debugMode)
                    Debug.Log($"[PuzzleInput] Direct swipe from {startGridPos} to {targetGridPos}, direction: {swipeDirection}");
                    
                AttemptSwap(startTile, targetTile);
            }
            else
            {
                if (debugMode)
                    Debug.Log($"[PuzzleInput] No target tile found at position {targetGridPos} for direct swipe");
            }
        }
        
        private Vector3 GetWorldPointerPosition()
        {
            if (_mainCamera == null || _pointerPositionAction == null)
                return Vector3.zero;
            
            Vector2 screenPos = GetScreenPosition();
            Vector3 worldPos = _mainCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -_mainCamera.transform.position.z));
            return worldPos;
        }
        
        /// <summary>
        /// Check if the current input is from a touch device
        /// </summary>
        private bool IsUsingTouch()
        {
            return Touchscreen.current != null && Touchscreen.current.touches.Count > 0;
        }
        
        /// <summary>
        /// Get screen position with improved touch handling
        /// </summary>
        private Vector2 GetScreenPosition()
        {
            if (IsUsingTouch())
            {
                var primaryTouch = Touchscreen.current.primaryTouch;
                if (primaryTouch.press.isPressed)
                {
                    return primaryTouch.position.ReadValue();
                }
            }
            
            return _pointerPositionAction.ReadValue<Vector2>();
        }
        
        private Vector2Int GetSwipeTarget(Vector2Int startPos, Vector3 swipeDirection)
        {
            // Determine which direction was swiped most strongly
            if (Mathf.Abs(swipeDirection.x) > Mathf.Abs(swipeDirection.y))
            {
                // Horizontal swipe
                return startPos + (swipeDirection.x > 0 ? Vector2Int.right : Vector2Int.left);
            }
            else
            {
                // Vertical swipe
                return startPos + (swipeDirection.y > 0 ? Vector2Int.up : Vector2Int.down);
            }
        }
        
        private void HandleKeyboardNavigation(string keyPressed)
        {
            if (_selectedTile == null || _puzzleBoard == null)
                return;
            
            Vector2Int currentPos = _selectedTile.GridPosition;
            Vector2Int newPos = currentPos;
            
            switch (keyPressed)
            {
                case "upArrow":
                    newPos = currentPos + Vector2Int.up;
                    break;
                case "downArrow":
                    newPos = currentPos + Vector2Int.down;
                    break;
                case "leftArrow":
                    newPos = currentPos + Vector2Int.left;
                    break;
                case "rightArrow":
                    newPos = currentPos + Vector2Int.right;
                    break;
            }
            
            if (newPos != currentPos)
            {
                PuzzleTile targetTile = _puzzleBoard.GetTile(newPos);
                if (targetTile != null)
                {
                    AttemptSwap(_selectedTile, targetTile);
                    
                    if (debugMode)
                        Debug.Log($"[PuzzleInput] Keyboard navigation: {keyPressed} -> {newPos}");
                }
            }
        }
        
        private void SelectTile(PuzzleTile tile)
        {
            ClearSelection(); // Clear any previous selection
            
            _selectedTile = tile;
            _selectedTile.SetSelected(true);
            
            ShowSelectionIndicator(tile.transform.position);
            
            if (debugMode)
                Debug.Log($"[PuzzleInput] Selected tile at {tile.GridPosition}");
        }
        
        private void ClearSelection()
        {
            if (_selectedTile != null)
            {
                _selectedTile.SetSelected(false);
                _selectedTile = null;
            }
            
            HideSelectionIndicator();
            
            if (debugMode)
                Debug.Log("[PuzzleInput] Selection cleared");
        }
        
        private void AttemptSwap(PuzzleTile tile1, PuzzleTile tile2)
        {
            if (tile1 == null || tile2 == null)
            {
                if (debugMode)
                    Debug.Log("[PuzzleInput] Cannot attempt swap - one or both tiles are null");
                return;
            }
            
            if (_puzzleManager == null)
            {
                if (debugMode)
                    Debug.Log("[PuzzleInput] Cannot attempt swap - puzzle manager is null");
                return;
            }
            
            bool swapSuccessful = _puzzleManager.MakeMove(tile1.GridPosition, tile2.GridPosition);
            
            if (debugMode)
            {
                string result = swapSuccessful ? "successful" : "failed";
                Debug.Log($"[PuzzleInput] Swap attempt {result}: {tile1.GridPosition} <-> {tile2.GridPosition}");
            }
            
            // Clear selection after swap attempt
            ClearSelection();
        }
        
        private void ShowSelectionIndicator(Vector3 position)
        {
            if (selectionIndicator != null && showSelectedTile)
            {
                selectionIndicator.transform.position = position;
                selectionIndicator.SetActive(true);
            }
        }
        
        private void HideSelectionIndicator()
        {
            if (selectionIndicator != null)
            {
                selectionIndicator.SetActive(false);
            }
        }
        
        #endregion
        
        #region Inspector Utilities
        
        #if UNITY_EDITOR
        [UnityEditor.MenuItem("Castle Crafters/Debug/Test Input System")]
        private static void TestInputSystem()
        {
            var puzzleInput = FindFirstObjectByType<PuzzleInput>();
            if (puzzleInput != null)
            {
                Debug.Log($"[PuzzleInput] Input enabled: {puzzleInput._inputEnabled}");
                Debug.Log($"[PuzzleInput] Selected tile: {(puzzleInput._selectedTile != null ? puzzleInput._selectedTile.GridPosition.ToString() : "None")}");
            }
            else
            {
                Debug.Log("[PuzzleInput] No PuzzleInput found in scene");
            }
        }
        #endif
        
        #endregion
    }
}