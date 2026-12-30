![A game in the middle of a 49-inch screen, a chat on the left, a browser on the right. The sides go dark while you play and light up when you hold a key.](docs/images/demo-en.gif)

# Perkut

**English** | [Français](README.fr.md) | [Deutsch](README.de.md) | [Español](README.es.md) | [Italiano](README.it.md) | [Lëtzebuergesch](README.lb.md) | [Português](README.pt.md) | [Türkçe](README.tr.md) | [Русский](README.ru.md)

A small Windows app for people who play on PC. It does two things:

- it **scans your PC** and shows what each part could still give,
- on a wide screen, it **puts your game at the size you want**, with your apps beside it.

Free, Windows 10 and 11, about 400 KB, nine languages, no account.

**[Download Perkut Lite](../../releases/latest/download/Perkut-Setup.exe)**, or [try the demo in your browser](https://dlnklc.github.io/perkut/) first.

## Where it comes from

I have a 49-inch screen, and I wanted something simple: Counter-Strike in the middle, Discord on the left, a browser on the right. Windows doesn't do that by itself, so I made an app for it.

Then the bright sides bothered me in the middle of a fight, so it learned to dim them. Then I wanted to read a message without leaving the game, so it got a key for that.

And then came the harder question: how do you tune a PC you know nothing about? My settings are not yours. So there is no list of magic tweaks in here. Perkut compares each part of your PC with what that part can do, and shows you the gap.

## The scan

![The scan of a sample PC: 21 points out of 29 at their best, and the points to improve sorted by effect](docs/images/scan-en.webp)

One bar per point. The wider it is, the more it matters in games. The taller it is, the better the part is used.

Some of the things it looks for are easy to miss for years:

- a 165 Hz screen left at 60
- the screen cable plugged into the motherboard instead of the graphics card
- memory running below the speed you paid for, or a single stick
- a graphics card stuck on four lanes because of its slot
- the game on the hard drive, with an SSD right next to it
- a laptop that runs the game on the wrong graphics chip

Each point comes with the reason, the steps and, when there is one, a button that opens the right Windows page. The scan only reads: it changes nothing, and the result stays on your PC.

<details>
<summary>Everything it checks</summary>

| Part | Points |
|---|---|
| Screen | Refresh rate, plugged into the right card, G-SYNC or FreeSync |
| Graphics card | Driver age, slot, Resizable BAR, hardware scheduling, NVIDIA power mode, chip picked by Windows on a laptop |
| Processor | Power mode, maximum speed, slowdowns |
| Memory | Amount, speed, dual channel, page file |
| Drives | Windows and games on an SSD, free space, health |
| Network | Cable or Wi-Fi, cable speed, router response |
| Windows | Game Mode, windowed games, constant recording, sticky keys, last restart, suggestions |
| Open programs | Processor and memory free before playing, startup programs |

</details>

**Copy as image** turns the result into a picture you can paste anywhere: on a forum, in a Discord, or in an issue here.

## Your game on a wide screen

![The page of a game, with the screen drawn to scale: Discord on the left, the game in the middle, a browser on the right](docs/images/jeu-en.webp)

Pick a size, or drag the edges of the game on the drawing of your screen. Choose what goes on each side. When the game opens, everything moves into place, but only the apps you already have open.

Counter-Strike 2, League of Legends and Valorant are set up for you. For other games, Perkut tells you what to pick in their options, then puts the window in place. While you aim, the mouse can't slip out of the window. In menus it is free, so you can click on the apps beside the game. A game that has to stay full screen can, in borderless mode: your apps then come on top with a key or Alt+Tab.

There is also playtime for the week, a break reminder, a pause for Wallpaper Engine, and dimming to spare OLED screens. And if you give it a picture of yours, the app takes its colors.

## Perkut Pro, in the works

![Preview of a session report: five hiccups came from the Internet, one from the PC, one from the game](docs/images/bilan-en.webp)

I'm still working on Pro, so there is nothing to download yet. What it will add:

- One click to fix what the scan found, and one click to put everything back.
- Where each hiccup comes from: the PC, the router, the Internet or the game itself, with the time.
- A dashboard beside the game, never on top of it: frames per second, temperature, memory, network.
- Programs that work in the background slow down while you play, then go back to normal.
- Cleaning up the disk, including the games you no longer open and how much space they take.

Its code will not be public. Once it is finished, I plan to sell it. Lite will stay free, with its code. If you want to know when Pro is ready, watch this repository.

## What it will not do

- Promise you a number of frames per second.
- Tell you to turn off your antivirus, your firewall or Windows updates.
- Install a driver, hook into your game, read its memory, or send keys and clicks for you. It doesn't even open the programs of Riot games or of an anti-cheat. Still, only Valve, Riot and the others decide what they accept, so I can't promise anything on their behalf. Riot has not reviewed Perkut.
- Follow you. No account, no ads, no tracking.

It never asks for administrator rights.

## Installing it

1. Download **[Perkut-Setup.exe](../../releases/latest/download/Perkut-Setup.exe)** and open it.
2. Windows will say it "protected your PC", because the app is not signed. A certificate costs money and this project makes none. Click **More info**, then **Run anyway**. If you would rather check first, GitHub shows the SHA-256 of each file on the [release page](../../releases/latest): compare it with `Get-FileHash Perkut-Setup.exe`
3. Click **Scan my PC** and start with the points at the top.

To remove it, use the list of installed apps in Windows.

## How far it has been tested

On my own PC, with Windows 11 and a 49-inch screen. And on a brand new Windows, where an earlier version, 1.1, was installed, used and removed.

Laptops, AMD and Intel cards and other screens were only checked in simulation. That is where I expect surprises. If the scan says something wrong about your PC, tell me: it is the most useful thing you can do for this project. In the app, **Settings > Report** prepares the message for you, with the details of your PC. You read it, then you send it here. You can also [write it yourself](../../issues/new/choose), in any language.

<details>
<summary><b>What it writes on your PC, and how to undo it</b></summary>

| Setting | Where | How to go back |
|---|---|---|
| Counter-Strike 2 size | Steam launch options, leaving yours alone: `-sw -w 2560 -h 1440 -x 1280 -y 0` | A copy of `localconfig.vdf` is kept next to it |
| League of Legends size | `Width`, `Height` and `WindowMode` in `game.cfg` | Pick another size |
| Valorant size | The display lines of `GameUserSettings.ini` | Pick another size. A copy of the file is kept next to it |
| Start with Windows | Startup apps of your account | A switch in the app |

The windows of your game and apps are only moved, the mouse is only held inside the game while you play, and the dark sides are only black windows placed in front. There is nothing to undo.

The scan pings your router. The app asks GitHub once a day whether a newer version exists. That is all that leaves your PC on its own: a report only opens your browser, and nothing is sent until you submit it there. Settings and the log are in `%APPDATA%\Perkut`.

</details>

## The code

C# and Windows Forms, with no library, and it builds with the compiler that ships with Windows: see [CONTRIBUTING](.github/CONTRIBUTING.md). Names and comments are in French.

The texts of each language are in [langues](langues), one plain file per language. The translations were made with an AI: if a sentence sounds wrong in yours, correct it there or [tell me](../../issues/new/choose).

I make it with the help of an AI and try everything on my own PC. The code is open so you can read what it does instead of taking my word for it.

## License

Lite is under the [GPL 3](LICENSE): you can read, change and share the code, as long as your version stays open under the same license. The Perkut name and logo are reserved. The website fonts have [their own license](docs/polices).

Perkut is an independent project, not affiliated with Valve, Riot Games, Discord, Google, NVIDIA, Microsoft, Intel, AMD or the other brands mentioned. Their names belong to their owners.

Perkut isn't endorsed by Riot Games and doesn't reflect the views or opinions of Riot Games or anyone officially involved in producing or managing Riot Games properties. Riot Games, and all associated properties are trademarks or registered trademarks of Riot Games, Inc.
