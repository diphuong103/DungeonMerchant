using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Cainos.PixelArtTopDown_Basic;
using DungeonMerchant.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Runs the actual controller's sprite playback against the imported art in an isolated preview scene.
// No input, save agents, gameplay scene edits or Play Mode are needed for this deterministic check.
[InitializeOnLoad]
public static class PlayerLocomotionValidation
{
    private const string Request = "Library/PlayerLocomotionValidation.request";
    private const string Output = "Artifacts/PlayerLocomotion";
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly Type ControllerType = typeof(TopDownCharacterController);
    private static readonly MethodInfo Playback = ControllerType.GetMethod("UpdateLocomotionSprite", PrivateInstance);
    private static readonly MethodInfo Facing = ControllerType.GetMethod("ResolveLocomotionFacing", BindingFlags.Static | BindingFlags.NonPublic);
    private static readonly Vector2[] Directions = { Vector2.down, Vector2.left, Vector2.right, Vector2.up };
    private static readonly string[] DirectionNames = { "Down", "Left", "Right", "Up" };

    [Serializable] private sealed class Report
    {
        public bool passed;
        public string error;
        public int playbackCases;
        public int movementCases;
        public double maxDistanceError;
        public List<MovementMeasurement> movement = new List<MovementMeasurement>();
        public List<string> checks = new List<string>();
        public List<string> artLimitations = new List<string>();
    }
    [Serializable] private sealed class MovementMeasurement
    {
        public string profile, direction;
        public bool sprint;
        public float velocityX, velocityY, speed;
        public double distanceInTwoSeconds, timeToAdjacentCell;
    }
    [Serializable] private sealed class Sample
    {
        public string texture;
        public float x, y, w, h, pivotX, pivotY, ppu;
        public bool flip;
    }
    [Serializable] private sealed class Clip
    {
        public string profile, direction;
        public bool sprint;
        public Sample[] frames;
    }
    [Serializable] private sealed class Review
    {
        public int fps = 24;
        public List<Clip> clips = new List<Clip>();
    }

