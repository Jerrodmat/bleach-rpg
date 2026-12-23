# The opening and the first release

The opening should leave a player with three answers. Who needs me? Which hit will move my story forward? What will my next sword let me do? The quickest way to judge the changes is to start a Soul Reaper, pin a blade before the first hunt and see whether you still want it after a practice fight.

## What informed the changes

- [Warframe’s main quest changes](https://www.warframe.com/en/patch-notes/psn/35-0-0) give the main story priority in its guide. **My path** keeps the story visible during detours. **Follow story** clears a pin and prioritizes story objectives over optional form prompts. A required form trial still appears.
- [Destiny 2’s Guardian Ranks](https://help.bungie.net/hc/en-us/articles/19985032189972-Guardian-Ranks) use demonstrations of skill to open gameplay features. This game already has release trials. Show the next required move during the opening and the new schools each guardian makes available. Reward the first demonstrated school combination in solo combat.
- [Monster Hunter Wilds’ training area](https://blog.playstation.com/2025/02/04/new-monster-hunter-wilds-trailer-reveals-iceshard-cliffs-and-the-monsters-within/) gives players a place to learn weapons before a hunt. Mirror Lake opens before the first mission and uses the actual combat controller. It runs in a separate Godot physics world with an unsaveable level 6 character, two focus points in the school’s discipline and access to advanced forms.

## What to try

1. Press **G** in the Academy yard. Search for `Hyorinmaru` and pin the result. Note the guardian requirement and the highlighted discipline. Try a release, a vault and an airborne finale. Compare this with Zangetsu’s opener, a core art and its finale.
2. Choose the paper trail. During the ambush, watch for the red tether and use Bell Sweep within six metres. On a second character, choose the voice and break the drain with the first art. A third strike in a combo or a counter works on either route. A missed interrupt heals one third of the Hollow’s maximum HP. An interrupt earns an extra 15 coins on victory.
3. Graduate, enter Karakura and take a starter style. With Suzumebachi, land Pinprick at close range and hit that same foe with Thunder Lance during Shikai within five seconds. Avoid wards and keep armor below 30. The first boosted solo finale on a live enemy awards 30 XP and 10 coins. Returning to the same school keeps the mastery mark.
4. Check that the pinned blade still has a visible goal while another school is equipped. Follow the story to the Tollkeeper. Return to **G** after victory to equip Hyōrinmaru. Your story answer and hotbar layout stay with you.

## Verification and limits

The [engine fixtures](../../tests/SchoolArena/README.md) check real input, menu callbacks, attacks and rewards using disposable profiles. The path fixture places the character at encounter targets and advances the timing model for the Academy lesson. The combat fixture exercises opener and finale casts for 209 schools, then runs seven timed combinations. The unit tests cover progression, saved goals, focus refunds, the special unlocks, reward duplication and both outcomes of the drain.

The 4.5 second warning and the two bonus payouts are initial tuning decisions. In a blind playtest, look for whether a new player can explain why the enemy healed, find a school without the README and pick a different build after trying a second weapon. A scripted run cannot answer those questions.
