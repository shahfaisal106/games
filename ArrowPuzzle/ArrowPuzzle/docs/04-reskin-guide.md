# Reskin Guide (from `Document.pdf`)

## Sprite locations
- Primary art folder: `Assets/Images/`

## Safe replace workflow
1. Replace sprites **in the same folder** and keep the **same filename** (to keep prefab references intact).
2. Keep proportions similar to the originals to avoid scaling issues.
3. If alignment looks wrong, fix sprite pivot:
   - Select sprite → **Sprite Editor** → set pivot → **Apply**

## Recommended sprite import settings
- **Texture Type**: Sprite (2D and UI)
- **Sprite Mode**: Single
- **Pixels Per Unit**: 100 (or match original)
- **Mesh Type**: Tight
- **Alpha is Transparency**: enabled
- **Read/Write**: disabled (performance)
- **Filter Mode**: Bilinear
- **Wrap Mode**: Clamp
- **Max Size**: 2048
- **Format**: RGBA 32-bit or Automatic

## Test
- Open **`Game`** scene
- Press **Play**
- Load a few levels and verify: head alignment, body tiling, tail turns

