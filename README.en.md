# Pixbeast

A pixel art pet that lives on the Windows taskbar: it hatches from an egg, evolves depending on how you care for it, and fights on your desktop.

Español: [README.md](README.md)

![Twelve animated Pixbeast creatures: Brasito, Dracoryx, Aurodrake, Aletín, Corálix, Marenova, Hojito, Silvacorn, Gaialith, Voltín, Truenox and Zenitron](docs/capturas/criaturas.gif)

> **Note:** the program itself is in Spanish. Menu and option names below are written exactly as they appear on screen, with an English translation in parentheses the first time they show up.

## What it is

Pixbeast is a 16-bit creature that walks along your taskbar while you work. You feed it, play with it, heal it and send it to bed. Take good care of it and it evolves down the good branch; if not, down the dark one.

What makes it special:

- **Original creatures.** 4 lines (Fire, Water, Plant and Storm) and 32 forms, all designed for this project.
- **Desktop fights.** Every now and then a wild creature flies in and they fight all over the screen: combos, grabs, projectiles and damage you can see.
- **Taskbar races.** From time to time it runs on its own and jumps over obstacles, or flies through the clouds dodging birds and lightning.
- **Minigames with high scores.** **Carrera** (Race) and **Vuelo** (Flight), each in its own window, and the **Resortera** (Slingshot), which pops up on the taskbar: you pull your pet back and launch it at targets and block castles.
- **Turn-based battles.** 16 attacks and a set of up to 4 that you put together, with elemental advantage.
- **Collection.** Raise several: up to 8 rest in the reserve, and an album keeps track of all 32 forms.
- **Lightweight.** At rest it uses 5 to 9 MB of RAM according to Task Manager, and no CPU while you play games or watch a full-screen video (it hides by itself).

![Desktop fight between Solarion and Dracoryx: fire attacks, hits and a clash](docs/capturas/pelea.png)

## Download and install

