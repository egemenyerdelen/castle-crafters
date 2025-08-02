using UnityEngine;
using _CastleCrafters.Scripts.Puzzle.Board;

namespace _CastleCrafters.Scripts.Puzzle.Puzzle_Camera
{
    /// <summary>
    /// Guarantees the puzzle board always fits perfectly within camera view for any resolution
    /// Prevents overflow by calculating exact camera size needed
    /// </summary>
    public class PerfectFitPuzzleCamera : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private PuzzleBoard puzzleBoard;
        
        [Header("Fit Settings")]
        [SerializeField] private float safetyMargin = 0.1f; // 10% extra margin to ensure no overflow
        [SerializeField] private float portraitYOffset = 0.5f; // Slight upward offset for UI in portrait
        [SerializeField] private float landscapeYOffset = 0f; // Centered for landscape
        
        [Header("Camera Limits")]
        [SerializeField] private float minCameraSize = 1f;
        [SerializeField] private float maxCameraSize = 20f;
        
        [Header("Debug")]
        [SerializeField] private bool showDebugInfo = true;
        [SerializeField] private bool showDebugGizmos = true;
        
        // Cache for performance
        private Vector3 lastBoardCenter;
        private Vector3 lastBoardSize;
        private float lastScreenWidth;
        private float lastScreenHeight;
        
        private void Start()
        {
            // Setup camera after a short delay to ensure board is ready
            Invoke(nameof(FitCameraToBoard), 0.2f);
        }
        
        private void Update()
        {
            // Check if screen size changed (orientation change)
            if (Screen.width != lastScreenWidth || Screen.height != lastScreenHeight)
            {
                FitCameraToBoard();
            }
        }
        
        /// <summary>
        /// Main method to fit camera perfectly to board
        /// </summary>
        public void FitCameraToBoard()
        {
            if (targetCamera == null || puzzleBoard == null)
            {
                Debug.LogError("[PerfectFitPuzzleCamera] Missing camera or board reference!");
                return;
            }
            
            // Cache screen dimensions
            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;
            
            // Calculate board dimensions in world space
            Vector3 boardCenter, boardSize;
            CalculateExactBoardBounds(out boardCenter, out boardSize);
            
            // Cache board info
            lastBoardCenter = boardCenter;
            lastBoardSize = boardSize;
            
            // Calculate perfect camera size
            float perfectCameraSize = CalculatePerfectCameraSize(boardSize);
            
            // Calculate camera position
            Vector3 cameraPosition = CalculateCameraPosition(boardCenter);
            
            // Apply camera settings
            targetCamera.orthographicSize = perfectCameraSize;
            targetCamera.transform.position = cameraPosition;
            targetCamera.orthographic = true;
            
            if (showDebugInfo)
            {
                LogFitInfo(boardCenter, boardSize, perfectCameraSize, cameraPosition);
            }
        }
        
        /// <summary>
        /// Calculate exact board bounds including tile spacing
        /// </summary>
        private void CalculateExactBoardBounds(out Vector3 center, out Vector3 size)
        {
            if (puzzleBoard.BoardWidth == 0 || puzzleBoard.BoardHeight == 0)
            {
                // Use safe default for 8x8 board with 1.1 spacing
                center = Vector3.zero;
                size = new Vector3(8.8f, 8.8f, 0f);
                return;
            }
            
            // Get corner positions
            Vector3 bottomLeft = puzzleBoard.GridToWorld(Vector2Int.zero);
            Vector3 topRight = puzzleBoard.GridToWorld(new Vector2Int(puzzleBoard.BoardWidth - 1, puzzleBoard.BoardHeight - 1));
            
            // Account for tile size (assuming 1x1 tiles with spacing)
            float tileSize = 1.0f;
            float halfTile = tileSize * 0.5f;
            
            // Extend bounds to include full tiles
            bottomLeft -= new Vector3(halfTile, halfTile, 0f);
            topRight += new Vector3(halfTile, halfTile, 0f);
            
            // Calculate center and size
            center = (bottomLeft + topRight) * 0.5f;
            size = new Vector3(
                topRight.x - bottomLeft.x,
                topRight.y - bottomLeft.y,
                0f
            );
        }
        
        /// <summary>
        /// Calculate perfect camera size to fit board with safety margin
        /// </summary>
        private float CalculatePerfectCameraSize(Vector3 boardSize)
        {
            // Get screen aspect ratio
            float screenAspect = (float)Screen.width / (float)Screen.height;
            
            // Add safety margin to board size
            float safeWidth = boardSize.x * (1f + safetyMargin);
            float safeHeight = boardSize.y * (1f + safetyMargin);
            
            // Calculate camera size required for width
            float cameraWidthSize = safeWidth / (2f * screenAspect);
            
            // Calculate camera size required for height
            float cameraHeightSize = safeHeight / 2f;
            
            // Use the LARGER size to ensure both dimensions fit
            float requiredSize = Mathf.Max(cameraWidthSize, cameraHeightSize);
            
            // Clamp to limits
            requiredSize = Mathf.Clamp(requiredSize, minCameraSize, maxCameraSize);
            
            return requiredSize;
        }
        
