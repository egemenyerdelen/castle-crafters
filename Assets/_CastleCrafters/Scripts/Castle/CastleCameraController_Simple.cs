using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using _CastleCrafters.Scripts.Core.Managers;

namespace _CastleCrafters.Scripts.Castle
{
    /// <summary>
    /// Simplified camera controller for testing purposes
    /// </summary>
    public class CastleCameraController_Simple : MonoBehaviour
    {
        [Header("Camera Movement Settings")]
        [SerializeField] private float panSpeed = 2f;
        [SerializeField] private float smoothTime = 0.1f;
        
        [Header("Boundary Settings")]
        [SerializeField] private float boundaryPadding = 2f;
        
        // Components
        private Camera _camera;
        private CastleManager _castleManager;
        
        // Pan state
        private Vector3 _targetPosition;
        private Vector3 _panVelocity;
        private bool _isPanning = false;
        private Vector3 _lastMousePosition;
        
        // Boundaries
        private Bounds _cameraBounds;
        private bool _boundsCalculated = false;
        
        private void Awake()
        {
            _camera = GetComponent<Camera>();
            if (_camera == null)
                _camera = Camera.main;
        }
        
        private void Start()
        {
            _castleManager = CastleManager.Instance;
            _targetPosition = transform.position;
            CalculateCameraBounds();
            ClampCameraPosition();
        }
        
        private void Update()
        {
            HandleInput();
            UpdateCameraMovement();
        }
        
        private void HandleInput()
        {
            if (Mouse.current != null)
            {
                HandleMouseInput();
            }
        }
        
        private void HandleMouseInput()
        {
            var mousePosition = Mouse.current.position.ReadValue();
            var worldMousePosition = _camera.ScreenToWorldPoint(new Vector3(mousePosition.x, mousePosition.y, _camera.nearClipPlane));
            
            // Right click to pan
            if (Mouse.current.rightButton.isPressed)
            {
                if (!_isPanning)
                {
                    _isPanning = true;
                    _lastMousePosition = worldMousePosition;
                }
                else
                {
                    var deltaPosition = worldMousePosition - _lastMousePosition;
                    PanCamera(-deltaPosition * panSpeed);
                    _lastMousePosition = worldMousePosition;
                }
            }
            else
            {
                if (_isPanning)
                {
                    _isPanning = false;
                }
            }
        }
        
        private void PanCamera(Vector3 deltaPosition)
        {
            _targetPosition += deltaPosition;
            ClampCameraPosition();
        }
        
        private void UpdateCameraMovement()
        {
            if (Vector3.Distance(transform.position, _targetPosition) > 0.01f)
            {
                transform.position = Vector3.SmoothDamp(transform.position, _targetPosition, ref _panVelocity, smoothTime);
            }
        }
        
        private void CalculateCameraBounds()
        {
            if (_castleManager == null)
            {
                _boundsCalculated = false;
                return;
            }
            
            var gridSize = _castleManager.CastleGridSize;
            var cellSize = _castleManager.CellSize;
            
            var worldWidth = gridSize.x * cellSize;
            var worldHeight = gridSize.y * cellSize;
            
            var cameraHeight = _camera.orthographicSize * 2f;
            var cameraWidth = cameraHeight * _camera.aspect;
            
            var minX = (cameraWidth / 2f) - boundaryPadding;
            var maxX = worldWidth - (cameraWidth / 2f) + boundaryPadding;
            var minY = (cameraHeight / 2f) - boundaryPadding;
            var maxY = worldHeight - (cameraHeight / 2f) + boundaryPadding;
            
            minX = Mathf.Min(minX, worldWidth / 2f);
            maxX = Mathf.Max(maxX, worldWidth / 2f);
            minY = Mathf.Min(minY, worldHeight / 2f);
            maxY = Mathf.Max(maxY, worldHeight / 2f);
            
            var center = new Vector3((minX + maxX) / 2f, (minY + maxY) / 2f, transform.position.z);
            var size = new Vector3(Mathf.Max(0, maxX - minX), Mathf.Max(0, maxY - minY), 0);
            
            _cameraBounds = new Bounds(center, size);
            _boundsCalculated = true;
        }
        
        private void ClampCameraPosition()
        {
            if (!_boundsCalculated)
                return;
                
            var clampedPosition = _targetPosition;
            
            clampedPosition.x = Mathf.Clamp(clampedPosition.x, 
                _cameraBounds.min.x, _cameraBounds.max.x);
            clampedPosition.y = Mathf.Clamp(clampedPosition.y, 
                _cameraBounds.min.y, _cameraBounds.max.y);
            
            _targetPosition = clampedPosition;
        }
    }
} 