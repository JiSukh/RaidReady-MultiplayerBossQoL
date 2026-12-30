<img src="icon_workshop.png" width="160" align="right" alt="Queen Bee hovering over three players, with the title Raid Ready">

# Raid Ready: Multiplayer Boss QoL

A tModLoader mod that makes boss fights work better with friends, with support for **Calamity**, **Infernum Mode** and **Wrath of the Gods**.

It fixes multiplayer bugs in Infernum and Wrath of the Gods boss fights, shares each boss's attention between players, and adds a few co-op options such as lives per fight. It doesn't modify or redistribute those mods: it hooks them while the game runs. Everyone on the server needs it installed.

It's one download in three parts. The base works by itself, and each add-on switches on when its mod is installed:

| Part | Needs |
|---|---|
| **Base** | Nothing else |
| **Infernum add-on** | Infernum Mode 2.0.1.35 (with Calamity 2.2.4) |
| **Wrath of the Gods add-on** | Wrath of the Gods 1.2.31 (with Calamity 2.2.4) |

Those are the versions each add-on was built for. If a fix doesn't match another version, it switches itself off and says so in chat and the log.

## Base

Host settings:

- **Boss fight lives** - out of lives = spectate until the fight ends (0 = unlimited).
- **Boss health scaling** - single-player health x (1 + X% per extra player), default 50%.

Per-player settings: spectate a teammate while dead (`[` / `]` to switch), boss target marker over whoever each boss is targeting.

## Infernum add-on

- **Shared hazards** - Cultist/Ravager/Guardian borders, Brimstone's rose ring, Calamitas Clone and Polterghast's Madness circles, Crabulon's claw slam and SCal's leave-arena kill affect every player, not just the boss's target.
- **Boss targeting** - ~20 Infernum bosses that stuck to one player all fight re-pick each attack: weighted by class (default melee 7 / ranged 5 / rogue 5 / magic 4 / summoner 3 / other 5) or alternating.
- **Queen Bee steady lead** - hunts one player for a few attacks (about 8 to 17 seconds), then turns to someone else between attacks. She never picks the same player twice in a row, hovers for a moment if her next attack would start straight away, and the player she turned to hears a roar. Follows the boss targeting setting above. Tested with bots in singleplayer, not yet in real multiplayer.

| Fix | What was wrong |
|---|---|
| Infernum duplicate projectiles | ~30 Infernum attacks spawned projectiles on every client as well as the server, so they fired 2-3x in multiplayer (Plantera, Queen Bee, Empress, Hive Mind, Twins, Moon Lord, SCal, ...) |
| Infernum ghost enemies | King Slime's death slimes/Ninja, Duke Fishron's Sharkrons and the Profaned Guardians' crystal were also spawned unsynced on each client |
| Infernum crash guard | Errors in Infernum boss/projectile AI are caught and logged (`[InfernumGuard]`) instead of crashing the game or server |
| Golem | Clients read `Main.npc[-1]` before the fist/head links synced; links are now repaired |
| Providence | Arena walls only worked in singleplayer |

## Wrath of the Gods add-on

| Fix | What was wrong |
|---|---|
| Avatar of Emptiness | `ReceiveExtraAI` never read the telegraph list, misreading every field after it |
| Avatar of Emptiness | Frost Screen Smash was disabled in multiplayer; now the server picks the telegraphs |
| Avatar of Emptiness | Antishadow Onslaught weapons and Rubble Gravity Slam portals spawned once per client |
| Mars | Electric Shockwave didn't push anyone in multiplayer |
| Nameless Deity | Client crash drawing constellations before their shape was set |
| Avatar / Nameless / Mars | Server syncs rewound the client's attack timer, replaying frame-exact sounds/effects |

## Boss test menu

A menu for trying bosses alone, without a second copy of the game. It only works in singleplayer, in a world named **Boss Test**: create a new world with that name and it generates as a flat arena. Press **F6** to show or hide the menu.

- Spawn any boss in the right place, time and biome, with Infernum switched on if you have it (47 bosses with every supported mod installed)
- Jump to a phase (Infernum and Wrath of the Gods fights), and turn enrage on or off for bosses that react to biome, place or time
- Add up to three bots that count as players, to see who a boss hunts
- Fly and dash without any gear, and use god mode with a count of the hits you would have taken

Bots don't attack, take damage or use the network, so they can't show desync.

## Test commands

| Command | |
|---|---|
| `/mptest list` | Boss list with where to fight each one |
| `/mptest next` / `/mptest boss <n or name>` | Summon the next / a specific boss on you |
| `/mptest kill` | Remove all bosses, enemies and enemy projectiles (no loot) |
| `/mptest gather` | Teleport everyone to you |
| `/mpgod` | Toggle taking no damage (your game only) |

`[BossTrace]` lines in `client.log` / `server.log` log each boss's position, life and attack state once a second, so host and client logs can be compared for desyncs.

## Building

From your user folder, clone into a folder named `RaidReady`. tModLoader needs the folder to match the mod's internal name:

```
git clone https://github.com/JiSukh/RaidReady-MultiplayerBossQoL "Documents/My Games/Terraria/tModLoader/ModSources/RaidReady"
```

Then in tModLoader: Workshop -> Develop Mods -> RaidReady -> Build + Reload. Building needs Calamity, Infernum, Wrath of the Gods and Luminance installed, even though playing doesn't.

- `Base/` works with any boss
- `Addons/` has one folder per supported mod, and add-ons never use each other
- `TestKit/` is the boss test menu

The mod used to be called `CalWotGMPFix`. If you have that version, remove it first.

## Credits

Terraria and the art in the icon are by Re-Logic. Calamity Mod is by Azafure, LLC; Infernum Mode and Calamity: Wrath of the Gods are by Lucille Karma and their teams. This mod only references them; several fixes re-implement small pieces of their boss logic (noted in the code comments) so the same rule applies to every player.

## Disclosures

This project is *HEAVILY* AI coded, and mostly made as an experiment with a friend.

We know that neither Infernum nor WoTG is meant to be played in multiplayer. We might also split this into different mods, depending on demand and/or needs.

Don't bother the original mod creators if you find issues with this mod.
