# Gilla Unleashed

A modded, GILLA-style VR horror game for Meta Quest and PC VR. You play as a gorilla and move with arm locomotion.
Every model, map and monster is original low-poly art made for this game. Nothing is taken from GILLA.

The mod menus are part of the game itself. They only work inside Gilla Unleashed and are not cheats for any other game.

## Stage 3 (new)

All four high-level free menus now work. None of them need extra buttons.

| Menu | Level | Mods |
|---|---|---|
| Static | 10 | **Monster ESP:** monsters glow red through walls · **Slow Monsters:** half speed · **Static Cloak:** you vanish for 1.5 s when a monster gets within 3 m (10 s cooldown) |
| Nova | 18 | **Moon Jump:** huge launches · **Zero Gravity:** float freely · **Star Trail:** sparkles behind you |
| Venom | 28 | **Sticky Hands:** your hands grip much harder · **Wall Climb:** pushing off a wall carries you up without falling · **Toxic Trail:** slime puddles that slow monsters |
| Abyss | 40 | **Ghost Mode:** monsters can't see or hear you · **Freeze Monsters:** every monster stops · **Abyss Portal:** two linked portals, one in front of you and one in the lobby |

Ghost Mode and Freeze Monsters pause survival XP, so they can't be used to farm it.

**Smarter monsters:**
- **Sight:** a monster needs a clear line to your head. You can hide behind crates, trees and the shed.
- **Hearing:** moving fast makes noise, and monsters go to where they heard you. Echo is blind but hears from 30 m away.
- **Memory:** a monster searches your last known spot for about 4 seconds, then goes back to wandering.
- **Climbing:** most monsters climb up after you if you stand on something. Bonejaw and Mimic Crate can't climb. Ember Wisp flies up to you.

## Stage 2

- **Icarus Menu (unlocks at level 5).** All six mods work:

  | Mod | What it does | VR control | Desktop test |
  |---|---|---|---|
  | Fly | Fly the way your left hand points | Hold left trigger | Hold F |
  | Low Gravity | You fall slowly | Always on | Always on |
  | Night Vision | Fog thins and the dark brightens | Always on | Always on |
  | Wing Trails | Glowing trails off both hands | Always on | Always on |
  | Rainbow Monke | Your fur cycles through the rainbow | Always on | Always on |
  | TP Gun | Shows a laser and target; teleports you on release | Hold right trigger, release | Hold T, release |

- **Gorilla avatar.** You now have a body (head, torso and stretchy arms) that follows your head and hands. You don't see it yourself, but the mirror does, and other players will once multiplayer arrives.
- **Mirror & Wardrobe (lobby, front left).** Wear any bundle you've claimed. Each bundle has a hat or mask plus its own fur colour.
- **Daily quests (board next to the level board).** You get 3 new quests every day, such as grabbing loot, surviving, escaping the Monster Area, arm launches, platforms, flying and using the TP Gun. Touch **CLAIM** when one is done to collect bonus XP.

## Stage 1

- **Arm movement:** push off surfaces with your hands to move, and let go mid-swing to launch.
- **X button:** opens the mod menu above your left hand. Press its buttons with your right hand.
- **Lobby:** a campfire, a level board, rocks and walls to climb, and signposts to each area.
- **Monster Area (north):** pick a custom monster at the gate panel, then press **SUMMON**. If it catches you, you go back to the lobby.
  - The 8 monsters are Gloomclaw, Static Twins, Long Legs Larry, Bonejaw, Ember Wisp, Mimic Crate, Hollow Mascot and Echo.
  - In Stage 1, Echo hunts by the noise you make moving. Hunting by voice comes with multiplayer.