    static PlayerLocomotionValidation()
    {
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(Request)) return;
            File.Delete(Request);
            Run();
        };
    }

    [MenuItem("Dungeon Merchant/Player Animations/Validate Four Direction Locomotion")]
    public static void Run()
    {
        Directory.CreateDirectory(Output);
        var report = new Report();
        Scene scene = default;
        try
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Run this check outside Play Mode.");
            var db = AssetDatabase.LoadAssetAtPath<PlayerWeaponVisualDatabase>("Assets/Game/Resources/PlayerWeaponVisualDatabase.asset");
            Require(db != null && db.weaponProfiles.Length == 8, "Expected base + eight weapon profiles.");
            scene = EditorSceneManager.NewPreviewScene();
            var go = new GameObject("Locomotion validation only");
            SceneManager.MoveGameObjectToScene(go, scene);
            var renderer = go.AddComponent<SpriteRenderer>();
            var controller = go.AddComponent<TopDownCharacterController>();
            Set(controller, "visualDatabase", db);
            Set(controller, "spriteRenderer", renderer);
            Set(controller, "body", go.GetComponent<Rigidbody2D>());
            go.GetComponent<Rigidbody2D>().simulated = false;
            go.GetComponent<Animator>().enabled = false;
            var profiles = new List<WeaponVisualProfile> { null };
            profiles.AddRange(db.weaponProfiles);
            ValidateMovement(controller, profiles, report);
            var review = new Review();
            foreach (var profile in profiles)
            {
                string label = profile == null ? "Unarmed" : profile.itemId;
                var walk = profile == null ? db.baseWalk4Dir : profile.walk4Dir;
                var run = profile == null ? db.baseRun : profile.runSprites;
                var run4 = profile == null ? db.baseRun4Dir : profile.run4Dir;
                Require(walk != null && walk.Length >= 16 && walk.Length % 4 == 0 && walk.All(s => s != null), label + " missing walk directions.");
                Require(run != null && run.Length >= 4 && run.All(s => s != null), label + " missing side run art.");
                if (run4 == null || run4.Length < 16)
                    report.artLimitations.Add(label + ": vertical sprint uses the four-pose walk at sprint cadence; complete directional run art is unavailable.");
                Set(controller, "activeProfile", profile);
                for (int direction = 0; direction < 4; direction++)
                for (int gait = 0; gait < 2; gait++)
                {
                    bool sprint = gait == 1;
                    bool sideRun = sprint && direction > 0 && direction < 3 && (run4 == null || run4.Length < 16);
                    Sprite[] sheet = sprint && run4 != null && run4.Length >= 16 ? run4 : sideRun ? run : walk;
                    int count = sideRun ? sheet.Length : sheet.Length / 4;
                    int offset = sideRun ? 0 : direction * count;
                    foreach (int fps in new[] { 30, 60, 120 })
                    {
                        Set(controller, "lastFacing", Directions[direction]);
                        Set(controller, "movement", Directions[direction]);
                        Set(controller, "isSprinting", sprint);
                        Set(controller, "locomotionPhase", 0.25d);
                        var seen = new HashSet<Sprite>();
                        for (int step = 0; step < fps; step++)
                        {
                            Tick(controller, true, 1f, 1f / fps);
                            Require(Array.IndexOf(sheet, renderer.sprite, offset, count) >= offset,
                                label + " selected a sprite from the wrong direction/gait.");
                            Require(renderer.flipX == (sideRun && direction == 1), label + " incorrect left/right flip.");
                            seen.Add(renderer.sprite);
                        }
                        Require(seen.Count >= 4, label + " still has a two-pose stride.");
                        Require(Math.Abs(Phase(controller) - 0.25d) < 0.00001d, "Stride duration varies by display FPS.");
                        report.playbackCases++;
                    }
                    Set(controller, "locomotionPhase", 0.25d);
                    var clip = new Clip { profile = label, direction = DirectionNames[direction], sprint = sprint, frames = new Sample[review.fps] };
                    for (int frame = 0; frame < clip.frames.Length; frame++)
                    {
                        Tick(controller, true, 1f, 1f / review.fps);
                        var sprite = renderer.sprite;
                        var rect = sprite.rect;
                        clip.frames[frame] = new Sample {
                            texture = AssetDatabase.GetAssetPath(sprite), x = rect.x, y = rect.y, w = rect.width, h = rect.height,
                            pivotX = sprite.pivot.x, pivotY = sprite.pivot.y, ppu = sprite.pixelsPerUnit, flip = renderer.flipX
                        };
                    }
                    review.clips.Add(clip);
                }
            }
            report.checks.Add("216 imported-art playback cases passed: nine profiles, four directions, walk/sprint at 30/60/120 FPS; every stride uses at least four poses.");
            Set(controller, "locomotionPhase", 0.63d);
            foreach (Vector2 direction in Directions)
            {
                Set(controller, "lastFacing", direction);
                Set(controller, "movement", direction);
                Set(controller, "isSprinting", false);
                Tick(controller, true, 1f, 0f);
                Set(controller, "isSprinting", true);
                Tick(controller, true, 1f, 0f);
                Require(Phase(controller) == 0.63d, "Turning or changing gait reset the stride.");
            }
            Tick(controller, false, 1f, 0.1f);
            Require(Phase(controller) == 0.63d, "Stopping lost the planted-foot phase.");
            report.checks.Add("Turns, sprint toggles, idle and zero delta time preserve stride phase.");
            Set(controller, "isSprinting", false);
            Set(controller, "movement", Vector2.right * 0.5f);
            Set(controller, "locomotionPhase", 0.25d);
            Tick(controller, true, 0.5f, 0.1f);
            Require(Math.Abs(Phase(controller) - 0.30d) < 0.00001d, "Analog/stair speed not reflected in cadence.");
            report.checks.Add("Half analog input and half stair speed correctly reduce cadence to one quarter.");
            Require(Resolve(new Vector2(1, 1).normalized, Vector2.right) == Vector2.right, "Keyboard diagonal lost horizontal facing.");
            Require(Resolve(new Vector2(1, 1).normalized, Vector2.up) == Vector2.up, "Keyboard diagonal lost vertical facing.");
            foreach (float offset in new[] { -0.03f, 0.03f, -0.01f, 0.01f })
            {
                Require(Resolve(new Vector2(0.7f + offset, 0.7f - offset), Vector2.right) == Vector2.right, "Analog diagonal flickers.");
                Require(Resolve(new Vector2(0.7f + offset, 0.7f - offset), Vector2.up) == Vector2.up, "Analog diagonal flickers.");
            }
            foreach (Vector2 from in Directions)
            foreach (Vector2 to in Directions)
                Require(Resolve(to, from) == to, "Cardinal direction did not turn immediately.");
            Require(Resolve(Vector2.right * 0.05f, Vector2.down) == Vector2.right, "Low analog input faces the wrong row.");
            report.checks.Add("All 16 cardinal turns respond immediately; diagonal ties/noise keep the previous axis.");
            // Exercise the old mismatch: a vertical-facing diagonal must not play a side run.
            Set(controller, "lastFacing", Vector2.up);
            Set(controller, "movement", new Vector2(1, 1).normalized);
            Set(controller, "isSprinting", true);
            Tick(controller, true, 1f, 0.1f);
            // Sprint uses directional run art when the profile has a full stride, otherwise the walk sheet.
            var lastProfile = profiles[profiles.Count - 1];
            var sprintSheet = lastProfile.run4Dir != null && lastProfile.run4Dir.Length >= 16 && lastProfile.run4Dir.Length % 4 == 0
                ? lastProfile.run4Dir
                : lastProfile.walk4Dir;
            Require(Array.IndexOf(sprintSheet, renderer.sprite) >= sprintSheet.Length * 3 / 4 && !renderer.flipX,
                "Diagonal sprint shows side artwork while facing up.");
            report.checks.Add("Diagonal sprint selects the resolved facing, independent of equal input-axis magnitudes.");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Characters/Player.prefab");
            Require(prefab.GetComponent<Rigidbody2D>().interpolation == RigidbodyInterpolation2D.Interpolate, "Player prefab lacks Rigidbody interpolation.");
            report.checks.Add("Player prefab has Rigidbody2D interpolation enabled.");
            File.WriteAllText(Output + "/playback.json", JsonUtility.ToJson(review));
            report.passed = true;
        }
        catch (Exception error)
        {
            report.error = error.ToString();
            Debug.LogException(error);
        }
        finally
        {
            if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
            File.WriteAllText(Output + "/validation.json", JsonUtility.ToJson(report, true));
        }
        Debug.Log("[PlayerLocomotionValidation] " + (report.passed ? "PASS" : "FAIL") + " - " + report.playbackCases + " playback / " + report.movementCases + " movement cases. " + Output + "/validation.json");
    }

    private static void ValidateMovement(TopDownCharacterController controller, List<WeaponVisualProfile> profiles, Report report)
    {
        var fixedUpdate = ControllerType.GetMethod("FixedUpdate", PrivateInstance);
        var velocity = ControllerType.GetMethod("GetLocomotionVelocity", PrivateInstance);
        var body = controller.GetComponent<Rigidbody2D>();
        Vector2[] inputs = {
            Vector2.down, Vector2.left, Vector2.right, Vector2.up,
            new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1)
        };
        string[] names = { "Down", "Left", "Right", "Up", "DownLeft", "DownRight", "UpLeft", "UpRight" };
        foreach (var profile in profiles)
        for (int gait = 0; gait < 2; gait++)
        {
            Set(controller, "activeProfile", profile);
            Set(controller, "isSprinting", gait == 1);
            double expectedSpeed = (profile == null ? 3.45f : 3f) * (gait == 1 ? 1.55f : 1f);
            for (int direction = 0; direction < inputs.Length; direction++)
            {
                // Deliberately pass raw keyboard diagonals: physics must also normalize them.
                Set(controller, "movement", inputs[direction]);
                foreach (int frequency in new[] { 30, 50, 120 })
                {
                    double x = 0d, y = 0d;
                    for (int step = 0; step < frequency * 2; step++)
                    {
                        fixedUpdate.Invoke(controller, null);
                        x += body.linearVelocity.x / (double)frequency;
                        y += body.linearVelocity.y / (double)frequency;
                    }
                    double distance = Math.Sqrt(x * x + y * y);
                    double error = Math.Abs(distance - expectedSpeed * 2d);
                    report.maxDistanceError = Math.Max(report.maxDistanceError, error);
                    Require(error < 0.00001d, "Straight and diagonal distances differ in FixedUpdate.");
                    Require(Math.Abs(body.linearVelocity.magnitude - expectedSpeed) < 0.00001d, "Diagonal changes total speed.");
                    bool diagonal = direction >= 4;
                    double cellTime = diagonal ? 1d / Math.Abs(body.linearVelocity.x) : 1d / body.linearVelocity.magnitude;
                    double expectedCellTime = (diagonal ? Math.Sqrt(2d) : 1d) / expectedSpeed;
                    Require(Math.Abs(cellTime - expectedCellTime) < 0.00001d, "Diagonal cell traversal is not Euclidean.");
                    if (frequency == 50)
                        report.movement.Add(new MovementMeasurement {
                            profile = profile == null ? "Unarmed" : profile.itemId, direction = names[direction], sprint = gait == 1,
                            velocityX = body.linearVelocity.x, velocityY = body.linearVelocity.y, speed = body.linearVelocity.magnitude,
                            distanceInTwoSeconds = distance, timeToAdjacentCell = cellTime
                        });
                    report.movementCases++;
                }
            }
        }
        report.checks.Add("432 flat-ground movement cases: nine profiles, eight directions, walk/sprint at 30/50/120 physics steps per second. Integrated FixedUpdate velocity gives equal distance in equal time.");
        report.checks.Add("A diagonal adjacent cell takes sqrt(2) times as long as a cardinal adjacent cell; diagonal input is not penalized twice.");
        Set(controller, "isSprinting", false);
        foreach (Vector2 direction in inputs)
        {
            Set(controller, "movement", direction.normalized * 0.25f);
            var result = (Vector2)velocity.Invoke(controller, new object[] { 0.7f });
            Require(Math.Abs(result.magnitude - 3f * 0.25f * 0.7f) < 0.00001d, "Normalization loses analog intensity or terrain slowdown.");
        }
        report.checks.Add("Quarter-strength analog input retains its magnitude in all eight directions, including the terrain multiplier.");
        // At the same world speed, a diagonal must not advance the walk cycle faster.
        foreach (Vector2 direction in inputs)
        {
            Set(controller, "movement", direction);
            Set(controller, "locomotionPhase", 0.25d);
            Tick(controller, true, 1f, 0.125f);
            Require(Math.Abs(Phase(controller) - 0.5d) < 0.00001d, "Diagonal animation cadence differs from straight movement.");
        }
        report.checks.Add("Animation cadence uses the same normalized velocity as physics, including raw keyboard diagonals.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
    private static void Set(TopDownCharacterController target, string field, object value) => ControllerType.GetField(field, PrivateInstance).SetValue(target, value);
    private static double Phase(TopDownCharacterController target) => (double)ControllerType.GetField("locomotionPhase", PrivateInstance).GetValue(target);
    private static Vector2 Resolve(Vector2 input, Vector2 previous) => (Vector2)Facing.Invoke(null, new object[] { input, previous });
    private static void Tick(TopDownCharacterController target, bool moving, float speed, float deltaTime) => Playback.Invoke(target, new object[] { moving, speed, deltaTime });
}
