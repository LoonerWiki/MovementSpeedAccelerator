using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

[BepInPlugin(Id, "Movement speed accelerator", "1.1.1")]
public sealed class MovementSpeedAccelerator : BaseUnityPlugin
{
    // Keep the original ID so BepInEx reuses existing settings on upgrade.
    const string Id = "local.balloonpump.flightacceleration";
    static ConfigEntry<float> maxMultiplier, rampSeconds;
    static ConfigEntry<bool> boostHorizontal;
    static float climbSpeed, walkSpeed;
    static readonly Ramp walking = new Ramp(), climbing = new Ramp();

    sealed class Ramp
    {
        int lastFrame = -2;
        double start;

        public float Step(float maximum)
        {
            // A frame without this movement ends the hold.
            int frame = Time.frameCount;
            double now = Time.timeAsDouble;
            if (frame != lastFrame + 1) start = now;
            lastFrame = frame;
            return Mathf.SmoothStep(1f, maximum, (float)(now - start) / rampSeconds.Value);
        }
    }

    void Awake()
    {
        maxMultiplier = Config.Bind("Flight", "MaxMultiplier", 4f, new ConfigDescription(
            "Maximum multiple of normal walking and climbing speeds.", new AcceptableValueRange<float>(1f, 6f)));
        rampSeconds = Config.Bind("Flight", "RampSeconds", 2f, new ConfigDescription(
            "Seconds to reach maximum speed from a walk or after takeoff.", new AcceptableValueRange<float>(.25f, 10f)));
        boostHorizontal = Config.Bind("Flight", "BoostHorizontal", false,
            "Also speed up horizontal movement while holding Jump in flight.");

        climbSpeed = (float)AccessTools.Field(typeof(BalloonSimulator), "FlyClimbSpeed").GetRawConstantValue();
        walkSpeed = (float)AccessTools.Field(typeof(BalloonSimulator), "WalkSpeed").GetRawConstantValue();
        new Harmony(Id).Patch(AccessTools.Method(typeof(BalloonSimulator), "MovementStep"),
            postfix: new HarmonyMethod(typeof(MovementSpeedAccelerator), nameof(Accelerate)));
    }

    static void Accelerate(BalloonSimulator __instance, float ___verticalSpeed,
                           ref float climb, ref Vector3 __result)
    {
        if (!__instance.IsFlying) {
            if (!__instance.IsGrounded || __result == Vector3.zero) return;

            // Sprint starts faster but reaches the same top speed. A partial
            // stick tilt keeps its share of the speed throughout the ramp.
            float stride = walkSpeed * Time.deltaTime;
            float sprint = Mathf.Max(1f, __result.magnitude / stride);
            __result *= walking.Step(Mathf.Max(1f, maxMultiplier.Value / sprint));
            return;
        }

        // Only a held rise reaches full climb speed. The game handles takeoff,
        // both input methods, menus and braking before this point.
        if (___verticalSpeed < climbSpeed || climb <= 0f) return;

        float multiplier = climbing.Step(maxMultiplier.Value);
        // Scale the requested step before collision checks. Keeping the game's
        // velocity intact preserves the usual stopping distance on release.
        climb *= multiplier;
        if (boostHorizontal.Value) __result *= multiplier;
    }
}
