using UnityEngine;

namespace _CastleCrafters.Scripts.UI.Components
{
    /// <summary>
    /// Adjusts the RectTransform to handle mobile device safe areas (notches, status bars, etc.)
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeArea : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private bool autoApply = true;
        [SerializeField] private bool debugMode = false;
        
        private RectTransform rectTransform;
        private Rect lastSafeArea = new Rect(0, 0, 0, 0);
        private Vector2Int lastScreenSize = new Vector2Int(0, 0);
        
        void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            
            if (autoApply)
            {
                ApplySafeArea();
            }
        }
        
        void Update()
        {
            // Check if screen size or safe area has changed
            if (autoApply && HasChanged())
            {
                ApplySafeArea();
            }
        }
        
        /// <summary>
        /// Apply safe area constraints to the RectTransform
        /// </summary>
        public void ApplySafeArea()
        {
            var safeArea = Screen.safeArea;
            var screenSize = new Vector2(Screen.width, Screen.height);
            
            // Convert absolute pixel coordinates to normalized coordinates
            var anchorMin = safeArea.position;
            var anchorMax = anchorMin + safeArea.size;
            
            anchorMin.x /= screenSize.x;
            anchorMin.y /= screenSize.y;
            anchorMax.x /= screenSize.x;
            anchorMax.y /= screenSize.y;
            
            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            
            // Update tracking variables
            lastSafeArea = safeArea;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);
            
            if (debugMode)
            {
                Debug.Log($"SafeArea applied: {safeArea} on screen {screenSize}");
            }
        }
        
        /// <summary>
        /// Check if the safe area or screen size has changed
        /// </summary>
        private bool HasChanged()
        {
            return !Screen.safeArea.Equals(lastSafeArea) || 
                   Screen.width != lastScreenSize.x || 
                   Screen.height != lastScreenSize.y;
        }
        
        /// <summary>
        /// Reset to full screen (ignore safe area)
        /// </summary>
        public void ResetToFullScreen()
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            
            if (debugMode)
            {
                Debug.Log("SafeArea reset to full screen");
            }
        }
    }
} 