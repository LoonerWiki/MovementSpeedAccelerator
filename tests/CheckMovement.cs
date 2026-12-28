// Loaded only in the disposable test player. Measure actual camera travel.
using System;
using System.Collections;
using System.IO;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[BepInPlugin("local.balloonpump.checkmovement", "Check Movement", "1.0.0")]
public sealed class CheckMovement : BaseUnityPlugin
{
    Keyboard keyboard;
    void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
    static float Horizontal(Vector3 velocity) => new Vector2(velocity.x, velocity.z).magnitude;

    static void Near(float actual, float expected, string label)
    {
        if (!(Mathf.Abs(actual - expected) < .005f))
            throw new Exception($"{label}: expected {expected:R}, got {actual:R}");
    }

    IEnumerator Start()
    {
        Application.runInBackground = true;
        var test = Run();
        while (true) {
            try {
                if (!test.MoveNext()) break;
            } catch (Exception e) {
                File.WriteAllText("result.txt", "FAIL: " + e + "\n");
                Application.Quit(1);
                yield break;
            }
            yield return test.Current;
        }
        File.WriteAllText("result.txt", "PASS: walking, diagonal movement, sprint, jump, flight, caps, release, hover, descent, settings and landing.\n");
        Application.Quit();
    }

    IEnumerator Run()
    {
        var plugin = Chainloader.PluginInfos["local.balloonpump.flightacceleration"];
        if (plugin.Metadata.Name != "Movement speed accelerator")
            throw new Exception("Unexpected plugin name: " + plugin.Metadata.Name);

        BalloonSimulator sim;
        var loading = AccessTools.PropertyGetter(typeof(BalloonSimulator), "IsLoading");
        while (!(sim = FindAnyObjectByType<BalloonSimulator>()) || (bool)loading.Invoke(sim, null))
            yield return null;

        AccessTools.Method(typeof(BalloonSimulator), "SelectRoom").Invoke(sim,
            new object[] {BasementRoom.RoomKind.OpenSpace});
        Time.captureFramerate = 30;
        keyboard = InputSystem.AddDevice<Keyboard>();
        keyboard.MakeCurrent();
        yield return null;

        var camera = Camera.main.transform;
        var before = camera.position;
        float groundHeight = before.y;
        foreach (bool sprint in new[] {false, true}) {
            string mode = sprint ? "Sprint" : "Walk";
            if (sprint) Keys(Key.D, Key.LeftShift);
            else Keys(Key.D);
            float last = 0f;
            for (int tick = 0; tick <= 65; tick++) {
                if (tick == 20 && !sprint) Keys(Key.D, Key.S);
                before = camera.position;
                yield return null;
                float speed = Horizontal((camera.position - before) * 30);
                if (speed < last - .001f) throw new Exception(mode + " slowed during hold");
                last = speed;
                if (tick == 0) Near(speed, sprint ? 5.4f : 3f, mode + " start");
                if (tick == 30) Near(speed, sprint ? 8.7f : 7.5f, mode + " halfway");
                if (tick >= 60) Near(speed, 12f, mode + " cap");
                if (tick % 30 == 0) Logger.LogInfo($"{mode} at {tick / 30}s: {speed:F2} m/s");
            }
            if (!sprint) {
                Keys();
                before = camera.position;
                yield return null;
                Near(Horizontal((camera.position - before) * 30), 0f, "Walk release");
            }
        }

        before = camera.position;
        Keys(Key.Space, Key.D);
        yield return null;
        if (sim.IsFlying || sim.IsGrounded) throw new Exception("First press should jump");
        Near(Horizontal((camera.position - before) * 30), 3f, "Walking boost ended on jump");
        Near((camera.position.y - before.y) * 30, 4.2f - 14f / 30, "Ground jump");
        Keys();
        yield return null;
        Keys(Key.Space, Key.W);
        float previous = 0f;
        for (int tick = 1; tick <= 75; tick++) {
            before = camera.position;
            yield return null;
            if (!sim.IsFlying) throw new Exception("Second press should fly");
            Vector3 velocity = (camera.position - before) * 30;
            Near(Horizontal(velocity), 4.5f, "Normal forward speed");
            if (velocity.y < previous - .001f) throw new Exception("Climb slowed during hold");
            previous = velocity.y;
            // At 30 Hz, takeoff reaches the game's normal 2.6 m/s on frame 7.
            if (tick <= 7) Near(velocity.y, Mathf.Min(2.6f, tick * .4f), "Takeoff");
            if (tick == 22) Near(velocity.y, 3.81875f, "Quarter ramp");
            if (tick == 37) Near(velocity.y, 6.5f, "Half ramp");
            if (tick >= 67) Near(velocity.y, 10.4f, "Speed cap");
            if (tick >= 7 && (tick - 7) % 30 == 0)
                Logger.LogInfo($"At {(tick - 7) / 30}s after takeoff: {velocity.y:F2} m/s");
        }

        Keys();
        before = camera.position;
        yield return null;
        Near((camera.position.y - before.y) * 30, 2.2f, "Normal braking");
        Keys(Key.Space);
        before = camera.position;
        yield return null;
        Near((camera.position.y - before.y) * 30, 2.6f, "New hold after one-frame release");
        Keys();
        for (int i = 0; i < 8; i++) yield return null;
        before = camera.position;
        yield return null;
        Near(camera.position.y, before.y, "Hover");
        Keys(Key.LeftShift);
        for (int i = 0; i < 7; i++) yield return null;
        before = camera.position;
        yield return null;
        Near((camera.position.y - before.y) * 30, -2.6f, "Normal descent");

        // Exercise the touch rise path and optional horizontal boost at 60 Hz.
        Keys(Key.W);
        Time.captureFramerate = 60;
        var config = plugin.Instance.Config;
        config["Flight", "MaxMultiplier"].BoxedValue = 2f;
        config["Flight", "RampSeconds"].BoxedValue = .5f;
        config["Flight", "BoostHorizontal"].BoxedValue = true;
        for (int i = 0; i < 15; i++) yield return null;
        var rise = AccessTools.Field(typeof(BalloonSimulator), "riseTouch");
        rise.SetValue(sim, 1);
        for (int tick = 1; tick <= 43; tick++) {
            before = camera.position;
            yield return null;
            if (tick != 28 && tick != 43) continue;
            Vector3 velocity = (camera.position - before) * 60;
            float scale = tick == 28 ? 1.5f : 2f;
            Near(velocity.y, 2.6f * scale, "Touch rise");
            Near(Horizontal(velocity), 4.5f * scale, "Horizontal boost");
        }
        rise.SetValue(sim, -1);
        Keys(Key.Space);
        yield return null;
        Keys();
        yield return null;
        Keys(Key.Space);
        yield return null;
        if (sim.IsFlying) throw new Exception("Double-tap should stop flight");
        Keys();
        Time.captureFramerate = 15;
        for (int i = 0; i < 60 && !sim.IsGrounded; i++) yield return null;
        if (!sim.IsGrounded) throw new Exception("Did not land");
        Near(camera.position.y, groundHeight, "Landing height");

        // The same custom multiplier and duration apply to a half-tilted stick.
        Time.captureFramerate = 30;
        var stick = AccessTools.Field(typeof(BalloonSimulator), "stickInput");
        stick.SetValue(sim, Vector2.right * .5f);
        for (int tick = 0; tick <= 15; tick++) {
            before = camera.position;
            yield return null;
            float speed = Horizontal((camera.position - before) * 30);
            if (tick == 0) Near(speed, 1.5f, "Half stick after landing");
            if (tick == 15) Near(speed, 3f, "Half stick at configured cap");
        }
        stick.SetValue(sim, Vector2.zero);
        InputSystem.RemoveDevice(keyboard);
    }
}
