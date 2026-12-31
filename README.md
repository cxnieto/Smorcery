# Smorcery

A hand-drawn 2D action platformer made in Unity. You are Graham, a s'more that Merlin brought to life before he left. The castle is still full of everything else he tried.

[**Download for Windows**](https://github.com/cxnieto/Smorcery/releases/latest): unzip it and open the game, there is nothing to install.

![Burnt Graham](Docs/burnt-graham.jpg)

The odd part is the double jump: jump twice and you leave your legs behind, with half of your health in them. The legs keep going. They press buttons, kick enemies and come back when you whistle.

It started as S'Mage, my final project for Videogame 3. This is the same idea, drawn and written again from zero.

## What's in it

- 48 connected rooms in eight zones, 16 enemies, 5 minibosses and 8 bosses
- 5 skills that open the castle, 6 swords, 5 spells and 20 charms
- A shop, six neighbours with errands and 20 letters from Merlin
- **Boss Parade**, **Time Trials** and a **Daily Mischief** that changes every day
- **Endless Oven**: rooms baked on the spot, a boss every fifth door, until you crumble
- Three difficulties, three save slots, 30 trophies
- Rebindable keys, gamepad, reduced motion and a dimmer background in the options, also from the pause menu

| | |
|---|---|
| ![Menu](Docs/menu.jpg) | ![The kitchen](Docs/kitchen.jpg) |
| ![The observatory](Docs/observatory.jpg) | ![The cellar](Docs/cellar.jpg) |

## Controls

| | Keyboard | Gamepad |
|---|---|---|
| Move, aim | WASD or arrows | Stick or d-pad |
| Jump, split | Space | A |
| Attack | Left click or J | X |
| Magic | Right click or K | B |
| Charge | F | Y |
| Dash | Shift or L | RT |
| Whistle | R | LB |
| Use | E | RB |
| Giant cookie | Q | LT |
| Map, pause | M, Esc | Select, Start |

## Running it

Unity 6000.3.15f1 (URP). Open `Assets/Smorcery/Scenes/Main.unity` and press Play. `Smorcery > Build Windows` makes a build.

The rules are in `Scripts/Core`, with no Unity code in them, so the tests can play: a walker explores every room with the real physics to check that nothing is out of reach, crosses all 400 rooms the oven can bake, and a small bot fights every enemy and boss. They take a few minutes.

Christian Nieto
