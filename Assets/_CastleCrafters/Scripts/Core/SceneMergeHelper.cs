using _CastleCrafters.Scripts.Core.Managers;
using UnityEngine;
using _CastleCrafters.Scripts.Puzzle.Core;
using _CastleCrafters.Scripts.Puzzle.Board;
using _CastleCrafters.Scripts.Puzzle.Input;
using _CastleCrafters.Scripts.Data.Resources;

namespace _CastleCrafters.Scripts.Core
{
    /// <summary>
    /// Helper component to organize and setup puzzle game components
    /// This should be attached to the Puzzle Game Area GameObject
    /// </summary>
    public class SceneMergeHelper : MonoBehaviour
    {
        [Header("Puzzle Components")]
        [SerializeField] private PuzzleManager puzzleManager;
        [SerializeField] private PuzzleBoard puzzleBoard;
        [SerializeField] private PuzzleInput puzzleInput;
        
        [Header("Resource Management")]
        [SerializeField] private TokenInventory tokenInventory;
        
        [Header("Auto Setup")]
        [SerializeField] private bool autoSetupReferences = true;
        [SerializeField] private bool validateOnStart = true;
        
        private void Start()
        {
            if (autoSetupReferences)
            {
                SetupReferences();
            }
            
            if (validateOnStart)
            {
                ValidateSetup();
            }
        }
        
        /// <summary>
        /// Automatically setup references between puzzle components
        /// </summary>
        private void SetupReferences()
        {
            // Find components if not assigned
            if (puzzleManager == null)
                puzzleManager = GetComponentInChildren<PuzzleManager>();
                
            if (puzzleBoard == null)
                puzzleBoard = GetComponentInChildren<PuzzleBoard>();
                
            if (puzzleInput == null)
                puzzleInput = GetComponentInChildren<PuzzleInput>();
                
            if (tokenInventory == null)
                tokenInventory = GetComponentInChildren<TokenInventory>();
            
            // Setup references in PuzzleManager
            if (puzzleManager != null)
            {
                // Use reflection to set private fields if needed
                // This ensures the puzzle manager has proper references
                var puzzleBoardField = typeof(PuzzleManager).GetField("puzzleBoard", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var puzzleInputField = typeof(PuzzleManager).GetField("puzzleInput", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                
                if (puzzleBoardField != null && puzzleBoard != null)
                    puzzleBoardField.SetValue(puzzleManager, puzzleBoard);
                    
                if (puzzleInputField != null && puzzleInput != null)
                    puzzleInputField.SetValue(puzzleManager, puzzleInput);
            }
            
            Debug.Log("[SceneMergeHelper] References setup complete");
        }
        
        /// <summary>
        /// Validate that all components are properly configured
        /// </summary>
        private void ValidateSetup()
        {
            bool isValid = true;
            
            if (puzzleManager == null)
            {
                Debug.LogError("[SceneMergeHelper] PuzzleManager not found!");
                isValid = false;
            }
            
            if (puzzleBoard == null)
            {
                Debug.LogError("[SceneMergeHelper] PuzzleBoard not found!");
                isValid = false;
            }
            
            if (puzzleInput == null)
            {
                Debug.LogError("[SceneMergeHelper] PuzzleInput not found!");
                isValid = false;
            }
            
            if (tokenInventory == null)
            {
                Debug.LogWarning("[SceneMergeHelper] TokenInventory not found - this may be intentional");
            }
            
            if (isValid)
            {
                Debug.Log("[SceneMergeHelper] All puzzle components validated successfully!");
            }
        }
        
        /// <summary>
        /// Initialize puzzle area when activated
        /// </summary>
        public void InitializePuzzleArea()
        {
            if (puzzleManager != null && puzzleManager.enabled)
            {
                // Puzzle manager will handle its own initialization
                Debug.Log("[SceneMergeHelper] Puzzle area initialized");
            }
        }
        
        /// <summary>
        /// Called when the puzzle area is activated by GameAreaManager
        /// </summary>
        public void OnPuzzleAreaActivated()
        {
            // Ensure all components are ready
            InitializePuzzleArea();
            
            Debug.Log("[SceneMergeHelper] Puzzle area activation complete");
        }
        
        /// <summary>
        /// Cleanup puzzle area when deactivated
        /// </summary>
        public void CleanupPuzzleArea()
        {
            // Any cleanup needed when switching away from puzzle mode
            Debug.Log("[SceneMergeHelper] Puzzle area cleaned up");
        }
        
        private void OnEnable()
        {
            InitializePuzzleArea();
        }
        
        private void OnDisable()
        {
            CleanupPuzzleArea();
        }
    }
} 