- **XP:** you earn it by surviving while monsters hunt you (stronger monsters give more XP per second) and by grabbing glowing loot (+25 XP).
- **Free Bundles (east):** every bundle is free. Touch **CLAIM FREE** to get it.
- **Mod Menu Hall (west):** free menus unlock by level. The grind is slow on purpose.

  | Menu | Level |
  |---|---|
  | Blue | 1 |
  | Icarus | 5 |
  | Static | 10 |
  | Nova | 18 |
  | Venom | 28 |
  | Abyss | 40 |

- **Paid Vault (south):** the Crown, Omega, Phantom and Titan menus. In Stage 1 these are free **test purchases**, so you can try the flow.
- **Blue Menu mods that work now:**
  - **Speed Boost:** bigger launches.
  - **Platforms:** hold grip to make a platform under that hand.
  - **Long Arms:** longer reach on every swing.
- Progress saves on the device.

Mods planned for later stages show **(STAGE N)** in the menu.

## Setup

1. Install **Unity 2022.3 LTS** with **Android Build Support** (needed for Quest).
2. In Unity Hub, click **Add project from disk** and choose this folder. Unity downloads the packages when the project opens.
3. Go to **Edit > Project Settings > Player > Other Settings** and set **Active Input Handling** to **Both**.
4. Go to **Edit > Project Settings > XR Plug-in Management**:
   - On the **PC** tab, tick **OpenXR**.
   - On the **Android** tab, tick **OpenXR** and the **Meta Quest** feature group.
5. Under **OpenXR**, add the **Oculus Touch Controller Profile** for both PC and Android.
6. Open any scene (the default SampleScene is fine) and press **Play**. The whole game builds itself at runtime, and the scene's own camera and lights are switched off automatically.
7. To build for Quest:
   - Go to **File > Build Settings**, choose **Android**, and add the open scene.
   - Under **Player > Other Settings**, set **Minimum API Level** to **29** or higher.
   - Click **Build And Run** with your Quest plugged in.

### Testing without a headset

Press Play with no headset connected to use desktop test mode:

| Key | Action |
|---|---|
| WASD | Walk |
| Hold right mouse | Look around |
| Space | Jump |
| Left click | Press the button you're looking at |
| X | Open the mod menu |
| Q / E | Platforms (left / right hand) |
| F | Fly (Icarus) |
| T | Aim the TP Gun, release to teleport (Icarus) |

## Code layout

```
Assets/GillaUnleashed/Scripts
  GameRoot.cs            starts the game automatically and builds everything
  Core/Catalog.cs        every menu, mod, monster and bundle (edit this to add content)
  Core/Progress.cs       level, XP, owned menus, mod toggles (PlayerPrefs)
  Core/Quests.cs         daily quests
  Core/Store.cs          paid store (TestStore now; Meta and Steam later)
  Core/VRInput.cs        headset and controller input through Unity XR
  Core/LP.cs             low-poly shape, text and material helpers
  Player/GorillaMovement.cs  arm locomotion
  Player/PlayerRig.cs    head, hands, body, desktop test mode
  Player/Interact.cs     touch buttons and desktop clicking
  Player/Avatar.cs       your gorilla body and worn cosmetics
  Player/Hud.cs          messages in front of your face
  Mods/ModMenu.cs        the X menu
  Mods/ModRunner.cs      applies the active mods
  Mods/Effects.cs        slime trail, star sparkles, abyss portals
  Shaders/XRay.shader    see-through-walls shader for Monster ESP
  Monsters/*             monster models, AI and the Monster Area
  World/WorldBuilder.cs  builds the map
  World/Wardrobe.cs      mirror and wear buttons
```

## Roadmap

- ~~**Stage 2:** Icarus Menu, mirror and wearable cosmetics, daily quests.~~ Done.
- ~~**Stage 3:** Static, Nova, Venom, Abyss menus; smarter monsters.~~ Done.
- **Stage 4:** paid menus with real purchases through Meta Quest in-app purchases and Steam. This only works once the game is registered on those stores.
- **Stage 5:** online multiplayer with room codes, voice chat (Echo hears voices), and XP for tagging and escaping other players.
