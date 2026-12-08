# 2D interaction sample

`GazeWorldMarker2D` moves an object to the position reported by
`GazeWorldPointer2D`. It shows at a glance where the 2D gaze estimate lands
compared with what you are actually looking at.

## Setup

1. `GameObject ▸ Talon Gaze Bridge ▸ Talon Gaze Rig` for the gaze source (or
   `Mouse Gaze Rig` to work without the tracker).
2. `GameObject ▸ Talon Gaze Bridge ▸ Gaze World Pointer 2D`. Leave
   `Source Camera` empty to use `Camera.main`. Sprites can sit at any z; each
   collider is tested at its own depth. `Fallback Plane Z` only sets where the
   marker goes when nothing is hit.
3. Make a small marker, for example a sprite scaled down to 0.2 with no
   collider (so it cannot become the hit itself), and add `GazeWorldMarker2D`
   to it.
4. Give some sprites a 2D collider (`BoxCollider2D`, `CircleCollider2D`, …) to
   look at. The collider's name appears under "2D" in
   `Window ▸ Talon Gaze Monitor`.

Set `Layer Mask` on the pointer to exclude colliders the gaze should ignore,
and turn on `Include Triggers` to hit trigger colliders.

## Limitations
- When colliders overlap on screen, the one nearest the camera along the gaze
  ray wins. Sorting layers and order in layer are not considered, and
  colliders at the same z have no defined order. Use `Layer Mask` to keep
  background colliders out of the query.
