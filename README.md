# Gilla Unleashed

A modded, GILLA-style VR horror game for Meta Quest and PC VR. You play as a gorilla and move with arm locomotion.
Every model, map and monster is original low-poly art made for this game. Nothing is taken from GILLA.

The mod menus are part of the game itself. They only work inside Gilla Unleashed and are not cheats for any other game.

## GILLA Mode (new)

Three portals in the lobby, near the Mod Lab hatch, play it the GILLA way. You move with your arms, grab loot, and stay quiet. All monsters and art are original; drop your own models in with the slots below.

| Portal | What you do |
|---|---|
| **The Base** | A huge abandoned base (9 rooms with doorways). Grab gold bars with grip (or throw them) and bring them to the **Recycler** for XP and shards. A hatch leads to **The Basement**, where the diamonds are. |
| **Don't Splash** | Swing across platforms over dark water and carry the loot back to the dock. Hands or body hitting the water make a **splash**, and splashing calls the **Lurker**. It can only grab you while you're in the water. |
| **Be the Monster** | You're the monster in the Base, with big red claws. Touch all 6 bot gillas before the 3:00 timer runs out. They run when they see you. |

**Monsters in GILLA Mode:**
- **Hush** is blind, but hears your **real microphone** from far away.
- **The Still One** lives in the Basement and only moves while you're **not looking** at it.
- **Lurker** lives in the water in Don't Splash.

**Monsters hear your mic everywhere now.** Talking near any monster can give you away, and Echo and Hush hear the furthest. You can turn this off in **X menu > SETTINGS > Monsters hear my mic**. On Quest, the game asks for microphone permission the first time.

Monsters in the Base walk through the doorways instead of through walls. You go back to the lobby if you're caught, or when you walk into an exit.

### Drop-in models (use files you have the rights to)
Put a prefab in `Assets/GillaUnleashed/Resources/Overrides/` named after a slot, and the game uses it instead of the built-in shapes. Slots cover every monster, both bosses, Shade, bot gillas, your hands, gold, diamonds and the recycler.

The full slot list and how-to are in `Resources/Overrides/README.txt`.

Desktop test: **1** = grab/drop loot · left click = catch a bot gilla.

## The Ultimate Update (Stage 6 Part 2, new)

### Level cap 100 + badges
- You can now reach level **100**.
- Every 10 levels earns a new badge, shown on the level board, in the X menu, and above your head in the mirror:

  | Level | Badge |
  |---|---|
  | 10 | Bronze |
  | 20 | Silver |
  | 30 | Gold |
  | 40 | Jade |
  | 50 | Mars |
  | 60 | Jupiter |
  | 70 | Saturn |
  | 80 | Neptune |
  | 90 | Pluto |
  | 100 | ULTIMATE |

### Mod Shards
A new material (purple crystals). You get them from:
- **Monsters:** a stunned, frozen, slipped, shrunk or punched monster sometimes drops one.
- **Error 404:** +50 per kill.
- **Daily quests:** +10 per claim.
- **Glitch crates:** purple, flickering, found in the Monster Area, the lobby edges and the Mod Lab. Slap one open for 5–15 shards; it comes back after 90 s.

### Mod Lab (underground)
Step on the green hatch next to the campfire to go down; the EXIT pad takes you back. It's a glitchy computer lab with servers, wires and scrolling code.

- **Custom Mod station:**
  - Pick a base, then set 4 sliders: **Power, Speed, Colour, Size/Range**.
  - Crafting costs shards. Saved mods appear in **X menu > Custom Menu**.
  - Save slots: 1 + 1 every 10 levels (11 at level 100).
- **Combine station:**
  - Combine two mods you own (25 shards) to unlock a new base.
  - Known recipes: **Frost Wings** (Fly + Freeze Ray), **Trampoline** (Platforms + Bounce), **Shock Slap** (Strong Punch + Stun Flashlight).
  - Plus **3 secret recipes**. Ask Shade for hints.
  - The starter bases are Jump Boost, Monster Aura and Glow Trail.
