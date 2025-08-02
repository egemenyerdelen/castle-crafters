using System.Collections;
using UnityEngine;
using _CastleCrafters.Scripts.Puzzle.Board;
using _CastleCrafters.Scripts.Core.Managers;
using _CastleCrafters.Scripts.Events;
using _CastleCrafters.Scripts.Events.GameEvents;

namespace _CastleCrafters.Scripts.Puzzle.Puzzle_Camera
{
    /// <summary>
    /// Simple, reliable mobile puzzle camera controller that ensures perfect board fitting
    /// Designed to work like Candy Crush - board always fits on screen with proper padding
    /// </summary>
    public class SimpleMobilePuzzleCamera : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Camera puzzleCamera;
        [SerializeField] private PuzzleBoard puzzleBoard;
        
        [Header("Mobile Settings")]
        [SerializeField] private float paddingPercentage = 0.05f; // 5% padding around board (minimal)
        [SerializeField] private float portraitVerticalOffset = 0.3f; // Offset for UI space in portrait
        [SerializeField] private float landscapeVerticalOffset = 0f; // Offset for UI space in landscape
        
        [Header("Camera Bounds")]
        [SerializeField] private float minCameraSize = 2f;
        [SerializeField] private float maxCameraSize = 8f; // Reduced for tighter puzzle view
        
        [Header("Debug")]
        [SerializeField] private bool enableDebugLogs = true;
        
        private void Start()
        {
            // Subscribe to game state changes to reset camera when entering puzzle mode
            if (EventBus.Instance != null)
            {
                EventBus.Instance.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            }
            
            // Better initial setup with proper board checking
            StartCoroutine(InitialCameraSetupWithBoardCheck());
            
            // Add periodic validation to catch any issues
            // StartCoroutine(PeriodicCameraValidation());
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
            // Check for screen size changes (orientation changes)
            if (HasScreenChanged())
            {
                SetupCameraForMobile();
            }
        }
        
        private bool HasScreenChanged()
        {
            // Simple check for screen changes
            return Screen.width != lastScreenWidth || Screen.height != lastScreenHeight;
        }
        
        private int lastScreenWidth = 0;
        private int lastScreenHeight = 0;
        
        public void SetupCameraForMobile()
        {
            // Auto-find missing references
            if (puzzleCamera == null)
                puzzleCamera = GetComponent<Camera>() ?? Camera.main;
            if (puzzleBoard == null)
                puzzleBoard = FindFirstObjectByType<PuzzleBoard>();
                
            if (puzzleCamera == null || puzzleBoard == null)
            {
                Debug.LogError("[SimpleMobilePuzzleCamera] Missing camera or puzzle board references!");
                return;
            }
            
            // Store current screen size
            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;
            
            // Calculate board bounds in world space
            Vector3 boardCenter, boardSize;
            CalculateBoardBounds(out boardCenter, out boardSize);
            
            // Determine screen orientation
            bool isPortrait = Screen.height > Screen.width;
            float screenAspect = (float)Screen.width / (float)Screen.height;
            
            // TIGHT FIT CALCULATION - Minimal padding for close-to-edge placement
            float boardWidth = boardSize.x;
            float boardHeight = boardSize.y;
            
            // Add minimal padding to board dimensions
            float paddedWidth = boardWidth * (1f + paddingPercentage * 2f);
            float paddedHeight = boardHeight * (1f + paddingPercentage * 2f);
            
            // Calculate camera size for tight fit
            float sizeForWidth = paddedWidth / (2f * screenAspect);
            float sizeForHeight = paddedHeight / 2f;
            
            // Use the LARGER size to ensure both dimensions fit
            float targetSize = Mathf.Max(sizeForWidth, sizeForHeight);
            
            // Add only a tiny safety buffer (2%) for edge cases
            targetSize *= 1.02f;
            
            // Clamp to reasonable bounds
            targetSize = Mathf.Clamp(targetSize, minCameraSize, maxCameraSize);
            
            // Position camera to center on board
            float verticalOffset = isPortrait ? portraitVerticalOffset : landscapeVerticalOffset;
            Vector3 targetPosition = new Vector3(
                boardCenter.x, 
                boardCenter.y + verticalOffset, 
                puzzleCamera.transform.position.z
            );
            
            // Apply camera settings
            puzzleCamera.orthographicSize = targetSize;
            puzzleCamera.transform.position = targetPosition;
            puzzleCamera.orthographic = true;
            
            // VERIFY THE BOARD FITS
            bool boardFits = VerifyBoardFitsInCamera(boardCenter, boardSize, targetSize, targetPosition, screenAspect);
            
            if (enableDebugLogs)
            {
                Debug.Log($"[SimpleMobilePuzzleCamera] TIGHT FIT - Screen: {Screen.width}x{Screen.height}, " +
                         $"Board: {boardWidth:F1}x{boardHeight:F1}, " +
                         $"Camera Size: {targetSize:F1}, " +
                         $"Padding: {paddingPercentage*100:F0}%, " +
                         $"Position: {targetPosition}, " +
                         $"Portrait: {isPortrait}, " +
                         $"FITS: {boardFits}");
            }
            
            if (!boardFits)
            {
                Debug.LogWarning("[SimpleMobilePuzzleCamera] Board doesn't fit! Increasing camera size...");
                // Force larger camera size if board doesn't fit
                puzzleCamera.orthographicSize = targetSize * 1.5f;
            }
        }
        
