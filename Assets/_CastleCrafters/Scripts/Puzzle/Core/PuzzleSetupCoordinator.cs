using UnityEngine;
using _CastleCrafters.Scripts.Puzzle.Board;
using _CastleCrafters.Scripts.Puzzle.Puzzle_Camera;

namespace _CastleCrafters.Scripts.Puzzle.Core
{
    /// <summary>
    /// Coordinates the setup of puzzle board and camera for optimal mobile display
    /// Ensures proper initialization order to prevent positioning issues
    /// </summary>
    public class PuzzleSetupCoordinator : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PuzzleBoard puzzleBoard;
        [SerializeField] private PuzzleBoardCentering boardCentering;
        [SerializeField] private SimpleMobilePuzzleCamera cameraController;
        
        [Header("Setup Settings")]
        [SerializeField] private float setupDelay = 0.5f;
        [SerializeField] private bool autoSetup = true;
        
        private bool isSetupComplete = false;
        
        #region Unity Lifecycle
        
        private void Start()
        {
            if (autoSetup)
            {
                StartSetup();
            }
        }
        
        #endregion
        
        #region Public Methods
        
        /// <summary>
        /// Manually start the puzzle setup process
        /// </summary>
        public void StartSetup()
        {
            if (isSetupComplete)
                return;
            
            Debug.Log("[PuzzleSetupCoordinator] Starting coordinated puzzle setup...");
            
            // Find references if not assigned
            FindReferences();
            
            // Start the setup process with proper timing
            Invoke(nameof(ExecuteSetup), setupDelay);
        }
        
        /// <summary>
        /// Force immediate setup (for testing)
        /// </summary>
        public void ForceSetup()
        {
            FindReferences();
            ExecuteSetup();
        }
        
        #endregion
        
        #region Private Methods
        
        private void FindReferences()
        {
            if (puzzleBoard == null)
                puzzleBoard = FindFirstObjectByType<PuzzleBoard>();
            
            if (boardCentering == null)
                boardCentering = FindFirstObjectByType<PuzzleBoardCentering>();
            
            if (cameraController == null)
                cameraController = FindFirstObjectByType<SimpleMobilePuzzleCamera>();
        }
        
        private void ExecuteSetup()
        {
            if (puzzleBoard == null)
            {
                Debug.LogError("[PuzzleSetupCoordinator] PuzzleBoard not found!");
                return;
            }
            
            Debug.Log("[PuzzleSetupCoordinator] Executing coordinated setup...");
            
            // Step 1: Ensure puzzle board is initialized
            if (puzzleBoard.BoardWidth == 0 || puzzleBoard.BoardHeight == 0)
            {
                Debug.LogWarning("[PuzzleSetupCoordinator] Board not initialized yet, retrying...");
                Invoke(nameof(ExecuteSetup), 0.2f);
                return;
            }
            
            // Step 2: Center the board first (disable auto-centering to prevent conflicts)
            if (boardCentering != null)
            {
                // Temporarily disable auto-centering to prevent conflicts
                var autoCenterField = boardCentering.GetType().GetField("autoCenterBoard", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (autoCenterField != null)
                {
                    autoCenterField.SetValue(boardCentering, false);
                }
                
                // Manually center the board
                boardCentering.CenterBoard();
                Debug.Log("[PuzzleSetupCoordinator] Board centered manually");
            }
            
            // Step 3: Update camera after board is positioned
            if (cameraController != null)
            {
                Invoke(nameof(UpdateCameraAfterBoardCentering), 0.1f);
            }
            else
            {
                Debug.LogWarning("[PuzzleSetupCoordinator] Camera controller not found!");
                CompleteSetup();
            }
        }
        
        private void UpdateCameraAfterBoardCentering()
        {
            if (cameraController != null)
            {
                cameraController.OnBoardChanged();
                Debug.Log("[PuzzleSetupCoordinator] Camera updated after board centering");
            }
            
            CompleteSetup();
        }
        
        private void CompleteSetup()
        {
            isSetupComplete = true;
            Debug.Log("[PuzzleSetupCoordinator] Setup complete! Board should be properly centered and visible.");
        }
        
        #endregion
        
        #region Debug
        
        [System.Serializable]
        public class DebugInfo
        {
            public bool boardFound;
            public bool centeringFound;
            public bool cameraFound;
            public Vector3 boardPosition;
            public Vector3 cameraPosition;
            public float cameraSize;
        }
        
        public DebugInfo GetDebugInfo()
        {
            return new DebugInfo
            {
                boardFound = puzzleBoard != null,
                centeringFound = boardCentering != null,
                cameraFound = cameraController != null,
                boardPosition = puzzleBoard ? puzzleBoard.transform.position : Vector3.zero,
                cameraPosition = cameraController ? cameraController.transform.position : Vector3.zero,
                cameraSize = cameraController && cameraController.GetComponent<Camera>() ? 
                    cameraController.GetComponent<Camera>().orthographicSize : 0f
            };
        }
        
        #endregion
    }
} 