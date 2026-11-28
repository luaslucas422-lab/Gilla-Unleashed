DROP-IN MODELS
==============
Put a prefab in this folder with one of the names below, and Gilla Unleashed
uses it instead of its built-in low-poly shapes. Only use files you have the
rights to use.

How to:
  1. Import your model (.fbx / .glb with a glTF importer / etc.) anywhere in Assets.
  2. Drag it into the scene, size it in metres (a gorilla is ~1.5 m tall), face it +Z.
  3. Drag it back into THIS folder to make a prefab, and rename it to the slot name.
  4. Press Play. Colliders on your prefab are removed (except the recycler).

SLOT NAMES (no file extension)
  Monsters        monster_<id>   ids: gloomclaw static larry bonejaw wisp mimic mascot
                                      lagspike swarm missing null echo hush still lurker
  Bosses          boss_error404   boss_shade
  Characters      npc_shade   bot_gilla
  Player hands    player_hand_left   player_hand_right
  Loot            loot_gold   loot_diamond
  Machines        recycler

Monster models: the pivot should be at the feet. Animations are up to you
(add an Animator on the prefab); the game only moves and turns the root.
