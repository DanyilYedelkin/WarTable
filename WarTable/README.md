# War Table

A vertical slice of the client UI for a mobile 4X strategy game: a world map with 520 locations, armies on the move, and an interface that stays responsive on a bad network. Unity 6, C#, uGUI.

The loop is complete: pick a target, gather an army, send it, read the battle report, see the map change.

## Run it

1. Open the project in Unity 6000.3 or newer. If Unity offers to enable the Input System backend, agree and let it restart.
2. Run **War Table / Build Project** from the menu. It creates the sprites, prefabs and scene.
3. Press Play.

Touch or mouse: drag, pinch or scroll, tap. Gamepad: left stick or D-pad moves the focus, right stick pans the map, triggers zoom, X selects the location under the reticle, B goes back.

## Try to break it

The signal button in the bottom left corner opens **Net Lab**: disconnect, up to 1.5 s of latency, up to 60% packet loss.

- Send an army with high latency. The march appears at once and is confirmed later.
- Disconnect, send an army, reconnect. The order goes out by itself, exactly once.
- Disconnect while an army is on its way. The battle still happens, and the report arrives after reconnecting.

## How it is built

| Assembly | Contents |
|---|---|
| `WarTable.Core` | Rules, client state, fake server, camera math, marker clustering. No reference to UnityEngine. |
| `WarTable.UI` | Views (MonoBehaviours without game logic) and presenters (plain C#). |
| `WarTable.Editor` | Generator for art, prefabs and the scene; UI validator. |
| `WarTable.Tests` | Core tests. They run in Unity and with plain `dotnet test`. |

`AppRoot` creates everything and owns the main update loop, so the order of updates is explicit.

### Optimistic updates without undo code

The client keeps the last confirmed server state and a list of orders still in flight. What the player sees is always computed from those two. A rejected order leaves the list, and the screen is correct again: there is nothing to roll back by hand.

Every order carries a key made by the client. The server remembers processed keys, so a retry is answered but not executed again. When retries run out, the client does not assume failure, because the server may have accepted the order and only the answer was lost. It asks for a snapshot and lets the server decide. Messages are numbered, and a gap in the numbers also triggers a snapshot.

### Map

- The terrain is one quad whose UV window moves.
- Panning moves one container. Marker positions change only with the zoom.
- Clusters are anchored to world cells and stepped zoom levels, so they do not flicker while panning.
- The map has one raycast target. Taps are resolved by distance.

### UI

- One canvas per screen, so a ticking timer does not rebuild the others. Hidden screens switch off their canvas.
- No layout groups: placement uses anchors only.
- Portrait and landscape are two authored placements of the same prefab.
- Timers and counters are formatted into reused char arrays.
- `ScreenStack` returns gamepad focus to where it was.

### Prefabs from code

The generator assigns references to `internal` fields directly instead of looking them up by name. A renamed field is a compile error, not an empty slot found by QA.

**War Table / Validate UI** checks prefabs for needless raycast targets, empty references, missing scripts, hard-coded text, unknown localization keys and touch targets that are too small. The same check runs as a test.

## Trade-offs

- **The generator owns the `Generated` folder.** Manual edits to those prefabs are lost on the next run. This suits a one-person demo. In a team with UI artists, prefabs would be authored by hand and the validator would stay.
- **Every message carries the full player state.** It is small here, and it removes the "missed one delta" kind of bug. A bigger state would need deltas with the same numbering.
- **Client and server share one clock.** A real server needs an estimated clock offset for march timers.
- **uGUI, not UI Toolkit.** Hundreds of moving, animated markers are the main load, and uGUI is the better-known tool for that.

## Not included yet

Alliance, chat, sound, a second language, saved progress, addressable assets.
