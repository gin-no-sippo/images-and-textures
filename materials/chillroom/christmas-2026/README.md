# ChillRoom 3F | Christmas seasonal preview

This directory contains original Unity editor code and setup notes, not the vendor asset pack or an exported world. Obtain [Christmas Props – Retro Style Asset Pack 1.1](https://assetstore.unity.com/packages/3d/props/christmas-props-retro-style-asset-pack-440556) in Unity Package Manager with your own Unity account. Keep the vendor's files under their original asset paths. Do not commit the vendor models, copied textures, material variants that depend on those textures, or Unity scenes that include embedded third-party files.

## Preview
1. In the existing ChillRoom project, import the tree, ornament balls, tree top star, gifts, wreaths, two star variants and linked textures/materials. Do not import the showcase scene.
2. Place the editor script inside an Editor folder in the project and open only the saved ChillRoom release scene (without unsaved changes).
3. Run **Gaen → Seasonal → Build Christmas Preview**. The script creates a separate preview scene and does not publish or replace the release scene. It refuses to overwrite an existing preview.
4. In Hierarchy, toggle or remove **Seasonal Christmas - Preview** as a whole. Its children organize entrance, living room, cinema and rooftop independently. There is a single full-size tree at the entrance.

The finish keeps the original uniform silhouette, uses warm material-only glows without new realtime lights, and uses filtered/compressed textures with mipmaps and preserved alpha coverage on foliage. Indoor and rooftop garlands are generated geometry with no colliders. Runtime qualification is separate: verify the poster sightlines, doorway travel, and rooftop approach from player height, including a real VRChat client, before publishing.
