# Castle Camera Controller Setup Guide

## Overview
The `CastleCameraController` provides swipe/drag camera panning functionality for your castle building scene with boundary restrictions. It supports both mouse and touch input.

## Setup Instructions

### 1. Add the Camera Controller to Your Scene

1. Find your main camera in the castle building scene
2. Add the `CastleCameraController` component to your camera GameObject
3. The script will automatically find the camera component

### 2. Configure the Camera Controller

#### Camera Movement Settings
- **Pan Speed**: How fast the camera moves with mouse drag (default: 2.0)
- **Touch Pan Speed**: How fast the camera moves with touch drag (default: 1.5)
- **Smooth Time**: How smooth the camera movement is (default: 0.1)
- **Invert Pan Direction**: Inverts the panning direction if needed

#### Zoom Settings
- **Enable Zoom**: Enable/disable mouse wheel zooming
- **Zoom Speed**: How fast the camera zooms (default: 2.0)
- **Min Zoom**: Minimum orthographic size (default: 3.0)
- **Max Zoom**: Maximum orthographic size (default: 15.0)
- **Zoom Smooth Time**: How smooth the zoom transition is (default: 0.1)

#### Boundary Settings
- **Boundary Padding**: Extra space around the castle area where camera can go (default: 2.0)
- **Show Boundaries In Gizmos**: Shows yellow wireframe boundaries in Scene view

#### Input Settings
- **Require Mouse Button**: If true, requires specific mouse button to pan (default: true)
- **Mouse Button For Pan**: Which mouse button to use (0=left, 1=right, 2=middle) (default: 1=right)
- **Min Swipe Distance**: Minimum distance to register as a swipe (default: 0.1)
- **Allow Left Click Pan When Not Building**: Allows left click panning when not in building mode

### 3. Default Controls

#### Mouse Controls:
- **Right Click + Drag**: Pan the camera around
- **Left Click + Drag**: Pan when not in building mode (if enabled)
- **Mouse Wheel**: Zoom in/out

#### Touch Controls:
- **Single Finger Drag**: Pan the camera around
- **Pinch Gesture**: Zoom in/out (basic implementation)

### 4. Integration with Building System

The camera controller automatically integrates with your existing `BuildingInputHandler` and `CastleManager`:

- Prevents panning when placing buildings
- Respects building mode state
- Calculates boundaries based on castle grid size
- Works alongside existing input handling

### 5. Public Methods

You can call these methods from other scripts:

```csharp
// Focus camera on a world position
cameraController.FocusOnPosition(worldPos, transitionTime);

// Focus camera on a grid position
cameraController.FocusOnGridPosition(gridPos, transitionTime);

// Reset camera to center of castle
cameraController.ResetToCenter();

// Set zoom level
cameraController.SetZoom(zoomLevel, immediate);
```

### 6. Testing the System

1. Play your scene
2. Try right-clicking and dragging to pan the camera
3. Use mouse wheel to zoom in/out
4. Test on mobile device for touch controls
5. Enter building mode and verify that building placement still works correctly
6. Check that the camera stops at the castle boundaries

### 7. Troubleshooting

#### Camera doesn't move:
- Check that the script is enabled
- Verify that the camera component is found
- Check input settings - try disabling "Require Mouse Button"

#### Panning conflicts with building placement:
- The system should automatically prevent this
- Check that `BuildingInputHandler` has the modifications applied

#### Camera goes outside boundaries:
- Check that `CastleManager` instance is found
- Verify castle grid size is set correctly
- Adjust boundary padding if needed

#### Touch controls don't work:
- Test on actual device (touch input doesn't work in editor without simulator)
- Check that new Input System is enabled in Player Settings

### 8. Customization

#### Change panning button:
- Set `requireMouseButton = true`
- Change `mouseButtonForPan` to desired button (0=left, 1=right, 2=middle)

#### Make panning always available:
- Set `requireMouseButton = false`
- Set `allowLeftClickPanWhenNotBuilding = true`

#### Adjust boundaries:
- Increase `boundaryPadding` for more movement space
- Modify the `CalculateCameraBounds()` method for custom boundary calculation

#### Add smooth transitions:
- Use `FocusOnPosition()` or `FocusOnGridPosition()` with transition time
- Call `ResetToCenter()` for smooth return to center

### 9. Performance Notes

- The boundary calculation is performed when zoom changes
- Touch input is only processed when touches are detected
- Gizmo drawing only happens in editor when enabled

### 10. Future Enhancements

You can extend this system by:
- Adding momentum to panning
- Implementing proper pinch-to-zoom
- Adding edge panning (camera moves when mouse is at screen edge)
- Adding camera shake effects
- Implementing camera bounds based on placed buildings rather than grid 