        private void CalculateBoardBounds(out Vector3 center, out Vector3 size)
        {
            if (puzzleBoard.BoardWidth == 0 || puzzleBoard.BoardHeight == 0)
            {
                // Fallback to default 8x8 board
                center = Vector3.zero;
                size = new Vector3(8.8f, 8.8f, 0f); // 8 tiles * 1.1 spacing
                return;
            }
            
            // Get actual board bounds
            Vector3 bottomLeft = puzzleBoard.GridToWorld(Vector2Int.zero);
            Vector3 topRight = puzzleBoard.GridToWorld(new Vector2Int(puzzleBoard.BoardWidth - 1, puzzleBoard.BoardHeight - 1));
            
            // Add half tile size to get full bounds
            float halfTileSize = 0.55f; // Half of 1.1 spacing
            bottomLeft -= new Vector3(halfTileSize, halfTileSize, 0f);
            topRight += new Vector3(halfTileSize, halfTileSize, 0f);
            
            center = (bottomLeft + topRight) * 0.5f;
            size = topRight - bottomLeft;
        }
        
        /// <summary>
        /// Call this method when the puzzle board changes to update camera
        /// </summary>
        public void OnBoardChanged()
        {
            SetupCameraForMobile();
        }
        
        /// <summary>
        /// Handle game state changes to reset camera when entering puzzle mode
        /// </summary>
        private void OnGameStateChanged(GameStateChangedEvent evt)
        {
            if (enableDebugLogs)
                Debug.Log($"[SimpleMobilePuzzleCamera] Game state changed: {evt.PreviousState} -> {evt.NewState}");
            
            // Reset camera when entering puzzle mode from any other state
            if (evt.NewState == GameState.Playing)
            {
                if (enableDebugLogs)
                    Debug.Log("[SimpleMobilePuzzleCamera] Entering puzzle mode - Resetting camera for optimal puzzle view");
                
                // Use proper board-checking reset instead of immediate force reset
                StartCoroutine(SmartCameraReset());
            }
        }
        
