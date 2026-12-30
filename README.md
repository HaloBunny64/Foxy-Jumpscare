# Foxy Jumpscare

Does exactly what you think it does.

A Dalamud plugin for Final Fantasy XIV. By default there is a 1/1000 chance every second of a full-screen jump scare.

## Install

1. In game, type `/xlsettings` and open the **Experimental** tab.
2. Under **Custom Plugin Repositories**, paste this link, click **+**, then save:

   ```
   https://raw.githubusercontent.com/HaloBunny64/Foxy-Jumpscare/main/repo.json
   ```

3. Type `/xlplugins`, search for **Foxy Jumpscare** and install it.

## Commands

- `/foxy` opens the settings (odds, volume, length, background)
- `/foxy test` sets it off right now

## Turning it off

There is no off switch in the settings, in combat or anywhere else. The odds can't go below 1/1000 and it can't be muted.
If you have had enough, disable or uninstall the plugin in `/xlplugins`.

## Your own images and sound

Foxy and his scream are included. To use your own instead, open `/foxy`, click **Open media folder**, add numbered PNG or JPG frames (`001.png`, `002.png`, ...) and one WAV or MP3, then click **Reload media**.

## Building

Needs the .NET 10 SDK and a Dalamud install: `dotnet build -c Release`

Written with Claude. Not affiliated with Square Enix or Five Nights at Freddy's. Third-party plugins are against the FFXIV terms of service, so use at your own risk.
