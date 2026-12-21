# Alchemist's Arsenal

You run a small potion shop at the edge of the map. Every morning adventurers come to your counter, and you brew their flasks by hand. In the afternoon they carry those flasks down the road and fight with them, so what happens out there depends on what you made in the morning. A sloppy brew means weaker flasks, and fewer of them.

It's a shop sim and auto-battler with a stylised 3D look and 2D physics, for Windows and Linux, made in Unity. The current version is 2.0.0.

![Brewing at the cauldron](docs/readme/morning-cauldron.png)

## A day in the shop

### Morning

Each fighter in your party picks a job at the counter, and every job is a potion you make yourself. You toss leaves into the tub and crush them with the stone pestle, push the brew round the cauldron so it keeps turning at the right speed, then press it into that fighter's own flask, cork it, label it and hand it over. The benches run on 2D physics: the brew coasts between pushes, a press turned too fast floods the flask and a hasty strike scatters the leaves. Later roads start further back: you soak the seeds, let them sprout in a basket, and dry their leaves over the kiln. The kiln and the cauldron burn logs. A pile comes every morning, and you can buy more in the evening.

Every gauge has a narrow green zone with yellow around it. Yellow counts, green pays the most, and a perfect flask needs a morning kept on the green.

### Afternoon

Your fighters set out without you. They pick their own targets, keep their distance and throw what you brewed, wave after wave. Each of them has their own habits: one fights close, one hangs back for the right target, one keeps throwing while hurt, and they give each other room. You watch, and you can speed the fight up or pause it.

### Evening

You're paid by how good your flasks were, and you keep whatever the road dropped. Spend it on more fighters, on kit for the road, or on machines that take some of the bench work off your hands. Then you sleep and pick tomorrow's road.

![A fight in the Whispering Woods](docs/readme/afternoon-woods.png)

## Where you'll go

There are five roads, each harder than the one before. The first three:

- Whispering Woods, with Bark Treants and quick little Thornlings. It's your first job, and one fighter can clear it.
- Cinder Peaks, home to Emberlings and Cinder Hounds, with the Elder Woodwose waiting at the end.
- Frostbite Caverns, full of Frostkin, and Rime Wraiths fast enough to run down a fighter who came alone.

After those come the Venom Swamp and the Coven's Peak. You can hire two more fighters, and the later roads need them. The road map says what each road asks for before you set out.

Every monster has an element, and so does every flask. The right one hits twice as hard, unless the brew is Poor: then its element stops counting.

![The evening shop](docs/readme/evening-upgrades.png)

## Download and play

Get the latest build from the [Releases](../../releases) page.

### Windows

1. Download `AlchemistsArsenal-Windows.zip` and unzip it anywhere. Keep the files together: the `.exe` won't start without the folder next to it.
2. Run `AlchemistsArsenal.exe`.

The game isn't signed, so Windows may say it protected your PC. Click **More info**, then **Run anyway**.

### Linux

1. Download `AlchemistsArsenal-Linux.tar.gz` and unpack it: `tar -xzf AlchemistsArsenal-Linux.tar.gz`
2. Run `./AlchemistsArsenal/AlchemistsArsenal.x86_64`

Your saves are kept in `~/.config/unity3d/Alchemists Arsenal Team/AlchemistsArsenal`.

You don't need to install anything else on either system.

## Controls

The game is played with the mouse.

| Input | What it does |
|---|---|
| Left click / drag | Work the benches, pick jobs, use the menus |
| Esc | Pause the morning, go back from the road map, skip a scene |
| Space / Enter | Next line in a scene |

## Minimum requirements

- Windows 10 or 11, 64-bit, with a DirectX 11 graphics card
- or Linux x86_64 (Ubuntu 22.04 or similar), with a graphics card that supports Vulkan or OpenGL 4.5

## Design documents

The [final report](docs/Alchemists_Arsenal_10-pager.pdf) covers the whole game in 17 pages. The full design is in [DESIGN.md](docs/DESIGN.md), and what each version brought is in [ROADMAP.md](docs/ROADMAP.md).

## Building from source

Open the project in Unity 6000.6. The music and images are in Git LFS, so run `git lfs pull` after cloning. The game starts from `Assets/Scenes/Boot.unity`, which the editor opens by itself when it would have started on an empty scene. If Play ever shows only a blue screen, open that scene and press Play again.

Build from **File > Build Profiles** (Windows x64, or Linux x64 with the Linux Build Support module). `tools/release.ps1` builds both, checks that each one starts and publishes the release.

## Credits

The music was generated with Google's generative AI. The art comes from Quaternius's free packs (Fantasy Props, Medieval Village, Stylized Nature, Character Outfits, Base Characters, Animation Library and Monsters), rendered and arranged for this game. The steeping jar is by CreativeTrio and the flames are by Thomas Iché of Unity. All of it is CC0. Small details the packs do not have were made here. Every source and licence is in [credits.md](docs/redesign/credits.md), and what each item became is in [inventory.md](docs/redesign/inventory.md). The sound effects and voices were made for this game.

## License

All rights reserved. You can download and play the game, but the code, art and music may not be reused without permission. See [LICENSE](LICENSE). The fonts (Vollkorn SC and Bitter) are used under the SIL Open Font License, with their licences in `Assets/Resources/Look_lib`. The art packs stay CC0.
