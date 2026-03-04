# Levels & Level Editor (from `Document.pdf`)

## Where levels are stored
- Levels are saved as JSON files in:
  - `Assets/Resources/JsonLevels/`

## Open the editor
- Unity top menu: **Tool → Level Editor**

## Modes
- **Grid View**: visual level preview/layout
- **Tree View**: structural view (if available)

## Load an existing level
- Use the **Level** dropdown (e.g., `lv1`, `lv5`, `lv10`…)
- Use prev/next buttons to move between levels

## Edit mode
- Click **Edit Level**
- Typical editable fields:
  - Level name
  - Grid size (Width/Height) up to 100×100
  - Time limit
  - Paint tools and quick actions

## Paint tools (as documented)
- **Snake** (choose color 1–32)
  - `H` = head, `T` = tail segments
- **Arrow**
- **Blocker**: solid obstacle
- **Hole**: trap tile
- **Portal**: teleport tile (implementation-specific)
- **Eraser**

## Quick actions
- Clear all arrows / blockers / holes / portals

## Save
- Click **Save** to write the JSON file into `Assets/Resources/JsonLevels/`