- **Monster Maker station** (Ultimate Menu):
  - Design your monster's size, speed, body colour, eye colour and shape, then save it.
  - Pick **Your Monster** on the Monster Area panel to summon it.

### Planet menus

| Menu | Level | Mods |
|---|---|---|
| Mars | 50 | **Mars Gravity:** 38% gravity · **Dust Storm:** monsters can't see you past 3 m · **Lava Hands:** touching a monster stuns it |
| Jupiter | 60 | **Storm Eye:** lightning stuns a hunting monster every 8 s · **Gravity Well:** pulls loot and shards to you · **Gas Giant:** huge reach and a big body |
| Saturn | 70 | **Ring Shield:** knocks away monsters that get close · **Moon Orbit:** a moon circles you and bonks monsters · **Ring Glide:** spread your arms wide to glide |
| Neptune | 80 | **Deep Freeze Aura:** nearby monsters move 70% slower · **Tidal Wave:** pushes monsters away when one gets close · **Frost Trail:** ice puddles freeze monsters |
| Pluto | 90 | **Dwarf Planet:** monsters see half as far · **Cold Dark:** monsters can't see you past 6 m · **Pluto Leap:** slap down in mid-air to air-jump |

### Ultimate Menu (level 100)

| Mod | What it does |
|---|---|
| **God Mode** | Monsters can't catch you, and you glow gold |
| **Time Stop** | Clap your hands to freeze every monster and boss for 10 s (30 s cooldown) |
| **Ultimate Punch** | A fist punch deletes any monster, even Error 404 |
| **Monster Maker** | Unlocks the Monster Maker station in the Mod Lab |

### Shade (secret)
- **Getting in:** behind the Monster Area shed, the back wall has a **loose plank**. Slap it hard to break it open. Behind it is a dark room with a green force field that monsters can't pass.
- **Talking:** Shade is a shady black gorilla in the corner. Walk up and he mumbles and talks; touch the buttons on the lectern to answer.
- **What he offers:**
  - **Upgrade a menu:** put any mod from another menu into one of yours. It costs 100 shards, +50 each time, up to 3 per menu. Added mods show with a **+** in that menu.
  - **Secret cosmetics:** Shade Hood (150), Void Eyes (250) and Static Crown (400).
  - **Hints** for the secret recipes.
  - **"Who are you?"** He slowly admits that **he made Error 404**.
- **His secret boss fight (level 100):** pick **FIGHT ME** to face **Shade, the Creator**.
  - 7 cores that only show up when you're close.
  - He summons Null Gorillas.
  - **Rewards:** +500 shards, the **Creator's Crown** and the title **THE CREATOR'S END**.

Desktop test: **V** = clap (Time Stop). Left click while close and looking at a plank or crate = slap.

## Stage 6

Stages 4 (real purchases) and 5 (multiplayer) are skipped for now. Their mods show **(COMING LATER)** in the menu.

### Error 404 (boss, level 20)
- Pick **Error 404** on the Monster Area panel and press **SUMMON**.
- It's a huge flickering glitch blob that slowly hunts you, glitch-teleports near you, and spawns Lag Spike minions.
- **To beat it,** slap its 5 glowing cores with a fast hand. Each core you break stuns it for a moment. If it catches you, you go back to the lobby.
- **Rewards:**
  - +1500 XP
  - The **Boss Menu**
  - The exclusive **404 Halo** cosmetic (wear it at the mirror)
  - The **404 SLAYER** title (shown on the level board and above your head in the mirror)

### Boss Menu (gets better every time you beat 404)

| Kills | Mod | What it does |
|---|---|---|
| 1 | **Strong Punch** | Make a fist (grip + trigger) and swing. Monsters go flying, crates get smashed around. |
| 2 | **Ground Punch** | Punch down into the floor. Leaves a crater, both controllers rumble, and everything within 5 m is blasted upward. |
| 5 | **Glitch Punch** | Punched monsters get glitched to the far side of the area. |

