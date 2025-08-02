# Castle Crafters UI Setup Guide

## Overview
This guide will help you set up the complete UI system for Castle Crafters in Unity Editor. Follow these steps to implement all the UI components we've created.

## 1. Canvas Structure Setup

### Main Canvas Hierarchy
Create this structure in your scene:

```
UI Canvas (Canvas, CanvasScaler, GraphicRaycaster)
├── SafeArea (RectTransform + SafeArea script)
│   ├── Screens (Empty GameObject)
│   │   ├── MainMenuScreen (RectTransform + MainMenuScreen script)
│   │   ├── LevelSelectScreen (RectTransform + LevelSelectScreen script)
│   │   └── GameHUD (Use existing GameHUD)
│   ├── Popups (Empty GameObject)
│   │   ├── PausePopup (Use existing PausePopup)
│   │   ├── SettingsPopup (RectTransform + SettingsPopup script)
│   │   └── LevelCompletePopup (RectTransform + LevelCompletePopup script)
│   └── Notifications (Empty GameObject)
│       └── NotificationPanel (Use existing UINotificationPanel)
```

### Canvas Configuration
1. **Canvas**: Set to Screen Space - Overlay
2. **CanvasScaler**: 
   - UI Scale Mode: Scale With Screen Size
   - Reference Resolution: 1080x1920 (portrait mobile)
   - Screen Match Mode: Match Width Or Height
   - Match: 0.5

## 2. Screen Setup

### MainMenuScreen
**Components needed:**
- MainMenuScreen script
- CanvasGroup (for animations)

**UI Elements to create:**
- Play Button → Connect to `playButton` field
- Castle Button → Connect to `castleButton` field  
- Settings Button → Connect to `settingsButton` field
- Quit Button → Connect to `quitButton` field
- Resource Panel with ResourceDisplay components
- Player Level Text (TextMeshPro)
- Player XP Slider

### LevelSelectScreen
**Components needed:**
- LevelSelectScreen script
- CanvasGroup
- ScrollRect for level grid

**UI Elements to create:**
- Back Button → Connect to `backButton` field
- World Title Text → Connect to `worldTitleText` field
- World Buttons Array → Connect to `worldButtons` field
- Progress Text → Connect to `progressText` field
- World Progress Slider → Connect to `worldProgressSlider` field
- ScrollRect with Content → Connect to `levelContainer` field
- Level Button Prefab → Create and assign to `levelButtonPrefab` field

### LevelButton Prefab
Create a prefab with these components:
- Button (root)
- LevelButton script
- Level Text (TextMeshPro)
- Star Images (3 Image components)
- Lock Overlay (GameObject with Image)
- Background Image (optional)
- Progress Ring (optional - Image with Type: Filled)

## 3. Popup Setup

### SettingsPopup
**Components needed:**
- SettingsPopup script
- CanvasGroup

**UI Elements to create:**
- Audio Section:
  - Master Volume Slider
  - Music Volume Slider
  - SFX Volume Slider
  - Mute Toggle
- Graphics Section:
  - Fullscreen Toggle
  - Quality Dropdown (TMP_Dropdown)
  - VSync Toggle
- Gameplay Section:
  - Tutorial Toggle
  - Haptics Toggle
  - Game Speed Slider
- Buttons:
  - Reset Progress Button
  - Restore Defaults Button
  - Close Button
  - Credits Button
  - Privacy Policy Button
- Info:
  - Version Text (TextMeshPro)

### LevelCompletePopup
**Components needed:**
- LevelCompletePopup script
- CanvasGroup

**UI Elements to create:**
- Level Title Text (TextMeshPro)
- Score Text (TextMeshPro)
- Star Images (3 Image components)
- New Record Text (TextMeshPro)
- Reward Displays (ResourceDisplay components)
- Buttons:
  - Retry Button
  - Next Level Button
  - Menu Button
- Confetti Effect (Particle System - optional)

## 4. Component Setup

### ResourceDisplay Components
For each resource type (Wood, Stone, Gold, etc.):
1. Create ResourceDisplay prefab with:
   - ResourceDisplay script
   - Amount Text (TextMeshPro)
   - Resource Icon (Image)
   - Resource Button (optional)
2. Set ResourceType in inspector
3. Connect UI references

### SafeArea Component
1. Add SafeArea script to SafeArea GameObject
2. Enable "Auto Apply" in inspector
3. Test on different device aspect ratios

## 5. UIManager Setup

### UIManager GameObject
1. Create empty GameObject named "UIManager"
2. Add UIManager script
3. Configure in inspector:
   - **Screens**: Drag all screen GameObjects to the list
   - **Popup Parent**: Assign the Popups GameObject
   - **Popups**: Drag all popup GameObjects to the list
   - **Notification Panel**: Assign the UINotificationPanel
   - **Default Screen**: Set to "MainMenu"

## 6. Event System
Ensure you have an EventSystem in your scene:
- If missing, add via: GameObject → UI → Event System

## 7. Resource Setup

### Create Level Data
1. Create folder: `Assets/_CastleCrafters/Resources/Levels/`
2. Create PuzzleLevelData assets for your levels
3. Name them like: `Level_01_001`, `Level_01_002`, etc.

### Create Token Data
1. Create folder: `Assets/_CastleCrafters/Resources/TokenData/`
2. Create TokenData assets for each ResourceType
3. Assign icons and configure values

## 8. Testing Checklist

### Navigation Flow
- [ ] Main Menu → Level Select works
- [ ] Level Select → Level Loading works
- [ ] Level Complete → Shows popup
- [ ] Popup buttons navigate correctly

### UI Functionality
- [ ] Resource displays update correctly
- [ ] Level buttons show correct state (locked/unlocked/completed)
- [ ] Star ratings save and display properly
- [ ] Settings save and apply correctly

### Mobile Optimization
- [ ] SafeArea works on different screen ratios
- [ ] UI scales properly on different resolutions
- [ ] Touch inputs work correctly
- [ ] Performance is acceptable on target devices

## 9. Audio Integration (Optional)
To add audio feedback:
1. Create AudioManager singleton
2. Connect button click events to audio
3. Add UI sound effects to LevelButton and other components

## 10. Animation Polish (Optional)
Enhance with animations:
1. Screen transition animations in UIScreen base class
2. Button hover effects in LevelButton
3. Resource count-up animations in ResourceDisplay
4. Star appearance animations in LevelCompletePopup

## Troubleshooting

### Common Issues
1. **EventBus null reference**: Ensure EventBus is initialized before other components
2. **UI not scaling**: Check CanvasScaler settings
3. **Buttons not working**: Verify EventSystem exists and GraphicRaycaster is enabled
4. **Resources not loading**: Check file paths in Resources folders
5. **Level data missing**: Ensure PuzzleLevelData assets are created and named correctly

### Debug Tips
- Enable debug mode in PuzzleManager and TokenInventory
- Check console for event publishing/subscribing logs
- Use Unity Profiler to check UI performance
- Test on actual devices, not just editor

## Next Steps
After basic setup:
1. Create level progression system
2. Add monetization (IAP) integration
3. Implement analytics events
4. Add accessibility features
5. Localization support

---

**Note**: This UI system is designed to be modular and extensible. You can easily add new screens, popups, and components by following the same patterns established in the base classes. 