**[⬇ Download Pixbeast-Setup.exe](https://github.com/amper217/Pixbeast/releases/latest/download/Pixbeast-Setup.exe)** · Windows 10 or 11

1. Double-click `Pixbeast-Setup.exe`.
2. Click **Instalar** (Install). Done: your pet appears on your desktop.

<img src="docs/capturas/instalador.png" alt="The Pixbeast installer with its Install button" width="436">

- **If Windows says "Windows protected your PC":** click **More info** and then **Run anyway**. It shows up because Pixbeast is a free project and its program has no paid digital signature; the full code is here for anyone to review.
- It installs for your user only (no administrator permissions), in the Start menu and, if you want, at Windows startup.
- **Updating:** download the new installer and run it again; your pet is kept. Or turn on **Ajustes > Actualizar solo** (Settings > Update automatically) and it updates without you doing anything.
- **Uninstalling:** in Windows, **Settings > Apps**, find **Pixbeast** and click **Uninstall**. It asks whether you also want to delete your pet.

<details>
<summary>Manual install with the zip (if you'd rather not use the installer)</summary>

1. From [Releases](https://github.com/amper217/Pixbeast/releases) download `Pixbeast-<version>.zip`. Recommended: right-click the zip > **Properties** > check **Unblock**.
2. Extract it to a permanent folder, for example **Documents** (not Downloads: your save game is stored in that folder).
3. Right-click `instalar_mascota.ps1` > **Run with PowerShell**. If that option isn't there, open PowerShell in the folder and type:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\instalar_mascota.ps1
   ```
   If the script won't run or warns that it came from the Internet: `Get-ChildItem -Recurse | Unblock-File` and run it again.
4. To uninstall: right-click `desinstalar_mascota.ps1` > **Run with PowerShell** (it doesn't delete the folder or your save game).

**If you were already using DeskPet:** copy what's inside the zip's `Pixbeast` folder into your DeskPet folder (where your `mascota.txt` is) and run `instalar_mascota.ps1` there.
</details>

## How to play

**The first time**, you choose between 3 eggs of random elements (Fire, Water, Plant or Storm). If you close the window without choosing, you get one of the 3.

![The "Elige tu huevo" (Choose your egg) screen with the Brasa, Marea and Tormenta eggs](docs/capturas/huevos.png)

### Its menu

**Click the pet** to open its menu. Care actions are at the top and play actions at the bottom. **Limpiar** (Clean) and **Curar** (Heal) only show up when they're needed.

<img src="docs/capturas/menu.png" alt="The pet's menu with hunger, mood, energy and the actions" width="318">

| Option | What it does |
|---|---|
| Comer (Eat) | Hunger +25, weight +1 |
| Golosina (Treat) | Mood +20, hunger +5, weight +2 |
| Jugar (Play) | Mood +15, uses energy and sometimes lowers weight |
| Dormir / Despertar (Sleep / Wake up) | Turns the light off or on |
| Limpiar (Clean) | Removes all the poops (only when there are some). You can also click a single one |
| Curar (Heal) | Only when it's sick |
| Batalla (Battle) | Turn-based fight against a wild creature (needs 20 energy and must not be sick) |
| Duelo aéreo (Air duel) | Calls a wild creature and they fight on the desktop |
| Carrera (Race) | Minigame: run and jump over obstacles |
| Vuelo (Flight) | Minigame: flap between rock columns |
| Resortera (Slingshot) | Desktop minigame: launch it at targets and block castles |
| Colección (Collection) | Your team, the reserve, new eggs and the album of all 32 forms. That's also where you put together its set of **Ataques** (Attacks) |

**Naming it:** click its name at the top of the menu (the one with the pencil ✎). Type any name you like, up to 14 characters. It keeps the name when it evolves, and if you leave it empty it goes back to its species name.

### Tray icon

Pixbeast has its icon in the system tray (the arrow next to the clock), showing your species. It updates by itself when your pet hatches, evolves or you switch pets from your team. One click opens this menu:

<img src="docs/capturas/bandeja.png" alt="The tray icon menu: open its menu, hide, settings and turn off" width="234">

| Option | What it does |
|---|---|
| Abrir su menú (Open its menu) | The same menu as clicking the pet |
| Ocultar 1 hora / Mostrar a Pixbeast (Hide 1 hour / Show Pixbeast) | Hides it or brings it back |
| Ajustes... (Settings) | Opens the settings window (below) |
| Apagar Pixbeast (Turn off Pixbeast) | Saves and closes it. To open it again, search for it in Start |

### Settings

Top to bottom, the same creatures in the **Pixel**, **Suave** (Smooth) and **HD** styles (HD is the default):

<img src="docs/capturas/estilos.png" alt="Six creatures in the Pixel, Smooth and HD styles" width="864">

<img src="docs/capturas/ajustes.png" alt="The settings window with toggles, the Tamaño (Size) and Transparencia (Transparency) sliders and the options to back up and restore the pet" width="317">

| Setting | What it does |
|---|---|
| Peleas al azar (Random fights) | Sí / No (Yes / No): whether wild creatures show up on their own |
| Frases de ánimo (Encouraging phrases) | Sí / No: whether it says encouraging phrases on its own |
| Carreras solas (Solo races) | Sí / No: whether it runs or flies on its own from time to time |
| Estilo (Style) | **HD** (the default): the creatures with all the detail of their original drawing. **Suave** (Smooth): the 32×32 sprite with its pixel staircases rounded off. **Pixel**: like a 16-bit game. Changes instantly |
| Tamaño (Size) | Slider: Chica, Normal, Grande, Grande+ or Gigante (Small, Normal, Large, Large+ or Giant). Changes instantly, even during a fight. If it was running or flying, the race ends (if it was up in the air, it falls) |
| Transparencia (Transparency) | Slider from 0 to 70 %. Applies instantly to the pet, its poops and any fight in progress |
| Iniciar con Windows (Start with Windows) | Sí / No (it only renames the shortcut in the Startup folder) |
| Actualizar solo (Update automatically) | **No** by default. With **Sí** (Yes), once a day it asks GitHub whether there is a new version of Pixbeast and, if there is, installs it by itself when it is not fighting or running, and restarts. It only installs versions **signed by the author** (see [Safe updates](#safe-updates)). Your save game is not touched and the previous version stays as `Pixbeast_anterior.exe` |
| Respaldar mi mascota... (Back up my pet) | Saves your game (pet, reserve and high scores) in a single `.zip` wherever you choose: a USB drive, OneDrive or Google Drive. See [Back up before formatting](#back-up-before-formatting-or-changing-pcs) |
| Recuperar un respaldo... (Restore a backup) | Pick a backup `.zip` (or the `mascota.txt` of a Pixbeast folder copied by hand); it tells you which pet it holds and, if you confirm, puts it in place of the current one and Pixbeast reopens |
| Abrir su carpeta (Open its folder) | Opens the Pixbeast folder |

The sliders move with a click, by dragging, with the mouse wheel or with the ← → arrow keys (with the mouse over them). Settings are saved in `ajustes.txt`.

### Its day

- Hunger empties in about 3 and a half hours, and mood in about 5.
- It poops roughly every hour and a half. If it stays dirty for more than an hour, it can get sick.
- It sleeps from 11 pm to 7 am. While asleep it recovers energy fast: from 0 to 100 in about 25 minutes (also with "Dormir" from the menu).
- **If you haven't touched the PC for 15 minutes, it takes a nap:** it barely uses anything, doesn't drop below 15 and doesn't get sick. When you come back, it wakes up. It only asks for attention when you're around.
- It doesn't suffer while the PC is off either: time passes more slowly and it never gets into danger.
- It hides by itself when a game or video is in full screen.

### It plays with you

- **Pick it up:** press on it and move the mouse. It hangs by the scruff and follows you. When you let go it falls; if it was from high up, it gets squashed, kicks up dust and gets scared.
- **Petting:** move the mouse over it and hearts come out.
- **It looks at you:** it turns toward the cursor when it's nearby.
- **When it's bored** it walks, sits, yawns and stretches (if it's tired), dances with music notes (if it's happy) or chases a butterfly (during the day).
- **Comer** sets out its plate, which empties; **Golosina**, a cookie; **Jugar**, a bouncing ball that it catches.
- **While asleep** Zzz's come out, and at night there are fireflies.
- **When you come back to the PC** after its nap, it greets you ("¡Volviste! Qué gusto", "You're back! So glad").
- **Encouraging phrases:** roughly every 20 minutes you're at the PC, it says something in its speech bubble ("¡Ánimo!" (Cheer up!), "¡Lo haces muy bien!" (You're doing great!), "Enfócate, tú puedes" (Focus, you can do it), "Todo pasa" (This too shall pass), "¡Eres el mejor!" (You're the best!) and about twenty more), waves and a heart pops out. It doesn't repeat one until it has said them all. Some depend on the time of day (good morning, don't stay up too late). If you've been at the PC for 90 minutes straight, it asks you to stretch and drink some water.
- It sneezes when it's sick (with a thermometer or green dizziness) and throws a tantrum when it's sad.
- **Limpiar** has it sweep with bubbles; **Curar** gives it its pill; **Dormir** brings out the moon and **Despertar**, the alarm clock.
- Winning a battle brings confetti and a trophy; leveling up, the arrow; evolving, the glowing orb (and a medal when it reaches Ultimate).

![Idle animations: sitting, dancing, with a cookie, with the ball, egg spinning, asleep, sweeping and an encouraging phrase](docs/capturas/reposo.png)

### Evolution

It only happens while the pet is visible and you're at the PC, so you can watch the animation.

| From | To | Requirement |
|---|---|---|
| Egg | Baby | 1 minute |
| Baby | Child | 1 hour |
| Child | Adult | 12 hours. **Good branch** if it had 3 mistakes or fewer in those 12 h; otherwise, **dark branch** |
| Adult | Perfect | 48 hours + 10 victories |
| Perfect (good branch) | **Ultimate** | 72 hours + 25 victories |

A mistake is letting hunger or mood reach 0, or leaving it sick for 2 hours without healing it.

**The 4 lines:**

| Line | Baby → Child | Good branch | Dark branch | Ultimate |
|---|---|---|---|---|
| Brasa (Fire) | Pixi → Brasito | Dracoryx → Aurodrake | Grumbo → Espectro | Solarion |
| Marea (Water) | Gotín → Aletín | Corálix → Abisaurio | Lodazal → Neblina | Marenova |
| Bosque (Plant) | Brotín → Hojito | Silvacorn → Arbóreo | Espinoso → Marchito | Gaialith |
| Tormenta (Storm) | Chispi → Voltín | Truenox → Tempestad | Estático → Vacío | Zenitron |

### Race

A minigame like Chrome's offline dinosaur game, starring your pet. Open it with **Carrera** from its menu.

![Three moments of the race with Aletín: a bird, a jump over a rock and a pine tree](docs/capturas/carrera.png)

- **Space, ↑ or click** to jump; **↓** to duck (in the air, it drops faster). **Esc** to quit. Drag the window by its title.
- Jump over pine trees, bushes, rocks and logs. From 300 points on, birds show up: jump over the low one, duck under the middle one and let the high one fly past.
- It keeps getting faster. The high score is saved in `ajustes.txt`.
- During the day the sky is blue; from 8 pm to 7 am, it's night with stars.
- When you quit, its mood goes up and it uses energy depending on how far it ran. It needs to be awake, healthy and have 10 energy.
- From the adult stage on, every one has a `_correr` sheet with its own running animation; babies and children use their walking, jumping and ducking frames.

**Carreras solas (Solo races).** From time to time (once or twice an hour) it starts running on its own. After each race or fight it rests for at least 15 minutes before starting another one by itself. There are two kinds, and one is picked at random:

- **On the dock** (the taskbar): first it runs to its spot on the left (at 30 % of the screen), and runs there facing right. From the right side, 5 to 10 obstacles (pine trees, bushes, rocks, logs; no birds) slide toward it, and it works out the jump by itself: normal, high or, for the big pine tree, **flying** if its species can fly. Every now and then it trips over one.
- **In the clouds** (every one from the adult stage on, each in its own way: wings, waves, clouds, leaves or sparks): it takes off and flies diagonally up to the top strip of the screen, on the left. Birds, rocks, fireballs, storm clouds and electric balls come in from the right edge, and it dodges them by switching between 3 lanes. At the end it lands back on the dock.
- It never overlaps with fights: it won't start if there's a fight, and a wild creature won't show up while it's running. If you ask for a **Duelo**, it stops running first.
- It stops when you **right-click your pet** (and then it won't race or fight on its own for an hour), if you pick it up, if you open its menu (if it was in the air, it falls) or when a game is in full screen.
- Everything scales with its size: at Gigante, the obstacles, the jumps and the speed are all proportional.
- You can turn them off in **Ajustes** (Settings), "Carreras solas"; if one is running, it stops too.

### Flight

A flap-between-the-columns minigame, in its own window like the Race. Open it with **Vuelo** from its menu.

![Six Flight moments: a storm cloud strikes with lightning, a gust of wind with white streaks, the ¡NUEVO RÉCORD! (new high score) banner next to a +5 cookie, the dizzy stars after a crash, Abisaurio at the beach and Tempestad among storm clouds](docs/capturas/vuelo.png)

- **Space, ↑ or click** to flap; **Esc** to quit. If you crash, **Space** for another round. Drag the window by its title.
- Fly through the gap between the rock columns: each column is worth 1 point, and the cookie that shows up in some gaps is worth 5. The gap slowly closes and everything gets a little faster.
- **It gets trickier bit by bit.** From column 8 on, some columns move up and down; from column 14, gusts of wind (the white streaks) push you up or down; and from column 20, sometimes, a storm cloud. Above the cloud you can always pass; below it, its lightning knocks you down. Before it strikes, the cloud flickers and marks where the bolt will fall.
- Every flap puffs out a little air, cookies burst into sparks with their +5, and when you crash there is a flash, the window shakes and dizzy stars spin around its head. If you beat your high score mid-game, **¡NUEVO RÉCORD!** (new high score) shows up at the top.
- The scenery matches its element: volcano (Fire), beach (Water), forest (Plant) and storm clouds with lightning (Storm). From 8 pm to 7 am it's night, with stars.
- From the adult stage on it flaps with its flying frames from the fights; babies and children use their jumping and attack frames.
- The high score is saved in `ajustes.txt`. When you quit, its mood goes up and it uses energy and food depending on how many columns it passed. It needs the same as the Race: awake, healthy and 10 energy.

### Slingshot

A wooden slingshot pops up on the taskbar next to your pet, and on the other side of the screen a block castle with targets. Open it with **Resortera** from its menu.

![Two Slingshot levels, with Dracoryx next to the slingshot and the dotted trajectory: on top, a boulder on a stone tower, a barrel and three targets; below, two targets with balloons, a stone arch and a crystal tower](docs/capturas/resortera.png)

- **Pull your Pixbeast back and let go.** While you pull, a few dots show where it will fly. After the shot it walks back to the slingshot by itself.
- **Knock down every target** to clear the level. You get 3 shots per level: each target is worth 500 points, each broken block 50 and each shot left over 1000.
- There are **crystal** blocks (they break with any hit), **wood** (they take a medium hit) and **stone** (only a very hard hit). A hit that isn't enough to break a block leaves it cracked. Whatever loses its support falls, and a target that falls from high up counts too.
- There are also **barrels** that burst and knock down whatever is near them (sometimes in a chain), **round boulders** that roll and topple whatever they meet, and **targets with balloons** that bob up and down in the air: any touch brings them down.
- Every hit shows: splinters of the material, confetti and **+500** on each target, an explosion and smoke from the barrel, dust when things land and, with hard hits, the scene shakes and your pet gets dizzy with stars.
- 18 hand-made levels and then random ones, getting bigger and bigger and also with barrels, boulders and balloons.
- If you run out of shots, **Otra vez** (Again) replays the level with the points you had when you started it.
- It appears on the side where your pet is: if it's on the right half of the screen, everything is mirrored.
- Everything grows with your pet's size, just like the solo races.
- **Esc**, **right-click** on any part of the game or **Salir** (Quit) on the scoreboard ends it. It also ends if you hide your pet, change its size or open a full-screen game.
- When it ends, its mood goes up and it uses energy and food depending on how many shots it took. The high score is saved in `ajustes.txt`. It needs the same as the Race, and it never overlaps with fights or solo races.

![The Slingshot effects: wood and crystal splinters with their +50, confetti and +500 from a target, a barrel explosion, a balloon popping and your pet dizzy with stars](docs/capturas/resortera_efectos.png)

<img src="docs/capturas/resortera_marcador.png" alt="The slingshot scoreboard at the top of the screen: level, shots, high score, points and the Quit button" width="334">

### Desktop fights

Roughly once an hour (during the day and if you're at the PC) a wild creature flies in. If your pet has fight sheets (every one from the adult stage on: all 20 adult, perfect and ultimate forms), it goes out to fight; if not, you watch two wild ones fight. You can also call one with **Duelo aéreo**.

![Animation of a desktop fight between Solarion and Dracoryx](docs/capturas/pelea.gif)

- They fly all over the screen: they throw balls of their element, rocks, logs, coconuts and bombs; they catch projectiles and throw them back, or bat them away with their tails.
- Combos of punches, kicks and tail whips, grabs (the propeller, the slam, the headlock, the bear hug), struggle clashes, heavy objects (rocks, logs, trees, crystals), elemental specials and kicks bouncing off the edges of the screen.
- **You can see the damage:** damage numbers, a health bar, scales and horns flying off, and they look more and more beaten up (scrapes, bumps, a broken wing, smoke). When they're low, they get an "¡Aún no!" (Not yet!) that gives back some health, only once.
- At the end the loser is knocked out with little stars, the winner celebrates and they shake hands. The wild one flies away.
- If your pet is the one fighting, it counts as a battle: winning gives XP and a victory; losing lowers mood and energy. Elemental advantage also counts.
- **Click the wild one** to give it a smack (or either one, if you're only watching).
- **Right-click either fighter** to end the fight right away, with no winner or loser. Turning off "Peleas al azar" (Random fights) in **Ajustes** also ends the one in progress.
- A game or video in full screen ends the fight instantly.

### Turn-based battles and attacks

**Batalla** from its menu opens a turn-based fight in the arena of its element.

![Turn-based battle: Corálix against a wild Aletín in the water arena](docs/capturas/batalla.png)

There are 16 attacks, 4 per element:

| Row | Fire | Water | Plant | Storm | Power | Energy | Accuracy |
|---|---|---|---|---|---|---|---|
| 1 | Ascua | Chorro | Espora | Chispazo | 1× | 0 | 100 % |
| 2 | Aliento ígneo | Remolino | Hojas filo | Anillo eléctrico | 1.4× | 8 | 95 % |
| 3 | Rayo solar | Bomba de lodo | Látigo espina | Relámpago | 1.8× | 15 | 85 % |
| 4 | Tajo de luz | Maremoto | Raíz furiosa | Agujero negro | 2.3× | 25 | 75 % |

- **Unlocking:** each form you get unlocks the basic attack of its element and its special attack. The Ataques window tells you which form unlocks each one.
- **Set:** up to 4 attacks, from any element you have unlocked. If you don't put one together, it uses the two from its current form.
- **Affinity:** attacks of its own element hit **1.2×**.
- **Elemental advantage:** what counts is the element of the **attack**: Fire > Plant > Storm > Water > Fire. With advantage you hit 1.4×; at a disadvantage, 0.75×.
- **Huir** (Run away) works 70 % of the time. **Esc** always gets you out (it counts as running away). Winning gives XP, levels up and adds victories toward evolving.

![Brasito's attack editor: the set of 4 and the unlocked attacks by element](docs/capturas/ataques.png)

### Collection: team, reserve and album

![The Colección (Collection) window: the team in the reserve and the album with the forms still to discover shown as silhouettes](docs/capturas/coleccion.png)

- **Team:** the pet on screen, plus up to **8 in the reserve**. In the reserve they don't get hungry or grow older: their age and their evolution clock are paused.
- **Sacar** (Take out) a pet from the reserve sends the current one to the reserve.
- **Huevo nuevo** (New egg; you choose between 3): the current one goes to the reserve. This way you can raise one of each element.
- **Liberar** (Release) asks for a second click to confirm. Nothing is deleted: the file stays in `reserva\liberadas\`, in case you change your mind.
- **Álbum** (Album): all 32 forms. The ones you haven't had are shown as silhouettes. It belongs to the whole team: any pet that reaches a form adds it.

### Where your save game is stored

Everything stays in the Pixbeast folder:

| File | What it is |
|---|---|
| `mascota.txt` | The pet on screen, with the album and its set. Saved every minute |
| `mascota.txt.bak` and `.bak2` | Copies of the save game every 6 hours (the current one and the previous one). If `mascota.txt` is missing or damaged, the newest good copy is used; if all of them are damaged, they are set aside as `.dañado` before starting over with a new egg |
| `reserva\` | The pets in the reserve, one file per pet. `reserva\liberadas\` keeps the released ones |
| `ajustes.txt` | Random fights, phrases, solo races, size, transparency and the high scores of the race, the flight and the slingshot |
| `log.txt` | Startups, swaps, eggs and errors (it never goes over 64 KB) |

If you delete the folder, the save game is lost: **`Pixbeast.exe` doesn't contain it**, it's just the program. If the folder can't be written to (for example, inside `Program Files`), your pet warns you with "¡No puedo guardar mi partida!" (I can't save my game!): move it to a folder of your own, such as `Documents\Pixbeast`.

### Back up before formatting or changing PCs

With the installer, the folder is `%LOCALAPPDATA%\Pixbeast`, and formatting erases it. Before you do:

1. Click the Pixbeast icon next to the clock > **Ajustes...** > **Respaldar mi mascota...** (Back up my pet)
2. Save the `Pixbeast-respaldo-....zip` file to a USB drive or the cloud. If you leave it on the Windows drive, it reminds you to copy it somewhere else.

On the new (or freshly formatted) PC: install Pixbeast, open **Ajustes...** > **Recuperar un respaldo...** (Restore a backup), pick that file and confirm. Pixbeast closes and reopens with your pet, your team and your high scores. The game it had (for example, the new egg) is not deleted: it stays in `antes_de_recuperar\`.

With a version older than 4.22, or if Pixbeast won't open, do it by hand: shut Pixbeast down and copy `mascota.txt` (with its `.bak` files), the `reserva` folder and `ajustes.txt`. In 4.22 or newer, **Recuperar un respaldo...** also accepts the `mascota.txt` from that copied folder.

### Known issues

- If you change the Windows display scaling (100 %, 125 %…), it will look bigger or smaller until you sign out or restart the PC.
- When a battle opens, RAM goes up for a moment (about 20 MB) and then comes back down on its own.

### Safe updates

Automatic updates come **turned off**; you turn them on in Ajustes (Settings). When they are on:

- It only asks `api.github.com` about this repository (`amper217/Pixbeast`) and only downloads from its Releases page.
- Every Release has, next to the zip, a `.zip.sig` file: the zip's **digital signature**, made with a private key that only the author has on their computer. Pixbeast carries the matching public key and **checks the signature before opening the zip**.
- If the signature doesn't match (the zip was changed, another key signed it or it has no signature), it **installs nothing** and writes it to `log.txt`.

So even if someone proposed code changes, or even got into the GitHub account, they couldn't make your Pixbeast install something the author didn't sign. Other people's changes only reach the code if the author reviews and accepts them.

## Building from source

The whole program is in a single file, `Mascota.cs` (C# with WPF, .NET Framework 4.x). It's built with the `csc.exe` that already comes with Windows: you don't need Visual Studio.

**You need:** 64-bit Windows with .NET Framework 4.x. To regenerate the sprites from `arte\`, you also need Python 3 with Pillow (`pip install pillow`), available as `python`.

1. Build it. It produces `Pixbeast_nueva.exe` (without touching any Pixbeast that's running) and previews of the menu, the battle, the eggs, the collection and the attacks in `vista\`:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\compilar.ps1
   ```
   - `-Sprites`: first regenerates `sprites\` from `arte\` with `preparar_arte.py`.
   - `-Prueba`: also runs an automatic battle and shows the peak RAM.
2. Install it. It replaces `Pixbeast.exe` with the new one, keeps the previous one as `Pixbeast_anterior.exe`, adds it to Windows startup and the Start menu, and opens it:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\instalar_mascota.ps1
   ```
3. To build the zip for a Release: `powershell -ExecutionPolicy Bypass -File .\empaquetar.ps1`. It creates `dist\Pixbeast-<version>.zip` with what you need to play (no save games, art or code).

**A different icon for the `.exe`:** `python hacer_icono.py marea_3_coralix` (or any species; Brasito by default), and then build.

### Headless tests

Always run them in a **separate, empty folder**: copy `Pixbeast_nueva.exe`, `sprites\` and `mascota.ico` there. That way they create their own save game and don't touch yours. They leave their results in that folder, and the program exits with **code 1** if any check fails (0 if everything passed), so you can automate them. `--prueba-equipo` and `--prueba-datos` refuse to run in a folder that already has a save game.

| Command | What it tests | What it leaves |
|---|---|---|
| `Pixbeast_nueva.exe --prueba-equipo` | Reserve, new eggs, releasing and the tray icon | `prueba_equipo.txt` |
| `Pixbeast_nueva.exe --prueba-datos` | Damaged or incomplete save games and their backups, backing up and restoring with a `.zip` (a zip with odd names never writes outside the folder), a swap whose save fails, closing a battle or a race halfway, resizing mid-fight and interrupting a flight | `prueba_datos.txt` |
| `Pixbeast_nueva.exe --prueba-pelea marea_3_coralix` | A full desktop fight (halfway through it drops its stored images and must carry on) and the tray icon | `vista_pelea.png` (snapshots of the choreography), `vista_bandeja.png`, `vista_icono_bandeja.png` and `prueba_pelea.txt` |
| `Pixbeast_nueva.exe --prueba-carrera marea_2_aletin` | The race on autopilot (and that without autopilot it crashes) | `vista_carrera.png` and `prueba_carrera.txt` |
| `Pixbeast_nueva.exe --prueba-vuelo` | The flight on autopilot (50 columns, with moving columns, wind and lightning clouds), that without autopilot it crashes, that the lightning knocks it down, the mid-game high score banner, the effects, the high score, the reward and the scenery of 5 species | `vista_vuelo.png` and `prueba_vuelo.txt` |
| `Pixbeast_nueva.exe --prueba-resortera` | That the castles of levels 1 to 40 stand still and fit, that an auto-aim wins all 18 levels, 432 varied shots with no overlapping pieces or pieces under the ground, the barrel chain reaction, the rolling boulder, the balloon target, the effects, a game from both sides, the high score and the reward | `vista_resortera.png`, `vista_resortera_grande.png`, `vista_resortera_grande2.png`, `vista_resortera_efectos.png` and `prueba_resortera.txt` |
| `Pixbeast_nueva.exe --prueba-muelle` | The solo races of 6 species, on the ground and in the air, at Grande and Gigante with Windows scaling at 125 % | `vista_muelle.png` and `prueba_muelle.txt` (crashes must be 0) |
| `Pixbeast_nueva.exe --prueba-reposo` | Every idle animation | `vista_reposo.png` and `prueba_reposo.txt` |

**Watch a fight on your screen** without touching your pet: `Pixbeast_nueva.exe --pelea-sola brasa_3_dracoryx tormenta_3_truenox` (it writes the result and the memory to `pelea_sola.txt`).

**Measuring memory:** in a separate folder (with `sprites\`, `mascota.ico` and a copy of `mascota.txt`), `Pixbeast_nueva.exe --medir 120` runs a nearly invisible copy for 120 s without clashing with yours, and closes by itself; measure its memory from outside (Task Manager or `Get-Process`). Options: `tierra` or `aire` (ground or air: runs one race after another), `tamanos` (changes size every 5 s and logs how the window ends up), `resortera` or `vuelo` (plays by itself, one game after another; the game windows are nearly invisible and don't catch clicks), `sin-recoger` (without the frequent garbage collection, for comparison) and `sin-bandeja` (without the tray icon).

### Tools

In `herramientas\` (each one explains its usage in its first lines):

- `medir.ps1`: runs several copies with `--medir` and compares their memory and CPU.
- `mosaico.py`: builds a mosaic of a species' 17 fight sheets so you can review them at a glance.
- `vigilar_tamano.ps1`: watches the window of the running Pixbeast while you change its size.

### How memory stays low

It collects recent .NET garbage every ~2 s (otherwise .NET lets it grow and the visible memory doubles), doesn't create new strings on every animation frame, releases sprite sheets it no longer needs at the end of fights and races (and, mid-fight, frames unused for 8 s), the tray icon uses the Windows API directly (without loading WinForms), it renders without the GPU, moves its windows in a single step and every 5 minutes returns unused pages to Windows. That's how it uses 5 to 9 MB at rest according to Task Manager; about 8–10 MB while it runs or flies on its own and in the Flight, about 17 MB in the Slingshot and 25 to 40 MB during a desktop fight, even one that lasts several minutes.

## Creating creatures

Want to redo a creature or add a new one? The guide [Cómo crear criaturas para Pixbeast](prompts_codex.md) (How to create creatures for Pixbeast, in Spanish) explains the sprite sheet format and the full workflow (generate the image, save it in `arte\`, build with `-Sprites`, make the HD version), and includes the prompts for every sheet. Also available as a PDF: [Guia_crear_criaturas_Pixbeast.pdf](docs/Guia_crear_criaturas_Pixbeast.pdf).

**Optional sheets per species:** `<species>_reposo.png` (sitting, yawning, stretching, dancing ×2, hanging, squashed) and `<species>_acciones.png` (eating ×2, crouching, jumping, sneezing, waving, angry, scared). If one is missing, that species uses its normal frames. A species joins the desktop fights as soon as it has its `_vuelo`, `_punos`, `_recibir`, `_combate` and `_danio` sheets.

## Files

| File | What it is |
|---|---|
| `Mascota.cs` | All the code: a single C# file (WPF, .NET Framework) |
| `compilar.ps1` | Builds `Pixbeast_nueva.exe` without touching the one that's running |
| `instalar_mascota.ps1` | Installs the freshly built one, adds it to Windows startup and the Start menu, and opens it |
| `desinstalar_mascota.ps1` | Removes it from startup and the Start menu (deletes nothing else) |

Both scripts close only the Pixbeast running from their own folder: first they ask it to close (so it saves the game) and only force it closed if it doesn't respond. The installer stops on any error and, if replacing the `.exe` fails, it puts the previous version back.
| `herramientas\firmar_release.ps1` | Creates the signing key (only once) and signs each Release zip. `empaquetar.ps1` calls it if it finds the key |
| `empaquetar.ps1` | Builds in `dist\` the Release zip, its signature and the `Pixbeast-Setup.exe` installer |
| `Instalador.cs` | The one-click installer code (built by `empaquetar.ps1`) |
| `preparar_arte.py` | Turns the sheets in `arte\` into `sprites\` |
| `hacer_icono.py` | Creates `mascota.ico` from a sprite (Brasito by default) |
| `mascota.ico` | The `.exe` icon |
| `arte\` | The original sheets (1024 px) for every creature, effect and arena |
| `arte\registros\` | The prompts and reviews for each generated sheet (Pixbeast doesn't read them) |
| `sprites\` | The real-size sprites (32×32 per frame) the program uses |
| `sprites_hd\` | The creatures with twice the detail (64×64 per frame) for the HD style. Built by `herramientas\preparar_hd.py` from the original Codex images |
| `prompts_codex.md` | The guide for creating creatures, with the prompts for every sheet |
| `herramientas\` | Scripts to measure memory and review the fight sheets |
| `docs\capturas\` | The images in this README |
| `docs\LEEME_paquete.txt` | The template for the `LEEME.txt` that goes in the zip |
| `docs\notas-version-4.11.md`, `docs\notas-version-4.12.md` | The release notes for each version |
| `LICENSE` / `LICENSE-ARTE.md` | The licenses for the code and the art |

Building and playing also creates `Pixbeast_nueva.exe`, `vista\`, `dist\` and your save game files. None of them are stored in git.

## License and credits

- **Code** (`Mascota.cs`, `.ps1` and `.py` scripts): [MIT](LICENSE).
- **Art** (`arte\`, `sprites\`, `sprites_hd\` and `mascota.ico`): [CC BY 4.0](LICENSE-ARTE.md). You can use and modify it as long as you give credit.

Pixbeast is a project by **amper217**. The creatures are original designs made for the project; the images were generated with the ChatGPT/Codex (OpenAI) image generator from the original prompts found in [prompts_codex.md](prompts_codex.md) and in `arte\registros\`.
