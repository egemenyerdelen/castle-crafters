# CastleScreen Quick Start Guide

## ✅ What's Already Working
Your CastleScreen component is **fully implemented and ready to use!** All the core systems are in place:

- ✅ CastleManager (building placement system)
- ✅ UIScreen base class
- ✅ EventBus system
- ✅ ResourceDisplay component  
- ✅ BuildingData ScriptableObjects
- ✅ GameState management
- ✅ All event handlers and UI logic

## 🚀 Quick Setup (5 minutes)

### Step 1: Create the UI Canvas
1. In your Castle scene, create a new Canvas
2. Add the `CastleScreen` script to the Canvas
3. Set the Canvas to "Screen Space - Overlay"

### Step 2: Build the UI Hierarchy
Create this structure under your Canvas:

```
CastleScreen Canvas
├── Navigation Panel
│   ├── BackButton (Button with Text "← Back")
│   └── PlayButton (Button with Text "Start Game")
├── Header
│   ├── Castle Info
│   │   ├── CastleLevelText (TextMeshPro - "Castle Level 1")
│   │   ├── CastleProgressSlider (Slider)
│   │   └── PopulationText (TextMeshPro - "Population: 0")
│   └── Resources
│       ├── Wood (Instantiate PREF_ResourceDisplay, set type to Wood)
│       ├── Stone (Instantiate PREF_ResourceDisplay, set type to Stone)
│       └── Gold (Instantiate PREF_ResourceDisplay, set type to Gold)
├── BuildingPanel (GameObject, start inactive)
│   ├── BuildModeButton (Button with Text "Build")
│   └── ScrollView
│       └── Content (Transform - this is your buildingGrid)
├── BuildingInfoPanel (GameObject, start inactive)
│   ├── BuildingNameText (TextMeshPro)
│   ├── BuildingDescriptionText (TextMeshPro)
│   ├── UpgradeButton (Button with Text "Upgrade")
│   └── SellButton (Button with Text "Sell")
└── PlacementControls (GameObject, start inactive)
    ├── ConfirmButton (Button with Text "✓ Place")
    └── CancelButton (Button with Text "✗ Cancel")
```

### Step 3: Create Building Button Prefab
1. Create a simple UI Button
2. Add child Image (for icon) and TextMeshPro (for name)
3. Optionally add `BuildingButton` script
4. Save as prefab

### Step 4: Connect Components in Inspector
Drag the UI elements to the CastleScreen script fields:

**Navigation:**
- `backButton` → Back Button
- `playButton` → Play Button

**Building Panel:**
- `buildingPanel` → BuildingPanel GameObject
- `buildingModeButton` → BuildModeButton
- `buildingGrid` → ScrollView/Content Transform
- `buildingButtonPrefab` → Your building button prefab

**Castle Info:**
- `castleLevelText` → CastleLevelText
- `castleProgressSlider` → CastleProgressSlider  
- `populationText` → PopulationText

**Resources:**
- `resourceDisplays` → Array with your 3 ResourceDisplay components

**Building Info:**
- `buildingInfoPanel` → BuildingInfoPanel GameObject
- `buildingNameText` → BuildingNameText
- `buildingDescriptionText` → BuildingDescriptionText
- `upgradeBuildingButton` → UpgradeButton
- `sellBuildingButton` → SellButton

**Placement:**
- `placementControls` → PlacementControls GameObject
- `confirmPlacementButton` → ConfirmButton
- `cancelPlacementButton` → CancelButton

### Step 5: Scene Setup
1. **Add CastleManager:** Create empty GameObject, add `CastleManager` script
2. **Add GameManager:** Create empty GameObject, add `GameManager` script  
3. **Add UIManager:** Add to an existing UI GameObject if you have one
4. **Create BuildingData:** Right-click → Create → Castle Crafters → Buildings → Building Data

### Step 6: Configure CastleManager
In the CastleManager inspector:
- Set `castleGridSize` (e.g., 20x20)
- Set `cellSize` (e.g., 1.0)
- Assign `castleParent` (empty GameObject to hold buildings)
- Add your BuildingData assets to `availableBuildings` array

## 🎯 Test It!

1. **Play Mode:** Enter play mode
2. **Switch State:** Use GameManager to change to Building state (or press Castle button in main menu)  
3. **Open Building Panel:** Click the "Build" button
4. **Place Buildings:** Select a building and try placing it
5. **View Resources:** Check that resource displays show current amounts

## 🔧 Common Issues & Fixes

### "Building buttons not showing"
- Check CastleManager.availableBuildings has BuildingData assets
- Verify buildingButtonPrefab is assigned
- Make sure BuildingData assets have proper IDs

### "Resources not updating"
- Ensure TokenInventory instance exists in scene
- Check ResourceDisplay components have correct ResourceType set
- Verify EventBus is publishing ResourceChangedEvent

### "UI not responding"
- Check UIManager has CastleScreen in screens list
- Verify Canvas has GraphicRaycaster component
- Make sure EventBus is initialized (GameManager does this)

### "Building placement not working"
- Add BuildingInputHandler script to scene
- Check Camera.main exists and is tagged properly
- Verify ground layer for placement detection

## 🎨 Customize

Once basic setup works:
- Style your UI with custom sprites and colors
- Add building unlock progression
- Create more building types
- Add visual effects and animations
- Implement building benefits/rewards

## 💡 Pro Tips

1. **Start Simple:** Get basic placement working before adding fancy features
2. **Use Existing Prefabs:** The PREF_ResourceDisplay already exists - use it!
3. **Test in Editor:** Use the GameManager debug methods to quickly switch states
4. **Check Console:** The system has extensive debug logging to help troubleshoot

Your CastleScreen is production-ready! Just needs UI setup and scene configuration. 🎉 