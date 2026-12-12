# Motion Arcade

**A VR arcade for PC VR, built in Unity 6 with the XR Interaction Toolkit and OpenXR.**

Walk around a neon arcade hall and play five full-body machines: basketball, darts, whack-a-mole, buzz wire and air hockey against a robot. Every game is played with real arm movement: throwing, reaching high and low, crossing the body and keeping a steady hand.

[![The arcade hall from the entrance: the five games, the blue play circles and the machines along the walls](docs/media/hall_start.jpg)](https://youtu.be/sX35RC-0hFA)

▶ **[Watch the showcase](https://youtu.be/sX35RC-0hFA)**

<table>
  <tr>
    <th width="50%">Basketball</th>
    <th width="50%">Darts</th>
  </tr>
  <tr>
    <td><img src="docs/media/basketball.gif" alt="Basketball: throwing balls into the hoop, +1 for each basket" width="100%"></td>
    <td><img src="docs/media/darts.gif" alt="Darts: throwing at the board" width="100%"></td>
  </tr>
  <tr>
    <th>Whack-a-mole</th>
    <th>Buzz wire</th>
  </tr>
  <tr>
    <td><img src="docs/media/whack.gif" alt="Whack-a-mole: two hammers, a +1 for each mole hit" width="100%"></td>
    <td><img src="docs/media/buzzwire.gif" alt="Buzz wire: guiding the ring along the wire" width="100%"></td>
  </tr>
  <tr>
    <th>Air hockey</th>
    <th>The hall</th>
  </tr>
  <tr>
    <td><img src="docs/media/airhockey.gif" alt="Air hockey against the robot" width="100%"></td>
    <td><img src="docs/media/arcade.gif" alt="Entering the hall from the welcome screen and walking past the games" width="100%"></td>
  </tr>
</table>

---

## The games

| Game | How it plays |
|---|---|
| **Basketball** | A pop-a-shot machine with four modes: **Classic** (60 s, 2 points a basket, double in the last 10 s), **10 in 30**, **5 in a row** (a miss starts the count again) and **3 swishes** (clean baskets that touch neither the rim nor the board). |
| **Darts** | **Around the Clock** on a regulation board: hit 1, then 2, up to 20, then the bull, in 90 seconds. Darts that stick return to the holder on their own. |
| **Whack-a-mole** | Eight holes on an arc around the player, at two heights, with a mallet in each hand. More moles come up at once as the round goes on, and red moles cost points. |
| **Buzz wire** | Guide a ring along a wire without touching it, in 30 seconds. Three tracks; the last one reaches above the head, down to the knees and across the body. Score = progress minus 3 per touch. |
| **Air hockey** | First to 7 against a robot opponent, on Easy, Normal or Hard. |

**The hall.** The welcome screen explains the controls. After GET IN the player walks or teleports around the hall; the playable games have a glowing blue circle in front of them. Standing on a circle shows the game's panel, PLAY fades into the game, and every game keeps a best score. The menu button pauses at any time (resume, settings, leave the game). Each game has its own music, which fades in when the player steps up to it.

![The hall from above](docs/media/hall_corner.jpg)

## What is worth looking at

**Throwing and physics**
- **Release speed from the hand, not an average.** XRI's default throw averages the last 0.25 s, which released balls at about half the real speed. `ControllerThrow` fits lines over 30 ms windows of the controller's last 0.1 s and uses the hand's peak speed. It was tuned from a throw recorder (`Diagnostics/ThrowRecorder`) that logged every test throw to CSV: object, controller and device velocity, release timing, and where the throw would have crossed the rim or the board.
- **Basketball.** The rim is a torus collider on a spring, the net is a Verlet cloth that reacts to the ball, and a basket counts when the ball's centre crosses the rim plane downward inside the ring. Touching the rim or the board is tracked per throw, which is what separates a swish from a basket. A light aim assist bends the throw toward the hoop while keeping its arc.
- **Darts.** The board uses regulation ring sizes and segment order. In flight the dart turns to face its velocity, a ray one step ahead of the tip finds the board, and it sticks only within an angle and speed limit; otherwise it bounces off.
- **Air hockey.** The table runs its own 2D physics in substeps, so a fast puck still hits the mallets instead of passing through them. The robot moves an acceleration-limited "hand" and predicts where the puck is going. Before each strike it simulates up to 15 shots (straight, and off either wall) with the same physics against where your mallet stands, and picks the one that scores and is hardest to reach, also allowing for the error it expects in its own aim. It then drives at the exact contact point behind the puck, correcting for the puck's own movement. The three levels differ in reaction time, speed, how many shots it considers, shot power and accuracy.

**Interaction**
- **Buzz wire contact without colliders.** The wire is a spline. Each frame the nearest point on the wire is moved into the ring's space and tested against the ring as a torus, so the thin wire and the ring touch exactly when they look like they do, without the unstable contacts of colliders on an object moved by the hand.
- **Whack-a-mole strikes** count only when the mallet head moves into the hole faster than 1 m/s, so resting the mallet on a mole does nothing.
- **The player's body.** `BodyCollision` keeps the body capsule under the head, so walking into a machine in the real room pushes the player back out of it, and the feet stay on the floor when leaning over a table.
- **Rules from play-testing on the headset**: near-only grabs at fixed grip points, objects locked until START, panels that stay in view during a round, and loud feedback for failures (buzz, red flash, haptics).

**Structure**
- One `Hub` scene holds the hall and the XR rig. Each game is its own scene, loaded additively at startup and placed in the hall. `StationPresence` decides when the player is at a game (panel, music, leaving mid-round), and `GameStation` is the shared round flow (intro, countdown, playing, results, best score).
- Game rules are plain C# classes (`BasketballChallenge`, `DartScoring`, `WhackRules`, `WireRules`, `HockeyPhysics`, `HockeyShots`, `HockeyAI`, `HockeyMatch`) covered by **221 EditMode tests**, together with checks of the scene wiring.
- A spectator camera gives the recording a wider, smoothed view of what the player sees.

## Built with

| | |
|---|---|
| Engine | Unity 6000.3.4f1, Universal Render Pipeline 17.3 |
| XR | XR Interaction Toolkit 3.3.2, OpenXR 1.18, Input System 1.17, Splines |
| Tested on | PlayStation VR2 with the PC adapter, through SteamVR |
| Audio | Music and many sound effects generated with ElevenLabs |

An Android (Meta Quest) build target is configured, but the game has only been played on PS VR2.

## Running it

1. Open the project in **Unity 6000.3.4f1**.
2. Open `Assets/Scenes/Hub.unity` and press Play. The five game scenes load on their own.
3. **With a headset:** any OpenXR headset running through SteamVR should work; the project was played on PS VR2.
   **Without a headset:** the XR Interaction Simulator starts automatically (mouse and keyboard).

### Controls

| Action | Controller |
|---|---|
| Walk / turn | Left stick / right stick |
| Teleport | Push the right stick forward |
| Grab (ball, dart, mallet, wand, hockey mallet) | Grip or trigger |
| Press buttons on the panels | Point and pull the trigger |
| Pause menu | Menu button |

## Project layout

```
Assets/Scripts/
  Core/         round flow, scene loading, game presence, fade, spectator camera
  Games/        one folder per game: rules, objects and the game controller
  Interaction/  throwing, grabbing, the player's body, locomotion lock
  Arcade/       hall dressing: attract screens, chase lights, hall music
  Feedback/     music playlists, haptics, impact and surface sounds
  UI/           welcome and pause menus, score boards, sliders
  Diagnostics/  throw recorder, GC probe
Assets/Editor/  air hockey table builder, arcade prop baker, build menu
Assets/Tests/   EditMode tests
CREDITS.md      every third-party model, with licences
```

## Credits

The arcade machines and the basketball are CC BY models from Sketchfab, listed with their authors in [CREDITS.md](CREDITS.md). The air hockey table and the attract screens on the cabinets were made in code for this project. Music and many of the sound effects were generated with [ElevenLabs](https://elevenlabs.io).
