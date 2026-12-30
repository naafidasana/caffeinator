# Caffeinator

Caffeinator is a small tray utility for Windows *(10 and 11)* that can prevent your PC from going to sleep for a predefined duration or as long as it is activated. It is inspired by [KeepingYouAwake](https://github.com/newmarcel/KeepingYouAwake) for macOS.

<img src="./Assets/app.png" width="128" alt="Caffeinator icon: a steaming coffee mug" />

## Installation

**[Download the latest version here.](../../releases/latest)**

It is a single `Caffeinator.exe` of about 1 MB that runs without .NET installed. Put it wherever you like and run it. You can also [build it yourself](#building).

The app is not code-signed, so Windows SmartScreen may warn you the first time. Choose **More info**, then **Run anyway**.

Windows 11 puts new tray icons in the overflow menu (the **^** by the clock). Drag the mug onto the taskbar to keep it visible.

## Usage

<img src="./Assets/screenshot.png" width="526" alt="The Caffeinator menu, with sleep prevented for 2 hours and the list of durations open" />

**Left-click** the mug to turn Caffeinator on or off. An empty mug means sleep is allowed; a full, steaming mug means your PC is being kept awake. Hover over it to see how much time is left.

**Right-click** the mug for the menu:

- **Caffeinate**: the same on/off switch.
- **Caffeinate for**: indefinitely, or 15 minutes to 8 hours. Picking one starts it straight away, and left-click uses the same choice from then on.
- **Keep display on**: untick to let the screen turn off while the PC stays awake.
- **Start at login**: off unless you turn it on. The app always starts with sleep allowed.
- **Quit Caffeinator**

## How does it work?

The app is a small wrapper around [`SetThreadExecutionState`](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-setthreadexecutionstate), the Windows function that lets an app say the PC is in use. It does not change your power settings, and quitting the app allows sleep again.

### Does it work on a laptop with a closed lid?

No, not if your laptop is set to sleep when you close the lid, which is the usual default. Caffeinator only prevents *automatic* sleep, so closing the lid, pressing the power button or choosing Sleep still works as usual.

The screen saver can also still start, and some laptops may still sleep on battery.

## Is this dangerous?

Caffeinator uses a documented Windows function and has no third-party dependencies. Keeping a laptop awake does use more battery, so consider a time limit when it is unplugged. There is no guarantee of any kind, so use it at your own risk.

## Inspired by KeepingYouAwake

*Caffeinator* is inspired by *[KeepingYouAwake](https://github.com/newmarcel/KeepingYouAwake)* by Marcel Dierkes, a menu bar utility that keeps Macs awake using Apple's `caffeinate` command. Caffeinator brings the same idea to the Windows tray. It is a separate project and is not affiliated with KeepingYouAwake.

## Building

You need:

- the .NET 10 SDK or later
- Visual Studio's **Desktop development with C++** workload, for the linker (only needed to publish)

```bash
dotnet run       # try it during development
.\publish.cmd    # make the real app, in the publish folder
```

## License

Caffeinator is licensed under the [MIT license](./LICENSE), including the icons.
