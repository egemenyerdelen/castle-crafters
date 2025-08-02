# CastleScreen Setup Guide

## Overview
The CastleScreen component is already implemented and ready to use. This guide will help you set up the UI hierarchy and connect all the required components.

## UI Hierarchy Structure

Create a GameObject hierarchy like this in your Castle scene:

```
CastleScreen (Canvas)
├── CastleScreen (Script attached here)
├── Navigation Panel
│   ├── BackButton (Button)
│   └── PlayButton (Button)
├── Header Panel
│   ├── Castle Info Panel
│   │   ├── CastleLevelText (TextMeshPro)
│   │   ├── CastleProgressSlider (Slider)
│   │   └── PopulationText (TextMeshPro)
│   └── Resource Panel
│       ├── ResourceDisplay_Wood (ResourceDisplay prefab)
│       ├── ResourceDisplay_Stone (ResourceDisplay prefab)
│       └── ResourceDisplay_Gold (ResourceDisplay prefab)
├── Building Panel (GameObject - initially inactive)
│   ├── BuildingModeButton (Button)
│   ├── Header
│   │   └── Title (TextMeshPro: "Buildings")
│   └── Content
│       └── BuildingGrid (ScrollView)
│           └── Content (Transform - this is where building buttons spawn)
├── Selected Building Info Panel (GameObject - initially inactive)
│   ├── BuildingNameText (TextMeshPro)
│   ├── BuildingDescriptionText (TextMeshPro)
│   ├── UpgradeBuildingButton (Button)
│   └── SellBuildingButton (Button)
└── Placement Controls (GameObject - initially inactive)
    ├── ConfirmPlacementButton (Button)
    └── CancelPlacementButton (Button)
```

## Required Prefabs

You'll need these prefabs:

### 1. Building Button Prefab
Create a prefab with:
- Button component
- Image (for building icon)
- TextMeshPro (for building name)
- Cost display (optional)

### 2. ResourceDisplay Prefabs
Use the existing PREF_ResourceDisplay.prefab, set up 3 instances for:
- Wood
- Stone  
- Gold

## CastleScreen Component Setup

Drag and assign these UI elements to the CastleScreen script:

### Navigation
- `backButton`: The back button
- `playButton`: The play button

### Building Panel
- `buildingPanel`: The building panel GameObject
- `buildingModeButton`: The build/close toggle button
- `buildingGrid`: The Content transform inside ScrollView
- `buildingButtonPrefab`: Your building button prefab

### Castle Info
- `castleLevelText`: Castle level display
- `castleProgressSlider`: Progress slider
- `populationText`: Population display

### Resource Panel
- `resourceDisplays`: Array of ResourceDisplay components (Wood, Stone, Gold)

### Selected Building Info
- `buildingInfoPanel`: The building info panel GameObject
- `buildingNameText`: Building name text
- `buildingDescriptionText`: Building description text
- `upgradeBuildingButton`: Upgrade button
- `sellBuildingButton`: Sell button

### Building Placement
- `confirmPlacementButton`: Confirm button
- `cancelPlacementButton`: Cancel button
- `placementControls`: Parent GameObject containing placement buttons

## Dependencies Check

Make sure these components/systems are set up:

### ✅ Already Available:
- CastleManager (Singleton)
- UIScreen base class
- IRefreshable interface  
- ResourceDisplay component
- EventBus system
- BuildingData ScriptableObjects
- PlacedBuilding class

### 🔧 Required Setup:
1. **CastleManager Instance**: Make sure there's a CastleManager in your Castle scene
2. **Building Data Assets**: Create BuildingData ScriptableObjects for your buildings
3. **UI Manager**: Ensure UIManager is configured to show/hide CastleScreen
4. **Event System**: Make sure EventBus is initialized

## Building Data Setup

Create BuildingData assets in your project:
1. Right-click in Project → Create → Castle Crafters → Buildings → Building Data
2. Configure each building with:
   - Building ID (unique string)
   - Display name and description
   - Icon sprite and prefab
   - Grid size and costs
   - Level progression data

## Scene Setup

1. **Camera**: Make sure you have a camera tagged as "MainCamera"
2. **Ground**: Set up a ground layer for building placement detection
3. **Castle Parent**: Create an empty GameObject as parent for placed buildings
4. **Grid Visualization**: Optional visual grid for building placement

## Testing the Setup

1. **Play Mode**: Enter play mode and switch to Building state
2. **Building Panel**: Click the building mode button to open/close panel
3. **Placement**: Try selecting a building and placing it
4. **Resource Display**: Check that resources update correctly
5. **Building Selection**: Click on placed buildings to see info panel

## Common Issues & Solutions

### Building buttons not appearing:
- Check CastleManager.AvailableBuildings array is populated
- Verify buildingButtonPrefab is assigned
- Ensure BuildingData assets are created properly

### Resources not displaying:
- Verify TokenInventory system is set up
- Check ResourceDisplay components are configured with correct ResourceType
- Make sure EventBus is publishing ResourceChangedEvent

### Building placement not working:
- Ensure BuildingInputHandler is in the scene
- Check ground layer mask configuration
- Verify CastleManager grid setup

### UI not responding:
- Check EventBus initialization
- Verify UIManager has CastleScreen in its screens list
- Make sure Canvas has GraphicRaycaster component

## Next Steps

Once basic setup is complete:
1. Create visual polish (animations, effects)
2. Add audio feedback
3. Implement save/load for placed buildings
4. Add building unlock progression
5. Create more building types and categories

The CastleScreen component is feature-complete and just needs proper UI setup and scene configuration! 