- Punch power grows with every kill and maxes out at 10 kills.
- You can turn punching off in **X menu > SETTINGS**.
- Punches also hit physics props. They'll hit other players once multiplayer is added.

### New glitch monsters
- **Lag Spike:** jumps at you in short teleports.
- **Pixel Swarm:** a cube cloud that splits into 3 pieces to surround you.
- **Missing Texture:** a pink-and-black checkered brute that charges.
- **Null Gorilla:** invisible except for its eyes. Monster ESP reveals it.

### New menus

| Menu | Level | Mods |
|---|---|---|
| Tool Menu | 14 | Freeze Ray, Stun Flashlight, Banana Trap, Shrink Gun |
| Tamer Menu | 22 | Tame Monster (pet), Ride Monster, Monster Swap, Mini Monsters |

**Tool controls (right hand):** **A** uses the current tool, **B** switches tools.

| Tool | What it does |
|---|---|
| Freeze Ray | Freezes the monster you point at for 5 s |
| Stun Flashlight | Hold A to stun every monster in the beam |
| Banana Trap | Drops a banana; monsters that step on it slip (up to 3 bananas at once) |
| Shrink Gun | Shrinks a monster for 15 s; shrunk monsters can't catch you |
| Tame Monster | Makes the monster your pet; it follows you and is harmless |
| Ride Monster | Hop on (within 6 m); left trigger moves it, A gets off |
| Monster Swap | Swap places with the monster you point at |
| Mini Monsters | Every monster spawns at half size (always on) |

Error 404 is immune to tools. You can only beat it by slapping its cores.

### New mods in existing menus
- **Blue Menu:** **Dash** (press Y to burst forward) and **Bounce** (land hard and spring back up).
- **Icarus Menu:** **Big Head** (giant gorilla head, see it in the mirror) and **Disco Fur** (your fur flashes party colours).

### Also new
- The mod menu now pages through long menus and has a **SETTINGS** page (punch on/off, show title).
- Monster Area crates are physics props you can push and punch.
- New daily quests: Defeat Error 404, Slap 404 cores, Use Tool Menu tools.

### Desktop test keys
| Key | Action |
|---|---|
| G | Use tool |
| H | Switch tool |
| R | Punch (look at the floor for Ground Punch) |
| C | Dash |

## Stage 3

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

## No PC? Build the APK on GitHub
See **[BUILD-ON-PHONE.md](BUILD-ON-PHONE.md)**. GitHub Actions builds the Quest APK and posts it under Releases.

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
  Mods/Tools.cs          Tool + Tamer tools, bananas, Boss Menu punches
  Monsters/BossAI.cs     Error 404 (and Shade's true form)
  Ultimate/CustomMods.cs crafting data, Monster Maker, Time Stop
  Ultimate/ModLab.cs     the Mod Lab and its 3 stations
  Ultimate/Shade.cs      Shade, his dialogue and upgrades
  Ultimate/UltimateRunner.cs  planet, Ultimate and custom mod effects
  Ultimate/Interactables.cs   glitch crates, hatch teleporters, loose plank
  Mods/Effects.cs        slime trail, star sparkles, abyss portals
  Shaders/XRay.shader    see-through-walls shader for Monster ESP
  Monsters/*             monster models, AI and the Monster Area
  World/WorldBuilder.cs  builds the map
  World/Wardrobe.cs      mirror and wear buttons
```

## Roadmap

- ~~**Stage 6 Part 2, the Ultimate Update.**~~ Done.

- ~~**Stage 2:** Icarus Menu, mirror and wearable cosmetics, daily quests.~~ Done.
- ~~**Stage 3:** Static, Nova, Venom, Abyss menus; smarter monsters.~~ Done.
- **Stage 4:** paid menus with real purchases through Meta Quest in-app purchases and Steam. This only works once the game is registered on those stores.
- **Stage 5:** online multiplayer with room codes, voice chat (Echo hears voices), and XP for tagging and escaping other players.
