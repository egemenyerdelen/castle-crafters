using UnityEngine;
using _CastleCrafters.Scripts.Events;
using _CastleCrafters.Scripts.Events.GameEvents;

namespace _CastleCrafters.Scripts.Data.Resources
{
    /// <summary>
    /// ScriptableObject that defines a token/resource type in the game
    /// </summary>
    [CreateAssetMenu(fileName = "New Token", menuName = "Castle Crafters/Resources/Token Data")]
    public class TokenData : ScriptableObject
    {
        [Header("Basic Info")]
        [SerializeField] private string displayName = "Token";
        [SerializeField] private string description = "A valuable resource";
        [SerializeField] private ResourceType resourceType = ResourceType.Wood;
        
        [Header("Visual")]
        [SerializeField] private Sprite icon;
        [SerializeField] private Color iconColor = Color.white;
        [SerializeField] private Sprite backgroundSprite;
        
        [Header("Game Balance")]
        [SerializeField, Min(1)] private int baseValue = 1;
        [SerializeField] private bool isRareResource = false;
        [SerializeField] private int maxStackSize = 999999;
        
        [Header("Audio")]
        [SerializeField] private AudioClip collectSound;
        [SerializeField] private AudioClip spendSound;
        
        [Header("Effects")]
        [SerializeField] private GameObject collectEffect;
        [SerializeField] private float effectDuration = 1f;
        
        #region Properties
        
        public string DisplayName => displayName;
        public string Description => description;
        public ResourceType ResourceType => resourceType;
        public Sprite Icon => icon;
        public Color IconColor => iconColor;
        public Sprite BackgroundSprite => backgroundSprite;
        public int BaseValue => baseValue;
        public bool IsRareResource => isRareResource;
        public int MaxStackSize => maxStackSize;
        public AudioClip CollectSound => collectSound;
        public AudioClip SpendSound => spendSound;
        public GameObject CollectEffect => collectEffect;
        public float EffectDuration => effectDuration;
        
        #endregion
        
        #region Validation
        
        private void OnValidate()
        {
            // Ensure display name matches the resource type if not custom
            if (string.IsNullOrEmpty(displayName) || displayName == "Token")
            {
                displayName = resourceType.ToString();
            }
            
            // Ensure base value is positive
            if (baseValue <= 0)
                baseValue = 1;
                
            // Ensure max stack size is reasonable
            if (maxStackSize <= 0)
                maxStackSize = 999999;
        }
        
        #endregion
        
        #region Utility Methods
        
        /// <summary>
        /// Get the display text for a specific amount of this token
        /// </summary>
        public string GetDisplayText(int amount)
        {
            if (amount >= 1000000)
                return $"{amount / 1000000f:F1}M {displayName}";
            if (amount >= 1000)
                return $"{amount / 1000f:F1}K {displayName}";
            return $"{amount} {displayName}";
        }
        
        /// <summary>
        /// Check if the given amount can be stored (considering max stack size)
        /// </summary>
        public bool CanStore(int currentAmount, int additionalAmount)
        {
            return currentAmount + additionalAmount <= maxStackSize;
        }
        
        /// <summary>
        /// Get the maximum amount that can be added to current amount
        /// </summary>
        public int GetMaxAddable(int currentAmount)
        {
            return Mathf.Max(0, maxStackSize - currentAmount);
        }
        
        #endregion
    }
} 