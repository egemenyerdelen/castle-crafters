using _CastleCrafters.Scripts.Puzzle.Puzzle_Camera;
using UnityEngine;

namespace _CastleCrafters.Scripts.Puzzle.Board
{
    /// <summary>
    /// Ensures the puzzle board is properly centered for mobile display
    /// Works in conjunction with SimpleMobilePuzzleCamera
    /// </summary>
    [RequireComponent(typeof(PuzzleBoard))]
    public class PuzzleBoardCentering : MonoBehaviour
    {
        [Header("Centering Settings")]
        [SerializeField] private bool autoCenterBoard = true;
        [SerializeField] private Vector3 manualOffset = Vector3.zero;
        [SerializeField] private bool centerAtCameraPosition = true;
        
        [Header("References")]
        [SerializeField] private SimpleMobilePuzzleCamera cameraController;
        [SerializeField] private Camera targetCamera;
        
        private PuzzleBoard puzzleBoard;
        private Vector3 originalPosition;
        
        #region Unity Lifecycle
        
        private void Awake()
        {
            puzzleBoard = GetComponent<PuzzleBoard>();
            originalPosition = transform.position;
            
            if (cameraController == null)
                cameraController = FindFirstObjectByType<SimpleMobilePuzzleCamera>();
                
            if (targetCamera == null)
                targetCamera = Camera.main ? Camera.main : FindFirstObjectByType<Camera>();
        }
        
        private void Start()
        {
            // Center the board after it's initialized
            if (autoCenterBoard)
            {
                // Delay to ensure board is properly initialized
                Invoke(nameof(CenterBoard), 0.2f);
            }
        }
        
        #endregion
        
        #region Public Methods
        
        /// <summary>
        /// Centers the puzzle board based on its current dimensions
        /// </summary>
        public void CenterBoard()
        {
            if (puzzleBoard == null)
                return;
            
            // Wait for board to be initialized
            if (puzzleBoard.BoardWidth == 0 || puzzleBoard.BoardHeight == 0)
            {
                // Retry in the next frame
                Invoke(nameof(CenterBoard), 0.1f);
                return;
            }
            
            Vector3 centeredPosition = CalculateCenteredPosition();
            transform.position = centeredPosition + manualOffset;
            
            Debug.Log($"[PuzzleBoardCentering] Centered board at position: {transform.position}");
            
            // Notify camera controller that board has been repositioned
            if (cameraController != null)
            {
                cameraController.OnBoardChanged();
            }
        }
        
        /// <summary>
        /// Reset board to its original position
        /// </summary>
        public void ResetToOriginalPosition()
        {
            transform.position = originalPosition;
        }
        
        #endregion
        
        #region Private Methods
        
        private Vector3 CalculateCenteredPosition()
        {
            // ALWAYS center the board at world origin (0, 0, z) for mobile games
            // This prevents the board from being positioned off-screen
            
            // Calculate board's current center in world space
            Vector3 bottomLeft = puzzleBoard.GridToWorld(Vector2Int.zero);
            Vector3 topRight = puzzleBoard.GridToWorld(new Vector2Int(puzzleBoard.BoardWidth - 1, puzzleBoard.BoardHeight - 1));
            
            // Add half tile size to get full bounds (accounting for tile spacing)
            float halfTileSize = 0.55f; // Half of 1.1 spacing
            bottomLeft -= new Vector3(halfTileSize, halfTileSize, 0f);
            topRight += new Vector3(halfTileSize, halfTileSize, 0f);
            
            Vector3 currentBoardCenter = (bottomLeft + topRight) * 0.5f;
            
            // Calculate the offset from current board center to current transform position
            Vector3 boardCenterOffset = currentBoardCenter - transform.position;
            
            // Position the transform so that the board center is at world origin
            Vector3 newPosition = new Vector3(0f, 0f, transform.position.z) - boardCenterOffset;
            
            Debug.Log($"[PuzzleBoardCentering] Board center: {currentBoardCenter}, New position: {newPosition}");
            
            return newPosition;
        }
        
        #endregion
        
        #region Debug
        
        private void OnDrawGizmos()
        {
            if (puzzleBoard == null || puzzleBoard.BoardWidth == 0)
                return;
            
            // Draw board center
            Vector3 bottomLeft = puzzleBoard.GridToWorld(Vector2Int.zero);
            Vector3 topRight = puzzleBoard.GridToWorld(new Vector2Int(puzzleBoard.BoardWidth - 1, puzzleBoard.BoardHeight - 1));
            Vector3 center = (bottomLeft + topRight) * 0.5f;
            
            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(center, 0.3f);
            
            // Draw origin
            Gizmos.color = Color.white;
            Gizmos.DrawWireSphere(Vector3.zero, 0.5f);
        }
        
        #endregion
    }
} 