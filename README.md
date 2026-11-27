# Samsung HDTV Control

A small Windows tray app for switching HDMI output to a Samsung HDTV while keeping a 24-inch Samsung DisplayPort monitor active.

## Run

Download `Samsung-HDTV-Control.zip` from [Releases](../../releases) and extract it to a permanent folder. Open `Samsung HDTV Control.exe` and use **Turn TV output off** or **Turn TV output on**. Turning TV output back on extends the desktop to the TV.

Double-click the tray icon or open the desktop shortcut to show the controls. Closing or minimizing the window sends it to the tray. To quit, right-click the tray icon and choose **Exit**.

## Start at sign-in

Run `Install-Shortcuts.ps1 -Executable "C:\path\to\Samsung HDTV Control.exe"` from PowerShell to create desktop and per-user Startup shortcuts. If you built the executable with `Build.ps1`, you can omit `-Executable`.

You can also open `shell:startup` from **Windows + R** and add a shortcut whose target is `"C:\path\to\Samsung HDTV Control.exe" --startup`. The app opens in the tray and turns off TV output once at each sign-in when the DisplayPort monitor is active. You can turn the TV back on for the rest of that session. Remove the shortcut from the Startup folder to stop launching automatically.

## Build

Run `Build.ps1` from PowerShell on 64-bit Windows. It uses the Windows .NET Framework C# compiler and writes the executable to `dist`.

The app checks the Windows display model IDs and connectors before changing the display layout. This build targets the Samsung HDTV (`SAM735C`, HDMI) and Samsung 24-inch monitor (`SAM7CB0`, DisplayPort). A different pair needs matching IDs in `ToggleHdtv.cs`.

To regenerate the icon, run "python DrawIcon.py" with Pillow installed.
