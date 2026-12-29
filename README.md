# VG-31 Manticore

A one-seat attack aircraft for **Nuclear Option**, carried by two tilting ducted fans. The fans point up to hover and lean forward for speed.

![VG-31 Manticore firing its wing guns](pictures/01.jpg)

| | |
|---|---|
| ![Turning hard at low level](pictures/03.jpg) | ![Firing an HR-160 rocket](pictures/04.jpg) |
| ![In the hover](pictures/05.jpg) | ![Cockpit view with the rocket sight](pictures/06.jpg) |

## What you need

- Nuclear Option 0.35.4 (the version it was tested on)
- [BepInEx](https://github.com/BepInEx/BepInEx) 5
- Blueprinter 2.2.2 or newer

## Install

With the [Nuclear Option Mod Manager](https://github.com/Combat787/NOMM): search for "Manticore" and press install. By hand:

1. Download `VG-31_Manticore_1.0.23.zip` from the Releases page.
2. If you have an older version, delete the folder `BepInEx\plugins\Manticore` first.
3. Unpack the zip into your `Nuclear Option` folder. You should then have these two files in `BepInEx\plugins\Manticore\`:
   - `VG-31 Manticore_1.0.23.nobp`: the aircraft.
   - `ManticoreLoadout.dll`: flight help, control modes, rocket sight, weapon list and loading screen pictures.
4. Start the game. The first start takes a little longer while the file is unpacked.

Both files are needed.

The VG-31 appears at helipads and in the hangars of carriers, destroyers and frigates. In multiplayer every player should have the same version, the host included (see Multiplayer below).

## Feedback and ideas

Tell me what you think, good or bad. It decides what gets changed next. You need a free GitHub account.

- [Report a problem](https://github.com/Overlord9S/VG-31-Manticore/issues/new?template=1-bug.yml)
- [Suggest an idea](https://github.com/Overlord9S/VG-31-Manticore/issues/new?template=2-idea.yml)
- [Ask a question or just talk](https://github.com/Overlord9S/VG-31-Manticore/discussions)

## Weapons

![The VG-31 with the weapons it can carry](pictures/02.jpg)

*From left to right: 20 mm gun pod, IRM-S2, MMR-S3, Eyeball Mk.II, AGR-18 pod, AGR-24, HR-160, UR-70 pod, Super Hellfire, AGM-48, AT-145, AGM-68, IRM-S1, jamming pod.*

| Station | Choices |
|---|---|
| Front wings (2) | one turning three-barrel 30 mm rotary cannon each, 375 rounds per gun. They fire 1,200 rounds a minute each, 2,400 together (the single gun of the SAH-46: 750) |
| Inner pylons (2) | UR-70 and HR-160 rockets, guided rockets, Super Hellfire, AGM-48, AT-145, AGM-68, IRM-S1, 20 mm gun pods, jamming pods |
| Middle pylons (2) | everything the inner pylons take, plus Eyeball Mk.II, IRM-S2, MMR-S3, AAM-29 Scythe and one or two Vipers |
| Outer pylons (2) | UR-70 and HR-160 rockets, Super Hellfire, AGM-48, Eyeball Mk.II, IRM-S1, IRM-S2, MMR-S3, AAM-29 Scythe, one Viper, AGR-18 rockets |

The **Super Hellfire** is this aircraft's own missile: the warhead and seeker of the AGM-48, about twice as fast (about 750 m/s at its peak, 20 km in 37 s). It reaches from 1 to 25 km and also follows aircraft flying at up to 350 km/h.

The **IRM-V Viper** is a short-range heat-seeking missile for use against aircraft. It is very hard to fool with flares, turns hard and reaches about Mach 4.5. It keeps most of its speed after the motor stops, and its 14 kg warhead goes off when it passes close to the target. It reaches from 500 m to 16 km. Close shots far off the nose from slow flight can miss.

Two more weapons are its own, both **unguided** with high-explosive warheads: the **UR-70**, a pod with 19 rockets of 70 mm (up to 2.5 km), and the **HR-160**, four heavy rockets of 160 mm (400 m to 3 km). A mark on the ground shows where the next rocket will land, with distance and flight time. With a target selected it also says how far off the shot would be, and for a driving target it shows a cross to put the ring on. AI pilots do not use them.

It also carries 72 flares, a nose radar (20 km) and an ejection seat. The pictures here were taken before the Viper and the Scythe were added.

## Control modes

**F8** changes between two ways of flying, also in the air. The choice is kept.

- **Firm** (the standard): turns stop sooner when you let go, small mouse movements are finer for aiming, the gun turrets turn faster, and the weapons are ready off the ground without the gear key. The gear key does nothing here, so for the landing camera and landing lights during an approach use the classic mode.
- **Classic**: the way 1.0.21 flew. The aircraft stands on fixed skids, but the game counts them as landing gear, so the weapons stay locked until you press the gear key.

You can change the key in `BepInEx\config\vg31.manticore.loadout.cfg` (`Key` under `[Control]`; the one used with the right Shift key is `Key` under `[Host]`).

## Multiplayer

The host decides whether the flight help and the firm mode may be used. They work only if the host has this mod and allows them; otherwise the aircraft flies without them, F8 does nothing, and you need the gear key to unlock the weapons. The host changes this with **right Shift + F8**, or with `FlightHelp` in the settings file (for a dedicated server). When you play alone, right Shift + F8 turns the help off and on for you. This was tested with two games on one PC, not over Steam and not on a dedicated server.

## Liveries

There are seven: Grey, Forest and Arctic for Boscali, Sand, Tiger and Night for Primeva, and RDC Special for both.

## Flying tips

- At high speed, centre the mouse and the aircraft holds its height. Lift the nose more than 3 degrees to climb.
- Bank with the mouse to turn; the nose follows. **Q** and **E** swing the nose up to about 30 degrees at speed, for aiming, and turn the aircraft in the hover.
- At low speed, centre the mouse and the aircraft levels itself. Below about 60 km/h with little throttle it also slows down by itself.
- Hold **F** for about a second to turn on auto hover. A short tap switches automatic fan tilt.
- After landing in auto hover, automatic fan tilt stays off. Tap **F** to turn it back on.
- In the classic mode, or when the host does not allow the help, press the gear key after takeoff to unlock the weapons, and again before landing: there the skids only soften the touchdown while the gear is down. Otherwise the firm mode does both for you.
- Touch down at 4 m/s or slower.
- To rearm, land at a friendly base close to the pads and stop. Weapons are refilled by themselves.
- On one engine it can just about hover at full throttle with a light load, so you can fly home and land.
- It is about as easy to shoot down as the SAH-46. Losing a whole fan cannot be flown out of, so eject. Below about 36 km/h the pilot climbs out instead.
- The jamming pods use power faster than the engines make it. Use them in short bursts.

## Frame rate

Measured with an earlier test version (an older shape of the aircraft) on one PC (RTX 5070 Ti, Core Ultra 7 265K, 3840×2160, High settings):

| Scene | VG-31 | SAH-46 Chicane |
|---|---|---|
| 10 aircraft at 40 m | 142 fps | 150 fps |
| 10 aircraft at 400 m | 166 fps | 160 fps |

## Known limits

- Multiplayer has been tested only with two games on one PC.
- The flight help works for your own aircraft, not for AI pilots.
- Shots that pass through the spinning fan blades do no damage. Hits on the duct around them do.
- Weapons from other mods do not appear on the VG-31 by themselves.

## Source

[`source`](source) holds the code of `ManticoreLoadout.dll`. To build it you need the .NET SDK and your own copy of the game:

```
dotnet build source -c Release -p:GameDir="C:\path\to\Nuclear Option"
```

No game files are included here.

## Made with AI help

Much of this mod was made with the help of an AI assistant (Claude): the plugin code, the 3D model and its textures, the pictures and the texts. The design choices and the test flying are by Overlord9S.

## Licence

[CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/), see [LICENSE](LICENSE). You may change and share this mod if you credit Overlord9S, do not use it commercially, and share your version under the same licence.

This is a fan-made mod. Nuclear Option belongs to its owners and is not covered by this licence.
