SOOTLINE @VERSION@
Race patched-up cargo craft through a dying industrial city, and settle every score you start.

A hover combat racer for one to four players on one screen. It plays offline, needs no account and collects no data.


THIS IS A TEST VERSION
It is faster and busier than 1.0.0. It keeps its own saves and settings and can stand beside the normal game.


START
1. Unpack the whole zip into a folder of your own, for example Documents. Do not start the game from inside the zip.
2. Open the folder "Sootline Test" and start Sootline.exe. Keep the files beside it where they are. Nothing else has to be installed.

"Windows protected your PC": the game is not signed with a paid certificate, so Windows does not know who made it and shows this blue notice the first time. Choose "More info", then "Run anyway". Only do that with a copy from the project's own page:
  https://github.com/Gear-Box-Git/Sootline/releases
The file ending in .sha256 on that page holds the check sum of the zip. To compare it, open a terminal in the download folder and run:
  Get-FileHash Sootline-@VERSION@-windows.zip


YOU NEED
- Windows 10 or 11, 64 bit
- A graphics card and driver with Direct3D 12 or Vulkan. Without them the game falls back to OpenGL, with a darker and simpler picture.
- About 300 MB on the disk
- A keyboard, or one pad for each player. Two people can share a keyboard.


CONTROLS
Everything can be changed under Settings, Controls. PlayStation and Nintendo pads show their own button names in the game.

                    Pad                     Keyboard, left half     Keyboard, right half
  Steer             Left stick or D-pad     A, D                    Left, Right
  Throttle          Right trigger           W                       Up
  Brake             Left trigger            S                       Down
  Left air brake    Left shoulder           Q                       Comma
  Right air brake   Right shoulder          E                       Full stop
  Turbo             A                       Left Ctrl or Shift      Right Ctrl or Shift
  Fire              X                       Space                   Enter
  Shield            B                       F                       L
  Slam              Y                       C                       K
  Look back         Right stick, press      Tab                     Slash
                    or pull down
  Pause             Menu                    Esc                     Backspace

Alone, you can use all of it at once. Practice, in the main menu, explains the moves while you drive.
Three to know: an air brake bites into a tight bend. A shield raised late throws a rocket back. Turbo refills every lap.


COMFORT AND ACCESS
Under Settings, on the pages Comfort, Driving and Controls. The first launch asks for the most important ones before anything moves.
- Text up to one and a half times as large
- Fewer flashes, less camera shake
- Colour-safe signs. Shapes differ too, so nothing depends on colour alone.
- Subtitles for the radio
- Steering help, braking help and automatic throttle. In party play each player can choose their own help.
- Pad layouts for one hand, left or right. Dead zone, stick curve, stick reach and vibration can be set.


YOUR FILES
Paste this into the address bar of the Explorer:
  %APPDATA%\Sootline Test
- saves          seasons, crews and ghosts. The game keeps three older copies of each save by itself.
- settings.json  settings
- input.json     buttons and keys
- logs           what the game wrote down each time it ran. The newest is sootline.log.
To move to another computer, copy this folder. To remove the game, delete the unpacked folder and this one.


IF SOMETHING IS WRONG
- Slow or jerky: Settings, Picture. Lower Resolution first, then Quality. "Hold the speed" does it by itself while you race.
- Dark picture, or a message about Direct3D 12 and Vulkan: install the newest driver from the maker of your graphics card.
- It does not start: check that the whole zip was unpacked, not only Sootline.exe.
- The screen stays black: delete settings.json in the folder above. Your saves are not in it.
- Two people on one keyboard and some keys are ignored: many keyboards lose keys when too many are held. Switch on the automatic throttle, or plug in a pad.


KNOWN LIMITS
- This is a new game. It was built and tested without a real graphics card, a real pad or real speakers, so speeds, vibration and sound are still untested on many machines. Reports help a lot.
- No play over the internet. Everybody sits in front of one screen.
- English only.
- The game does not update itself. Look at the page above for newer versions.


REPORT A PROBLEM
  https://github.com/Gear-Box-Git/Sootline/issues
Please say what you did, what happened, and which Windows and graphics card you have. Attach sootline.log, and crash.txt if it is there, from the logs folder. The log holds your graphics card, the Windows version and folder names, which may contain your Windows user name. Have a look at it first: the page is public.


CREDITS AND LICENCES
CREDITS.txt lists what others made and we use. The full licence texts are in the folder "licences", and in the game under Credits.
No licence has been chosen for Sootline's own code and content yet.
