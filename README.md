# This fork
You likely don't want this fork, these are tweaks to try and disable some of the insanity that happens when using lots of perk overhauls.
For example Vokriinator Black will give every NPC a stupid amount of perks. I want to limit this somewhat but also not have to use SPID
to lookup perks and manually add/filter them onto NPCs based on archetype etc..


# SynAutomaticPerks

[Synthesis](https://github.com/Mutagen-Modding/Synthesis) implementation of ASIS AutomaticPerks patcher with additional features and fixes.

Adds additional perks for npcs around Skyrim.
Uses npc stats to set valid perks and because is more correct will be to move the patcher after any other patchers that changing npc stats.
It using not only native settings but also ASIS ini files. 
When file \\Data\\SkyProc Patchers\\ASIS\\AutomaticPerks.ini is exist, parameters from it will be read from into settings before patching.
Use only one Synthesis or ASIS patcher.

[Original ASIS patcher LE](https://www.nexusmods.com/skyrim/mods/18436)

[ASIS Improved ini](https://www.nexusmods.com/skyrim/mods/53047)

See also:
[Automatic spells](https://github.com/TokcDK/SynAutomaticSpells)
