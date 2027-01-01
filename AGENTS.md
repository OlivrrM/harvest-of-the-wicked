# Harvest of the Wicked

Keep the enemy and item designer current as the game changes. Read CODING_GUIDE.md and Designs/README.md when working on the corresponding code.

- Update HotW-Server/tools/HotW.Designer alongside any change to enemy or item definitions, behaviour, progression, artwork, loot, spawn conditions or commands that affects authoring. Check the layout, validation, generated C# 4, previews and help.
- When the user asks for a design or balance change, make it directly even when the editor supports it. Preserve unrelated designs and drafts. Keep workshop data and generated definitions in sync.
- Use the designer for common behaviours. Keep bespoke NPC and item mechanics in handwritten game code outside DesignedContent.cs so applying designs preserves them. Give a one-off feature an editor control only when it benefits authoring. Instance.AddUniqueDrops is available for conditional rewards.
- Preserve existing design IDs and drafts. Migrate earlier designs if a new field or changed meaning requires it. Test applying changes in a disposable copy and keep test records out of Designs/Workshop.json.
- Run `dotnet run --project HotW-Server/tools/HotW.Designer -c Release --no-launch-profile -- --check` when changing game content or the designer. Resolve mismatches in the same change. Build both Windows client and server for shared changes.
- For content changes, verify a representative design can be saved, applied and tested in the game. Keep the editor out of the deployed game and the server's account data.
