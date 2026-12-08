# 2D interaction sample

`GazeWorldMarker2D` moves an object to the position reported by
`GazeWorldPointer2D`. It shows at a glance where the 2D gaze estimate lands
compared with what you are actually looking at.

## Setup

1. `GameObject ▸ Talon Gaze Bridge ▸ Talon Gaze Rig` for the gaze source (or
   `Mouse Gaze Rig` to work without the tracker).
2. `GameObject ▸ Talon Gaze Bridge ▸ Gaze World Pointer 2D`. Leave
   `Source Camera` empty to use `Camera.main`, and set `Plane Z` to the z your
   sprites sit at (0 by default).
3. Make a small marker, for example a sprite scaled down to 0.2 with no
   collider (so it cannot become the hit itself), and add `GazeWorldMarker2D`
   to it.
4. Give some sprites a 2D collider (`BoxCollider2D`, `CircleCollider2D`, …) to
   look at. The collider's name appears under "2D" in
   `Window ▸ Talon Gaze Monitor`.

Set `Layer Mask` on the pointer to exclude colliders the gaze should ignore,
and turn on `Include Triggers` to hit trigger colliders.

## Limitations
- When colliders overlap, the pointer reports the first one Physics2D returns,
  which is not necessarily the sprite drawn on top. Use `Layer Mask` to keep
  background colliders out of the query.
- With a perspective camera the position is where the gaze ray meets the
  `Plane Z` plane. Colliders at other depths are tested at that x, y, not where
  the ray would cross their own depth.