        /// <summary>
        /// Smart camera reset that waits for board to be ready (like initial setup)
        /// </summary>
        private System.Collections.IEnumerator SmartCameraReset()
        {
            if (enableDebugLogs)
                Debug.Log("[SimpleMobilePuzzleCamera] Starting smart camera reset...");
            
            // Wait a frame to ensure any state changes are complete
            yield return null;
            
            // Wait until puzzle board is properly initialized
            float timeout = 3f; // 3 second timeout (shorter than initial setup)
            float elapsed = 0f;
            
            while ((puzzleBoard == null || puzzleBoard.BoardWidth == 0 || puzzleBoard.BoardHeight == 0) && elapsed < timeout)
            {
                if (enableDebugLogs && elapsed > 0.5f) // Only log after 0.5 seconds
                    Debug.Log($"[SimpleMobilePuzzleCamera] Smart reset waiting for board... ({elapsed:F1}s)");
                
                yield return new WaitForSeconds(0.1f);
                elapsed += 0.1f;
                
                // Try to find puzzle board if it's null
                if (puzzleBoard == null)
                {
                    puzzleBoard = FindFirstObjectByType<PuzzleBoard>();
                }
            }
            
            if (puzzleBoard == null || puzzleBoard.BoardWidth == 0)
            {
                if (enableDebugLogs)
                    Debug.LogWarning("[SimpleMobilePuzzleCamera] Board not ready after timeout in smart reset, using fallback");
            }
            else
            {
                if (enableDebugLogs)
                    Debug.Log($"[SimpleMobilePuzzleCamera] Board ready for smart reset! Size: {puzzleBoard.BoardWidth}x{puzzleBoard.BoardHeight}");
            }
            
            // Setup camera now that board is ready (or timeout reached)
            SetupCameraForMobile();
            
            if (enableDebugLogs)
                Debug.Log("[SimpleMobilePuzzleCamera] Smart camera reset completed");
        }
        
        /// <summary>
        /// Force reset camera settings for puzzle mode (immediate, no waiting)
        /// Only use this when you're certain the board is ready
        /// </summary>
        private void ForceResetCamera()
        {
            if (puzzleCamera == null || puzzleBoard == null)
                return;
                
            if (enableDebugLogs)
                Debug.Log("[SimpleMobilePuzzleCamera] Force resetting camera for puzzle mode");
            
            // Reset any camera transforms that might have been modified by castle camera
            SetupCameraForMobile();
        }
        
        /// <summary>
        /// Coroutine for proper initial camera setup that waits for board to be ready
        /// </summary>
        private System.Collections.IEnumerator InitialCameraSetupWithBoardCheck()
        {
            if (enableDebugLogs)
                Debug.Log("[SimpleMobilePuzzleCamera] Starting initial camera setup...");
            
            // Wait a frame for all components to initialize
            yield return null;
            
            // Wait until puzzle board is properly initialized
            float timeout = 5f; // 5 second timeout
            float elapsed = 0f;
            
            while ((puzzleBoard == null || puzzleBoard.BoardWidth == 0 || puzzleBoard.BoardHeight == 0) && elapsed < timeout)
            {
                if (enableDebugLogs && elapsed > 1f) // Only log after 1 second to avoid spam
                    Debug.Log($"[SimpleMobilePuzzleCamera] Waiting for board initialization... ({elapsed:F1}s)");
                
                yield return new WaitForSeconds(0.1f);
                elapsed += 0.1f;
                
                // Try to find puzzle board if it's null
                if (puzzleBoard == null)
                {
                    puzzleBoard = FindFirstObjectByType<PuzzleBoard>();
                }
            }
            
            if (puzzleBoard == null || puzzleBoard.BoardWidth == 0)
            {
                if (enableDebugLogs)
                    Debug.LogWarning("[SimpleMobilePuzzleCamera] Board not ready after timeout, using fallback setup");
            }
            else
            {
                if (enableDebugLogs)
                    Debug.Log($"[SimpleMobilePuzzleCamera] Board ready! Size: {puzzleBoard.BoardWidth}x{puzzleBoard.BoardHeight}");
            }
            
            // Setup camera now that board is ready (or timeout reached)
            SetupCameraForMobile();
            
            if (enableDebugLogs)
                Debug.Log("[SimpleMobilePuzzleCamera] Initial camera setup completed");
        }
        
