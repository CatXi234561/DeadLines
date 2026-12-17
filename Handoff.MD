# DeadLines VR escape room handoff

Updated 17 December 2026 from the current Unity scene and scripts. The latest feature is the rotary phone reward. The main gameplay gap is connecting the assembled screwdriver to the UV poster or clue.

## Open the project

- Unity **6000.3.26f1**, XR Interaction Toolkit **3.5.1**, XR Hands **1.8.1**, and OpenXR **1.17.1**.
- Open [SampleScene.unity](Assets/Scenes/SampleScene.unity) for integration work. It is the enabled scene in the build settings.
- Gameplay scripts are in [Assets/scripts](Assets/scripts). The clock, keypad and phone use XR fingertip pokes. The screwdriver and door key use physical grabs. Puzzle completion goes through `PuzzleBase` and `PuzzleProgress`. The current assembly and key insertion work with scene objects, so the intended flow does not need a player-facing inventory.

## Current puzzle flow

| Puzzle | Current scene behavior | Where to work |
| --- | --- | --- |
| Wall clock → door key | Use the XR fingertip to turn the hour or minute hand. Both hands reflect the same time. The target is **10:10**, the starting time is **03:37**, and the accepted window is **±5 minutes**, adjustable from 2 to 7. On solve, the key rises 0.5 m over 6 seconds, `Angel.ogg` plays at the assigned sound origin with volume **0.571**, and both controllers are wired for strong vibration for **6.5 seconds**. | [ClockPuzzle.cs](Assets/scripts/ClockPuzzle.cs), `Clock Puzzle` in the scene |
| Rotary phone → screwdriver top | Start with a fingertip on a digit, turn clockwise to the yellow stop, and lift when the digit turns green. The dial returns after release. The scene clears a partial number after **30 seconds** and submits automatically after three digits. **666** releases the existing grabbable top half from `Phone Reward Drop Point` below the ceiling above the desk. The Rolodex shows **666** for the compartment. The scene also requests 3 seconds of strong vibration on solve. | [RotaryPhonePuzzle.cs](Assets/scripts/RotaryPhonePuzzle.cs), `PhoneDiscHolder`, `Phone Reward Drop Point`, and the scene's Rolodex text override |
| Screwdriver assembly | Hold one half in each hand and align the joins. A preview of the top appears on the bottom when the parts are close. Release the top while still holding the bottom to snap them together. The bottom remains the grabbable object for the completed tool. | [SonicScrewdriverAssembly.cs](Assets/scripts/SonicScrewdriverAssembly.cs) on the bottom half |
| Final door | Insert the clock key physically. The socket parents the inserted key so it follows the door. Enter **12021975** and submit with the key inserted. The keypad shows entered digits and the next slot. Buttons have short press travel, color feedback and a 3D click with randomized pitch. The door's scene event fires the Animator's `Open` trigger and calls `GameManager.WinGame()`. | [DoorKeySocket.cs](Assets/scripts/DoorKeySocket.cs), [FinalDoorPuzzle.cs](Assets/scripts/FinalDoorPuzzle.cs), [KeypadButton.cs](Assets/scripts/KeypadButton.cs) |
| Session timer and audio | The scene countdown is **900 seconds (15:00)**. Scene events wire up timer start, win handling and timeout. Two bottle setups use collision events to trigger spatial audio. The scene's `GameManager` mute duration is **10 seconds** even though the helper is named `MuteAudioForOneSecond`. | [GameManager.cs](Assets/scripts/GameManager.cs), [CountdownTimer.cs](Assets/scripts/timer/CountdownTimer.cs), bottle AudioSource components |

## Next work

1. **Playtest the phone on the headset.** Dial a wrong number, release one digit early, then dial **666**. Check that the dial keeps tracking across the sweep, returns after each release, and drops the top once in a reachable spot. The script has touch, release and submit logs. The release log currently reads the pointer and digit after clearing them, so use the captured release values if diagnosing missed digits.
2. **Finish the UV clue and second screwdriver reward.** `PosterUVPuzzle` currently checks an item ID in `PuzzleProgress`. Physical assembly exposes `IsAssembled` and `onAssembled`, and the scene has no listener on that event. Wire the assembled physical tool to reveal the hidden clue when aimed at it. If that clue supplies the final door code, use **12021975** or update the door to match. Confirm the intended source for the bottom half. `ColorCountPuzzle` and `SonicCombiner` also exist as scripts without bindings in `SampleScene`.
3. **Run through the whole room on the headset.** Check the clock reveal and haptics, screwdriver preview and release, key alignment and parenting as the door opens, keypad travel and clicks, win and timeout, and the difference in bottle volume near and far. Reconcile the current mute duration and clock vibration duration with the requested **1 second** and **5 seconds**.
4. **Replace the temporary ceiling drop when the compartment is ready.** Keep the same top-half object referenced by the assembly component, and use the phone's solved event to trigger the compartment.
5. **Sync the design and Trello with the scene.** Update the class diagram and script asset list with the current XR components and the 15-minute timer. Check with teammates on wireframes, the flowchart, menus and the remaining 3D assets, including the compartment. Trello and teammate progress were outside this handoff check.

## Verification

This handoff reflects the saved scene and source files. The initial phone implementation compiled and its serialized references were checked at the time. This handoff involved a static inspection of the current files, with no new Unity or headset run.
