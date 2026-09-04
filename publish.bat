@echo off
echo Publishing RimWorld IFTTT Automation Mod to Steam Workshop...
echo You will be prompted for your Steam password and potentially a Steam Guard code.
"C:\Games\Miscellaneous\SteamCMD\steamcmd.exe" +login themagicalyang +workshop_build_item "C:\Users\dhanj\Personal\Code\rimworld-ifttt\workshop_item.vdf" +quit
echo.
pause
