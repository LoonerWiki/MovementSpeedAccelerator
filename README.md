# Movement speed accelerator 1.1.1

If you enjoy what you see here and would like to support me, you can use these links to donate to me: [Ko-fi](https://ko-fi.com/lnrwk), [Buy Me a Coffee](https://buymeacoffee.com/loonerwikif), or [PayPal](https://paypal.me/loonerwikisupport). Thank you for your consideration, and I do hope you enjoy what I did.

<p align="center">
  <img src="Wiki%20tan%20Money.webp" alt="Wiki-tan with money" width="256">
</p>

**Contact LoonerWiki:** [GitHub](https://github.com/LoonerWiki) · [X](https://x.com/loonerwiki) · [Bluesky](https://bsky.app/profile/loonerwiki.bsky.social) · [Telegram channel](https://t.me/loonerwiki) · Discord: `loonerwiki`

Hold a direction to walk faster or hold **Jump** in flight to climb faster. Both speeds increase smoothly to **4×** over two seconds. Try **M → Open Space** for enough room to reach top speed.

**Walking:** Hold **W**, **A**, **S** or **D**, or move the touch stick. You can turn or move diagonally without losing speed. Sprinting gives you a faster start and reaches the same top speed. Stopping or jumping resets the walking boost.

**Flying:** Tap **Space** to jump, then press it again in midair and **hold the second press**. On touch controls, hold **Rise** in flight. The boost begins after the usual 0.2-second takeoff. Release to hover and reset the boost. **Shift** descends, and double-tapping **Space** in flight stops flying.

| Time accelerating | Walking | Climbing |
| --- | --- | --- |
| Start | 3 m/s | 2.6 m/s |
| 1 second | 7.5 m/s | 6.5 m/s |
| 2 seconds and beyond | 12 m/s | 10.4 m/s |

## Settings

Close the game and edit `BepInEx/config/local.balloonpump.flightacceleration.cfg`. The plugin keeps the original filename so upgrades retain your settings. It creates this file on first launch if needed. If upgrading from 1.0.0, set `MaxMultiplier = 4` to replace the previous default of `3`.

| Setting | Default | Effect |
| --- | --- | --- |
| `MaxMultiplier` | `4` | Multiple of normal walking and climbing speeds, from 1 to 6. |
| `RampSeconds` | `2` | Time to reach top speed for both walking and climbing, from 0.25 to 10 seconds. |
| `BoostHorizontal` | `false` | Set to `true` to accelerate horizontal movement while climbing. Walking works with either setting. |

## Install or remove

With the game closed, put `MovementSpeedAccelerator.dll` in `BepInEx/plugins/`. If upgrading, remove the old `FlightAcceleration.dll` from that folder. Start the game with your modded launcher.

To uninstall, close the game and remove `MovementSpeedAccelerator.dll`. The plugin runs independently of the other mods.

Tested with the Linux x86-64 Mono build of Balloon Pump Simulator, Unity 6000.5.4f1 and BepInEx 5.4.23.6.