        /// <summary>
        /// Periodic validation to catch any camera positioning issues
        /// </summary>
        private System.Collections.IEnumerator PeriodicCameraValidation()
        {
            yield return new WaitForSeconds(2f); // Wait 2 seconds before starting validation
            
            while (true)
            {
                yield return new WaitForSeconds(1f); // Check every second
                
                // Only validate if we have valid components
                if (puzzleCamera != null && puzzleBoard != null && puzzleBoard.BoardWidth > 0)
                {
                    // Check if camera is positioned way off from where it should be
                    Vector3 boardCenter, boardSize;
                    CalculateBoardBounds(out boardCenter, out boardSize);
                    
                    Vector3 cameraPos = puzzleCamera.transform.position;
                    float distanceFromBoard = Vector3.Distance(new Vector3(cameraPos.x, cameraPos.y, 0), new Vector3(boardCenter.x, boardCenter.y, 0));
                    
                    // If camera is more than 6 units away from board center, something is wrong
                    if (distanceFromBoard > 6f)
                    {
                        if (enableDebugLogs)
                            Debug.LogWarning($"[SimpleMobilePuzzleCamera] Camera too far from board! Distance: {distanceFromBoard:F1}, correcting...");
                        
                        // Force correction
                        SetupCameraForMobile();
                    }
                }
            }
        }
        
        /// <summary>
        /// Verify that the board fits completely within the camera view
        /// </summary>
        private bool VerifyBoardFitsInCamera(Vector3 boardCenter, Vector3 boardSize, float cameraSize, Vector3 cameraPos, float screenAspect)
        {
            // Calculate camera view bounds
            float cameraHeight = cameraSize * 2f;
            float cameraWidth = cameraHeight * screenAspect;
            
            // Camera bounds
            float cameraLeft = cameraPos.x - (cameraWidth * 0.5f);
            float cameraRight = cameraPos.x + (cameraWidth * 0.5f);
            float cameraBottom = cameraPos.y - (cameraHeight * 0.5f);
            float cameraTop = cameraPos.y + (cameraHeight * 0.5f);
            
            // Board bounds
            float boardLeft = boardCenter.x - (boardSize.x * 0.5f);
            float boardRight = boardCenter.x + (boardSize.x * 0.5f);
            float boardBottom = boardCenter.y - (boardSize.y * 0.5f);
            float boardTop = boardCenter.y + (boardSize.y * 0.5f);
            
            // Check if board fits within camera bounds
            bool fitsHorizontally = boardLeft >= cameraLeft && boardRight <= cameraRight;
            bool fitsVertically = boardBottom >= cameraBottom && boardTop <= cameraTop;
            
            if (!fitsHorizontally || !fitsVertically)
            {
                Debug.LogWarning($"[SimpleMobilePuzzleCamera] Board Overflow Detected! " +
                                $"Camera View: [{cameraLeft:F1}, {cameraBottom:F1}] to [{cameraRight:F1}, {cameraTop:F1}] " +
                                $"Board Bounds: [{boardLeft:F1}, {boardBottom:F1}] to [{boardRight:F1}, {boardTop:F1}]");
            }
            
            return fitsHorizontally && fitsVertically;
        }
        
        private void OnDrawGizmosSelected()
        {
            if (puzzleBoard != null && puzzleCamera != null)
            {
                // Draw board bounds
                Vector3 center, size;
                CalculateBoardBounds(out center, out size);
                
                Gizmos.color = Color.green;
                Gizmos.DrawWireCube(center, size);
                
                // Draw camera view bounds
                float cameraHeight = puzzleCamera.orthographicSize * 2f;
                float cameraWidth = cameraHeight * puzzleCamera.aspect;
                
                Vector3 cameraPos = puzzleCamera.transform.position;
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireCube(new Vector3(cameraPos.x, cameraPos.y, 0f), new Vector3(cameraWidth, cameraHeight, 0f));
                
                // Draw safe zone (camera view with padding)
                float safeWidth = cameraWidth * 0.9f; // 90% of camera width
                float safeHeight = cameraHeight * 0.9f; // 90% of camera height
                
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireCube(new Vector3(cameraPos.x, cameraPos.y, 0f), new Vector3(safeWidth, safeHeight, 0f));
                
                // Draw labels
                #if UNITY_EDITOR
                UnityEditor.Handles.Label(center + Vector3.up * 0.5f, "BOARD");
                UnityEditor.Handles.Label(cameraPos + Vector3.up * (cameraHeight * 0.4f), "CAMERA VIEW");
                #endif
            }
        }
    }
} 