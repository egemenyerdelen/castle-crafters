using UnityEngine;
using _CastleCrafters.Scripts.Data.Levels;

namespace _CastleCrafters.Scripts.Puzzle.Core
{
    /// <summary>
    /// Represents a single tile in the puzzle grid
    /// </summary>
    public class PuzzleTile : MonoBehaviour
    {
        [Header("Tile Data")]
        [SerializeField] private TileType tileType = TileType.Wood;
        [SerializeField] private Vector2Int gridPosition = Vector2Int.zero;
        
        [Header("Visual")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite[] tileSprites; // Sprites for each tile type
        [SerializeField] private Color[] tileColors; // Colors for each tile type
        
        [Header("Animation")]
        [SerializeField] private float moveSpeed = 10f;
        [SerializeField] private float scaleAnimationSpeed = 5f;
        
        [Header("State")]
        [SerializeField] private bool isSelected = false;
        [SerializeField] private bool isMoving = false;
        [SerializeField] private bool isMatched = false;
        
        // Animation targets
        private Vector3 targetPosition;
        private Vector3 targetScale = Vector3.one;
        
        #region Properties
        
        public TileType TileType => tileType;
        public Vector2Int GridPosition => gridPosition;
        public bool IsSelected => isSelected;
        public bool IsMoving => isMoving;
        public bool IsMatched => isMatched;
        public bool IsAnimating => isMoving || transform.localScale != targetScale;
        
        #endregion
        
        #region Unity Lifecycle
        
        private void Awake()
        {
            targetPosition = transform.position;
            targetScale = Vector3.one;
        }
        
        private void Update()
        {
            UpdateAnimations();
        }
        
        #endregion
        
        #region Public Interface
        
        /// <summary>
        /// Initialize the tile with type and position
        /// </summary>
        public void Initialize(TileType type, Vector2Int gridPos, Vector3 worldPos)
        {
            tileType = type;
            gridPosition = gridPos;
            transform.position = worldPos;
            targetPosition = worldPos;
            
            UpdateVisuals();
            
            // Reset state
            isSelected = false;
            isMoving = false;
            isMatched = false;
            transform.localScale = Vector3.one;
            targetScale = Vector3.one;
        }
        
        /// <summary>
        /// Set the tile as selected or deselected
        /// </summary>
        public void SetSelected(bool selected)
        {
            isSelected = selected;
            
            // Scale up when selected
            targetScale = selected ? Vector3.one * 1.1f : Vector3.one;
        }
        
        /// <summary>
        /// Move tile to new grid position
        /// </summary>
        public void MoveTo(Vector2Int newGridPos, Vector3 newWorldPos)
        {
            gridPosition = newGridPos;
            targetPosition = newWorldPos;
            isMoving = true;
        }
        
        /// <summary>
        /// Mark tile as matched (for removal)
        /// </summary>
        public void SetMatched(bool matched)
        {
            isMatched = matched;
            
            if (matched)
            {
                // Scale down when matched
                targetScale = Vector3.zero;
            }
        }
        
        /// <summary>
        /// Change tile type (for special effects)
        /// </summary>
        public void ChangeTileType(TileType newType)
        {
            tileType = newType;
            UpdateVisuals();
        }
        
        /// <summary>
        /// Check if tile can be swapped with another
        /// </summary>
        public bool CanSwapWith(PuzzleTile other)
        {
            if (other == null) return false;
            if (isMoving || other.isMoving) return false;
            if (isMatched || other.isMatched) return false;
            
            // Check if tiles are adjacent
            Vector2Int diff = gridPosition - other.gridPosition;
            int distance = Mathf.Abs(diff.x) + Mathf.Abs(diff.y);
            
            return distance == 1; // Only adjacent tiles can be swapped
        }
        
        #endregion
        
        #region Private Methods
        
        private void UpdateVisuals()
        {
            if (spriteRenderer == null) return;
            
            int typeIndex = (int)tileType;
            
            // Set sprite
            if (tileSprites != null && typeIndex < tileSprites.Length && tileSprites[typeIndex] != null)
            {
                spriteRenderer.sprite = tileSprites[typeIndex];
            }
            
            // Set color
            if (tileColors != null && typeIndex < tileColors.Length)
            {
                spriteRenderer.color = tileColors[typeIndex];
            }
            else
            {
                // Default colors if not set
                spriteRenderer.color = GetDefaultColor(tileType);
            }
        }
        
        private Color GetDefaultColor(TileType type)
        {
            switch (type)
            {
                case TileType.Wood: return new Color(0.6f, 0.4f, 0.2f); // Brown
                case TileType.Stone: return Color.gray;
                case TileType.Gold: return Color.yellow;
                case TileType.Gems: return Color.magenta;
                case TileType.Water: return Color.blue;
                case TileType.Fire: return Color.red;
                default: return Color.white;
            }
        }
        
        private void UpdateAnimations()
        {
            // Position animation
            if (isMoving)
            {
                transform.position = Vector3.MoveTowards(
                    transform.position, targetPosition, moveSpeed * Time.deltaTime);
                
                if (Vector3.Distance(transform.position, targetPosition) < 0.01f)
                {
                    transform.position = targetPosition;
                    isMoving = false;
                }
            }
            
            // Scale animation
            if (transform.localScale != targetScale)
            {
                transform.localScale = Vector3.MoveTowards(
                    transform.localScale, targetScale, scaleAnimationSpeed * Time.deltaTime);
            }
        }
        
        #endregion
        
        #region Mouse/Touch Interaction
        
        private void OnMouseDown()
        {
            if (PuzzleManager.Instance != null && PuzzleManager.Instance.IsGameActive)
            {
                // Forward input to puzzle input manager
                var puzzleInput = FindFirstObjectByType<Puzzle.Input.PuzzleInput>();
                puzzleInput?.OnTileClicked(this);
                
                Debug.Log($"CLICKED ON TILE {this.name}");
            }
        }
        
        #endregion
    }
}