        /// <summary>
        /// Calculate camera position to center board with offset
        /// </summary>
        private Vector3 CalculateCameraPosition(Vector3 boardCenter)
        {
            // Determine if we're in portrait or landscape
            bool isPortrait = Screen.height > Screen.width;
            
            // Apply vertical offset based on orientation
            float yOffset = isPortrait ? portraitYOffset : landscapeYOffset;
            
            // Position camera to center on board with offset
            return new Vector3(
                boardCenter.x,
                boardCenter.y + yOffset,
                targetCamera.transform.position.z // Keep original Z position
            );
        }
        
        /// <summary>
        /// Log debugging information
        /// </summary>
        private void LogFitInfo(Vector3 boardCenter, Vector3 boardSize, float cameraSize, Vector3 cameraPos)
        {
            bool isPortrait = Screen.height > Screen.width;
            float screenAspect = (float)Screen.width / (float)Screen.height;
            
            // Calculate actual camera view size
            float cameraHeight = cameraSize * 2f;
            float cameraWidth = cameraHeight * screenAspect;
            
            Debug.Log($"[PerfectFitPuzzleCamera] SCREEN: {Screen.width}x{Screen.height} ({screenAspect:F2}) " +
                     $"BOARD: {boardSize.x:F1}x{boardSize.y:F1} at {boardCenter} " +
                     $"CAMERA: Size={cameraSize:F1} View={cameraWidth:F1}x{cameraHeight:F1} " +
                     $"POS: {cameraPos} PORTRAIT: {isPortrait}");
        }
        
        /// <summary>
        /// Verify that board fits within camera view
        /// </summary>
        public bool VerifyBoardFitsInCamera()
        {
            if (targetCamera == null || puzzleBoard == null) return false;
            
            // Calculate camera view bounds
            float cameraHeight = targetCamera.orthographicSize * 2f;
            float cameraWidth = cameraHeight * targetCamera.aspect;
            
            Vector3 cameraPos = targetCamera.transform.position;
            float cameraLeft = cameraPos.x - (cameraWidth * 0.5f);
            float cameraRight = cameraPos.x + (cameraWidth * 0.5f);
            float cameraBottom = cameraPos.y - (cameraHeight * 0.5f);
            float cameraTop = cameraPos.y + (cameraHeight * 0.5f);
            
            // Check if board fits within camera bounds
            float boardLeft = lastBoardCenter.x - (lastBoardSize.x * 0.5f);
            float boardRight = lastBoardCenter.x + (lastBoardSize.x * 0.5f);
            float boardBottom = lastBoardCenter.y - (lastBoardSize.y * 0.5f);
            float boardTop = lastBoardCenter.y + (lastBoardSize.y * 0.5f);
            
            bool fitsHorizontally = boardLeft >= cameraLeft && boardRight <= cameraRight;
            bool fitsVertically = boardBottom >= cameraBottom && boardTop <= cameraTop;
            
            if (!fitsHorizontally || !fitsVertically)
            {
                Debug.LogWarning($"[PerfectFitPuzzleCamera] Board doesn't fit! " +
                                $"Camera: [{cameraLeft:F1}, {cameraBottom:F1}] to [{cameraRight:F1}, {cameraTop:F1}] " +
                                $"Board: [{boardLeft:F1}, {boardBottom:F1}] to [{boardRight:F1}, {boardTop:F1}]");
            }
            
            return fitsHorizontally && fitsVertically;
        }
        
        /// <summary>
        /// Call this when board changes to update camera
        /// </summary>
        public void OnBoardChanged()
        {
            FitCameraToBoard();
        }
        
        private void OnDrawGizmos()
        {
            if (!showDebugGizmos || targetCamera == null) return;
            
            // Draw camera view bounds
            float cameraHeight = targetCamera.orthographicSize * 2f;
            float cameraWidth = cameraHeight * targetCamera.aspect;
            
            Vector3 cameraPos = targetCamera.transform.position;
            
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(new Vector3(cameraPos.x, cameraPos.y, 0f), new Vector3(cameraWidth, cameraHeight, 0f));
            
            // Draw board bounds
            if (lastBoardSize != Vector3.zero)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireCube(new Vector3(lastBoardCenter.x, lastBoardCenter.y, 0f), lastBoardSize);
            }
            
            // Draw safety margin
            if (lastBoardSize != Vector3.zero)
            {
                Vector3 safeSize = lastBoardSize * (1f + safetyMargin);
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireCube(new Vector3(lastBoardCenter.x, lastBoardCenter.y, 0f), safeSize);
            }
        }
    }
} 