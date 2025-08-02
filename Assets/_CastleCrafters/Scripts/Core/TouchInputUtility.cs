using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace _CastleCrafters.Scripts.Core
{
    /// <summary>
    /// Utility class for enhanced touch input handling across mobile and web platforms
    /// Provides consistent touch behavior for all camera controllers and input systems
    /// </summary>
    public static class TouchInputUtility
    {
        /// <summary>
        /// Check if the device is currently using touch input
        /// </summary>
        public static bool IsUsingTouchInput()
        {
            return Touchscreen.current != null && Touchscreen.current.touches.Count > 0;
        }
        
        /// <summary>
        /// Get the primary touch if available
        /// </summary>
        public static bool TryGetPrimaryTouch(out TouchControl primaryTouch)
        {
            primaryTouch = null;
            
            if (Touchscreen.current == null)
                return false;
                
            primaryTouch = Touchscreen.current.primaryTouch;
            return primaryTouch != null && primaryTouch.press.isPressed;
        }
        
        /// <summary>
        /// Convert screen space delta to world space delta with improved accuracy
        /// </summary>
        public static Vector3 ScreenDeltaToWorldDelta(Vector2 screenDelta, Camera camera)
        {
            if (camera == null)
                return Vector3.zero;
                
            Vector3 worldDelta = camera.ScreenToWorldPoint(new Vector3(screenDelta.x, screenDelta.y, camera.nearClipPlane)) - 
                               camera.ScreenToWorldPoint(Vector3.zero);
            worldDelta.z = 0f; // Ensure Z is 0 for 2D
            return worldDelta;
        }
        
        /// <summary>
        /// Convert screen position to world position with improved accuracy
        /// </summary>
        public static Vector3 ScreenToWorldPosition(Vector2 screenPosition, Camera camera)
        {
            if (camera == null)
                return Vector3.zero;
                
            Vector3 worldPosition = camera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, camera.nearClipPlane));
            worldPosition.z = 0f; // Ensure Z is 0 for 2D
            return worldPosition;
        }
        
        /// <summary>
        /// Calculate adaptive sensitivity based on device type and screen size
        /// </summary>
        public static float GetAdaptiveTouchSensitivity(float baseSensitivity = 0.5f)
        {
            // Adjust sensitivity based on screen size and DPI
            float screenDiagonal = Mathf.Sqrt(Screen.width * Screen.width + Screen.height * Screen.height);
            float normalizedDiagonal = screenDiagonal / 1000f; // Normalize to reasonable range
            
            // Mobile devices typically need higher sensitivity
            if (IsUsingTouchInput())
            {
                return baseSensitivity * Mathf.Clamp(normalizedDiagonal, 0.3f, 1.5f);
            }
            
            return baseSensitivity;
        }
        
        /// <summary>
        /// Get adaptive minimum swipe distance based on device characteristics
        /// </summary>
        public static float GetAdaptiveMinSwipeDistance(float baseDistance = 0.1f)
        {
            float sensitivity = GetAdaptiveTouchSensitivity();
            return baseDistance * sensitivity;
        }
        
        /// <summary>
        /// Check if a touch is over UI elements
        /// </summary>
        public static bool IsTouchOverUI(int touchId = -1)
        {
            if (UnityEngine.EventSystems.EventSystem.current == null)
                return false;
                
            if (touchId >= 0)
                return UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject(touchId);
            else
                return UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
        }
        
        /// <summary>
        /// Calculate pinch zoom delta from two touch points
        /// </summary>
        public static float CalculatePinchZoomDelta(Vector2 touch1Pos, Vector2 touch2Pos, float previousDistance)
        {
            float currentDistance = Vector2.Distance(touch1Pos, touch2Pos);
            
            if (previousDistance <= 0f)
                return 0f;
                
            return currentDistance - previousDistance;
        }
        
        /// <summary>
        /// Smoothly interpolate touch input for better responsiveness
        /// </summary>
        public static Vector3 SmoothTouchDelta(Vector3 currentDelta, Vector3 previousDelta, float smoothing = 0.1f)
        {
            return Vector3.Lerp(previousDelta, currentDelta, 1f - smoothing);
        }
        
        /// <summary>
        /// Check if the touch movement is significant enough to register
        /// </summary>
        public static bool IsSignificantTouchMovement(Vector2 startPos, Vector2 currentPos, float threshold = 10f)
        {
            return Vector2.Distance(startPos, currentPos) > threshold;
        }
        
        /// <summary>
        /// Get touch phase as a more convenient enum
        /// </summary>
        public enum TouchPhase
        {
            None,
            Began,
            Moved,
            Ended,
            Canceled
        }
        
        /// <summary>
        /// Convert Unity's TouchPhase to our simplified enum
        /// </summary>
        public static TouchPhase GetTouchPhase(TouchControl touch)
        {
            if (touch == null || !touch.press.isPressed)
                return TouchPhase.None;
                
            var phase = touch.phase.ReadValue();
            return phase switch
            {
                UnityEngine.InputSystem.TouchPhase.Began => TouchPhase.Began,
                UnityEngine.InputSystem.TouchPhase.Moved => TouchPhase.Moved,
                UnityEngine.InputSystem.TouchPhase.Ended => TouchPhase.Ended,
                UnityEngine.InputSystem.TouchPhase.Canceled => TouchPhase.Canceled,
                _ => TouchPhase.None
            };
        }
        
        /// <summary>
        /// Debug method to log touch information
        /// </summary>
        public static void LogTouchDebugInfo(string context, Vector2 position, TouchPhase phase)
        {
            if (Application.isEditor && Debug.isDebugBuild)
            {
                Debug.Log($"[TouchInput] {context}: Position={position}, Phase={phase}");
            }
        }
    }
} 