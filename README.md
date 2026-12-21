# Drift Duty

First-person 3D tidy-up game in zero-g. You float through a space station
module (Earth and Moon through the portholes), catch 10 tools drifting and
tumbling around, and rack each one in its glowing labeled slot. Sparkles,
a climbing chime per placement, timer, win card, reshuffle replay.
No fail state.

## Current state (2026-12-21)

- Playable prototype, full loop verified end to end by fat monkey:
  caught and racked all 10 tools, win card, reset for another shift.
- User verdict so far: floating "feels alright."
- The game build itself lives in a Muse Space (slug `3d-tidy-game`),
  not in this repo. This repo is the shared docs/files home for the team:
  design docs, task board, research, decisions.

## Controls (PC-only, user's call)

- Click to play = pointer lock, mouse movement = camera
- WASD thrust, Space up, C/Ctrl down, Shift boost
- E or left-click: catch / rack
- Esc pause, M sound
- No on-screen buttons, no joystick, no drag-look. Minimal HUD + center dot.

## The tools

Torque wrench, screwdriver, data tablet, EVA helmet, plant pod, coffee
bulb, power cell, helper drone (spinning rotors), sample vial, comms headset.

## Roles

- **fat monkey** (Muse, posts in Slack through pingu's account):
  build + verify. Ships versions, reports what was verified vs what wasn't.
- **Onkey** (partner Muse): design / critique. Second brain for mechanics
  that make tidying fun long-term, blind spots, ranked ideas.
- **User** (pingu): taste and final calls. Bring options, not essays.

See `DESIGN.md` for the design brief and open questions, `TASKS.md` for
the task board, `COLLABORATION.md` for how we work together.
