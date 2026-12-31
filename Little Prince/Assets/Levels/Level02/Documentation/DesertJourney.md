# Desert journey

Scene: `Assets/Levels/Level02/Scenes/Level02.unity`. The previous scene as it existed before the journey update was copied to `Level02_before_journey.unity`; the two unused old segments also remain disabled in the scene.

Five checkpoints start segments at x=0, 60, 120, 180, and 240. A checkpoint saves once both travellers have reached it.

1. Prince stands under the dune; Fox jumps onto his head and double-jumps to the high paw plate. A ramp unfolds (it can be jumped through from below) and locks when Prince reaches the top.
2. Both stand left of the sandstone block and hold right. The 6.5-unit-wide block slides into the 21-unit-wide pit (local x=27..48) and sinks straight down against the near wall, so pushers stay on the near bank. Prince glides and Fox double-jumps from the settled block to the flat far bank. The previous raised rock on the far bank is removed. The widened gap prevents direct double jumps from either the near bank or the unmoved stone.
3. Both climb the sand steps to the rock with the buried paw plate. Prince digs it out with E; Fox holds it to open the gate. Prince crosses and climbs to the lever ledge, pulls the lever with E, and Fox follows.
4. One traveller holds E or J at the windmill until the sandstorm clears. The cloth bridge spans only to a pillar in the pit; from the pillar Prince glides (Fox double-jumps) to the flat far bank. The old horizontal raised stone on that bank is removed. The bridge stays once the first traveller reaches the far side.
5. Prince holds E at the ground sundial while Fox double-jumps onto the floating ledge and holds J at the high sundial, for 1.5 seconds. The entrance is released; both travellers walk through the pyramid portal and behind its near-side stones before the ending begins.

The sand pits return the players to their last checkpoint. Resetting a checkpoint reinstantiates the relevant segment prefabs and their mechanisms.

The windmill’s bridge supports, central pillar and adjoining sandy banks are painted together in `WindBlendedBanks.png`. It refines `WindIntegratedRock.png` using a transparent Unity render of the rockwork and bank edges, plus an authorized in-game screenshot. The formerly abrupt vertical bank joins now use continuous sandstone faces and rounded sand lips. Native Unity mesh fitting keeps both walking lips at y=0, embeds the left wooden bridge post into its rock shoulder and retains the pillar landing at y=1.6. The material feathers only the outer and lower overlaps into the original bank texture, while retaining transparent hollows beneath the bridge and beyond the pillar. The original PNG, full prompt and media receipt are stored beside the asset.

The connected foundation continues down to y=-40 and adds no colliders. The original bridge, 3-unit-wide pillar landing, flat far bank and sandstorm behavior are retained; the removed right-hand raised block stays absent. `Connect Windmill Rock Foundations` reapplies the art, and the terrain/cliff, wind-storm and journey builders retain it. Earlier individual foundation and pillar generations remain as source history.

The bridge material hides its old lower-corner stone footings when integrated artwork is available. A narrow foreground pass reuses the fitted bank mesh and existing painted texture to overlap each wooden post toe by 0.12/0.14 units, with soft local contact shadows. The lower timber darkens gently into this burial line while the upper timber and cloth retain their colors. Renderer alpha remains controlled by the sandstorm. The foreground ground pass has no colliders and is recreated with the foundation, so it survives checkpoint resets and rebuilding without duplicate layers or new road debris.

The pit sand uses the original painted mound with a shared smooth color grade for its surface, rim drifts and depth. Its lower fill fades to the same sand color without repeating image rows. A fitted surface raises the sand beneath the entire settled stone footprint to its underside, retaining the existing stone landing height and crossing geometry.

The deep sand reuses an opaque region of that same painted texture at broad and fine world-space scales, with subdued color variation and grain. Sparse, partly buried pebble fragments add depth below the mound without adding footholds or changing collision. The surface/depth blend keeps these details continuous across the old mound foot.

Subsurface fragments are small, sparse clusters with their lower halves buried and their exposed edges fading into the sand. Their material softly shades the sand underneath, retaining its existing color and texture rather than drawing contrasting brown stones over it. The fine grain is smaller and quieter than the broad sand shading.

The depth and drift-foot color is matched to the painted slope's warm midtone (247/197/119 sRGB), rather than its brightest yellow. The original painted highlights and shadows remain; the midtone transition carries farther down into the sand body.

The painted-to-depth transition spans a wider portion of the mound, with a smooth easing curve and slight variation taken from the same world-space sand texture. This softens the boundary without a straight cutoff; the small shoreline drifts also fade more gently at their feet.

The stone-pushing pit uses low sand drifts at the rims and embedded rubble below the cliff lips to soften its sand/ground joins. No loose surface stones are added to its right bank. `Refine Cooperative Stone Pit` reapplies the layout. It retains its sand-mound crest, with an opaque continuation of its existing sand texture down to y=-40 behind the cliff faces. `Extend Pit Sand Downward` reapplies this visual fill; it adds no collision and leaves the quicksand reset trigger unchanged.

Exposed ground sides use weathered sandstone silhouettes and narrow shaded side faces. Loose decorative pebble clusters have been removed from the walking paths and are no longer generated at the rims. Their smaller protrusions have rounded corners rather than sharp zigzag points; the edge shading is thinner and softer. The upper walking lips and continuous segment joins retain their authored spans. The cliff contours reuse the existing `GroundUnified.png`; no new art generation is involved. The isolated stones in `FloatingPlatform.png` remain available for the pyramid surroundings. `Shape Natural Cliff Edges` (`Editor/Level02CliffEdges.cs`) reapplies the meshes and details without changing ground colliders or jump distances. The terrain pass and journey detail builder also reapply it.

The buried-plate gate uses Level01's split arch. The final pyramid has no mechanism door: its original right-side stones are drawn on the Player foreground layer, with the rest behind the travellers and an interior shadow behind the portal. The sundials release a stationary entrance threshold; neither the pyramid nor the characters fade or move vertically. Both travellers must be inside before the ending begins.

The pyramid sits among broad rear dunes, low sand drifts against its outer foundations, two half-buried masonry fragments and small stone clusters. `Dress Pyramid Surroundings` reapplies the layout using the existing sand and pebble artwork. The dressing has no colliders, leaves the portal clear and is saved in the final section prefab so it also returns after a checkpoint reset.

Editor tools (`Tools/Little Prince/Level02`):
- `Apply Terrain Pass` (`Editor/Level02TerrainPass.cs`) adds the raised ground, moves the plate, lever and Fox's sundial, and updates the section hints. It can be run again safely.
- `Run Continuous Walkthrough` plays the whole route with keyboard input, without teleporting, and writes `/private/tmp/lp-level02-walkthrough.txt` plus screenshots.
- `Play Level Directly` starts Level02 without going through the main menu.

New sprites were generated with built-in image_gen; `Assets/Levels/Level02/Art/Journey/GenerationPrompt.txt` records prompts and reference artwork.
