using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NullSector.Editor
{
    public static class GolemAnimationBuilder
    {
        private const string AnimFolder = "Assets/Animations/MechaGolem";
        private const string ControllerPath = AnimFolder + "/Golem.controller";
        private const string GolemRoot = "Assets/Mecha-stone Golem 0.1";
        private const string CharacterPath = GolemRoot + "/PNG sheet/Character_sheet.png";
        private const string LaserPath = GolemRoot + "/weapon PNG/Laser_sheet.png";
        private const string GlowPath = GolemRoot + "/weapon PNG/arm_projectile_glowing.png";
        private const string ImportHint = "Run Tools > Null Sector > Import Mecha-Stone Golem first.";

        private struct ClipSpec
        {
            internal string ClipName { get; set; }
            internal string Prefix { get; set; }
            internal int ExpectedFrames { get; set; }
            internal float Fps { get; set; }
            internal WrapMode Wrap { get; set; }
            internal bool Reverse { get; set; }
        }

        private static readonly ClipSpec[] CharacterClips =
        {
            new ClipSpec { ClipName = "Golem_Idle", Prefix = "idle_", ExpectedFrames = 4, Fps = 8f, Wrap = WrapMode.Loop },
            new ClipSpec { ClipName = "Golem_Glow", Prefix = "glow_", ExpectedFrames = 8, Fps = 10f, Wrap = WrapMode.Loop },
            new ClipSpec { ClipName = "Golem_Shoot", Prefix = "shoot_", ExpectedFrames = 9, Fps = 12f, Wrap = WrapMode.Once },
            new ClipSpec { ClipName = "Golem_Immune", Prefix = "immune_", ExpectedFrames = 8, Fps = 10f, Wrap = WrapMode.Once },
            new ClipSpec { ClipName = "Golem_Melee", Prefix = "melee_", ExpectedFrames = 7, Fps = 14f, Wrap = WrapMode.Once },
            new ClipSpec { ClipName = "Golem_LaserCast", Prefix = "laser_cast_", ExpectedFrames = 7, Fps = 10f, Wrap = WrapMode.Once },
            new ClipSpec { ClipName = "Golem_ShieldCast", Prefix = "shield_cast_", ExpectedFrames = 10, Fps = 10f, Wrap = WrapMode.Once },
            new ClipSpec { ClipName = "Golem_Death", Prefix = "death_", ExpectedFrames = 14, Fps = 12f, Wrap = WrapMode.ClampForever },
            new ClipSpec { ClipName = "Golem_Appear", Prefix = "death_", ExpectedFrames = 14, Fps = 12f, Wrap = WrapMode.Once, Reverse = true }
        };

        private static readonly ClipSpec[] LaserClips =
        {
            new ClipSpec { ClipName = "Golem_LaserBeam", Prefix = "laser_beam_", ExpectedFrames = 14, Fps = 12f, Wrap = WrapMode.Loop }
        };

        private static readonly ClipSpec[] GlowClips =
        {
            new ClipSpec { ClipName = "Golem_ArmGlow", Prefix = "arm_glow_", ExpectedFrames = 6, Fps = 12f, Wrap = WrapMode.Loop }
        };

        private static readonly string[] StateNames =
        {
            "Idle", "Glow", "Shoot", "Immune", "Melee", "LaserCast",
            "ShieldCast", "LaserBeam", "ArmGlow", "Death", "Appear"
        };

        private static readonly string[] ToIdleStates =
        {
            "Shoot", "Melee", "Immune", "ShieldCast", "Appear"
        };

        private static readonly string[] LoopStates =
        {
            "Idle", "Glow", "LaserBeam", "ArmGlow"
        };

        [MenuItem("Tools/Null Sector/Build Mecha-Stone Golem Animations")]
        public static void Build()
        {
            EnsureFolders();

            Sprite[] characterSprites = LoadSprites(CharacterPath, "Character sheet");
            Sprite[] laserSprites = LoadSprites(LaserPath, "Laser sheet");
            Sprite[] glowSprites = LoadSprites(GlowPath, "Arm glow sheet");

            BuildClips(CharacterClips, characterSprites);
            BuildClips(LaserClips, laserSprites);
            BuildClips(GlowClips, glowSprites);

            BuildController();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Clips=11, States=11, Default=Idle");
        }

        [MenuItem("Tools/Null Sector/Validate Mecha-Stone Golem Animations")]
        public static void Validate()
        {
            foreach (ClipSpec spec in AllClips())
            {
                ValidateClip(spec);
            }

            ValidateController();
        }

        private static IEnumerable<ClipSpec> AllClips()
        {
            return CharacterClips.Concat(LaserClips).Concat(GlowClips);
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Animations"))
            {
                AssetDatabase.CreateFolder("Assets", "Animations");
            }

            if (!AssetDatabase.IsValidFolder(AnimFolder))
            {
                AssetDatabase.CreateFolder("Assets/Animations", "MechaGolem");
            }
        }

        private static Sprite[] LoadSprites(string path, string label)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            Sprite[] sprites = assets == null ? null : assets.OfType<Sprite>().ToArray();
            if (sprites == null || sprites.Length == 0)
            {
                Debug.LogError("GolemAnimationBuilder: no sprites at " + path + " (" + label + "). " + ImportHint);
                return new Sprite[0];
            }

            return sprites;
        }

        private static void BuildClips(IEnumerable<ClipSpec> specs, Sprite[] sprites)
        {
            if (sprites == null || sprites.Length == 0)
            {
                return;
            }

            foreach (ClipSpec spec in specs)
            {
                List<Sprite> frames = SelectFrames(spec, sprites);
                if (frames.Count != spec.ExpectedFrames)
                {
                    continue;
                }

                if (spec.Reverse)
                {
                    frames.Reverse();
                }

                WriteClip(spec, frames);
            }
        }

        private static List<Sprite> SelectFrames(ClipSpec spec, Sprite[] sprites, bool logMismatch = true)
        {
            List<Sprite> frames = sprites
                .Where(sprite => sprite != null && HasIndexSuffix(sprite.name, spec.Prefix))
                .OrderBy(sprite => GetIndexSuffix(sprite.name, spec.Prefix))
                .ToList();

            if (logMismatch && frames.Count != spec.ExpectedFrames)
            {
                Debug.LogError("GolemAnimationBuilder: " + spec.ClipName + " expected " + spec.ExpectedFrames +
                               " sprites for prefix " + spec.Prefix + ", found " + frames.Count + ". " + ImportHint);
            }

            return frames;
        }

        private static bool HasIndexSuffix(string spriteName, string prefix)
        {
            int index;
            return TryGetIndexSuffix(spriteName, prefix, out index);
        }

        private static int GetIndexSuffix(string spriteName, string prefix)
        {
            int index;
            return TryGetIndexSuffix(spriteName, prefix, out index) ? index : int.MaxValue;
        }

        private static bool TryGetIndexSuffix(string spriteName, string prefix, out int index)
        {
            index = -1;
            if (string.IsNullOrEmpty(spriteName) || string.IsNullOrEmpty(prefix) ||
                !spriteName.StartsWith(prefix, StringComparison.Ordinal))
            {
                return false;
            }

            string suffix = spriteName.Substring(prefix.Length);
            return int.TryParse(suffix, out index);
        }

        private static void WriteClip(ClipSpec spec, IReadOnlyList<Sprite> frames)
        {
            if (frames == null || frames.Count == 0)
            {
                Debug.LogError("GolemAnimationBuilder: no frames for " + spec.ClipName + ". " + ImportHint);
                return;
            }

            string path = ClipPath(spec.ClipName);
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip { name = spec.ClipName };
                AssetDatabase.CreateAsset(clip, path);
            }

            clip.frameRate = spec.Fps;
            clip.wrapMode = spec.Wrap;

            EditorCurveBinding binding = SpriteBinding();
            AnimationUtility.SetObjectReferenceCurve(clip, binding, null);

            ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[frames.Count + 1];
            for (int i = 0; i < frames.Count; i++)
            {
                keys[i] = new ObjectReferenceKeyframe { time = i / spec.Fps, value = frames[i] };
            }

            keys[frames.Count] = new ObjectReferenceKeyframe
            {
                time = frames.Count / spec.Fps,
                value = frames[frames.Count - 1]
            };

            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            EditorUtility.SetDirty(clip);
        }

        private static EditorCurveBinding SpriteBinding()
        {
            return EditorCurveBinding.FloatCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
        }

        private static string ClipPath(string clipName)
        {
            return AnimFolder + "/" + clipName + ".anim";
        }

        private static string GetSourcePath(ClipSpec spec)
        {
            if (CharacterClips.Any(item => item.ClipName == spec.ClipName))
            {
                return CharacterPath;
            }

            if (LaserClips.Any(item => item.ClipName == spec.ClipName))
            {
                return LaserPath;
            }

            if (GlowClips.Any(item => item.ClipName == spec.ClipName))
            {
                return GlowPath;
            }

            return null;
        }

        private static bool NearlyEqual(float a, float b)
        {
            return Mathf.Abs(a - b) < 0.0001f;
        }

        private static void BuildController()
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            }

            if (controller == null)
            {
                Debug.LogError("GolemAnimationBuilder: could not create controller at " + ControllerPath);
                return;
            }

            AnimatorControllerLayer[] layers = controller.layers;
            if (layers == null || layers.Length == 0)
            {
                controller.AddLayer("Base Layer");
                layers = controller.layers;
            }

            if (layers == null || layers.Length == 0 || layers[0].stateMachine == null)
            {
                Debug.LogError("GolemAnimationBuilder: controller has no base state machine.");
                return;
            }

            AnimatorStateMachine machine = layers[0].stateMachine;
            ResetStateMachine(machine);

            foreach (string stateName in StateNames)
            {
                AnimatorState state = machine.AddState(stateName);
                state.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath("Golem_" + stateName));
            }

            machine.defaultState = FindState(machine, "Idle");
            if (machine.defaultState == null)
            {
                Debug.LogError("GolemAnimationBuilder: default state Idle not found.");
            }

            foreach (string stateName in ToIdleStates)
            {
                AddTransition(machine, stateName, "Idle", 1f, 0.03f);
            }

            AddTransition(machine, "LaserCast", "LaserBeam", 1f, 0f);
            EditorUtility.SetDirty(controller);
        }

        private static void ResetStateMachine(AnimatorStateMachine machine)
        {
            machine.defaultState = null;
            machine.states = new ChildAnimatorState[0];
            machine.anyStateTransitions = new AnimatorStateTransition[0];
            machine.entryTransitions = new AnimatorTransition[0];
        }

        private static AnimatorState FindState(AnimatorStateMachine machine, string stateName)
        {
            if (machine == null || machine.states == null)
            {
                return null;
            }

            ChildAnimatorState entry = machine.states.FirstOrDefault(item =>
                item.state != null && string.Equals(item.state.name, stateName, StringComparison.Ordinal));
            return entry.state;
        }

        private static void AddTransition(AnimatorStateMachine machine, string from, string to,
            float exitTime, float duration)
        {
            AnimatorState source = FindState(machine, from);
            AnimatorState target = FindState(machine, to);
            if (source == null || target == null)
            {
                Debug.LogError("GolemAnimationBuilder: cannot add transition " + from + " -> " + to);
                return;
            }

            AnimatorStateTransition transition = source.AddTransition(target);
            transition.hasExitTime = true;
            transition.exitTime = exitTime;
            transition.hasFixedDuration = true;
            transition.duration = duration;
        }

        private static void ValidateClip(ClipSpec spec)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath(spec.ClipName));
            if (clip == null)
            {
                LogClipResult(spec.ClipName, false, "asset missing");
                return;
            }

            List<string> errors = new List<string>();
            if (!Mathf.Approximately(clip.frameRate, spec.Fps))
            {
                errors.Add("fps=" + clip.frameRate + " expected=" + spec.Fps);
            }

            if (clip.wrapMode != spec.Wrap)
            {
                errors.Add("wrap=" + clip.wrapMode + " expected=" + spec.Wrap);
            }

            string sourcePath = GetSourcePath(spec);
            UnityEngine.Object[] sourceAssets = string.IsNullOrEmpty(sourcePath)
                ? null
                : AssetDatabase.LoadAllAssetsAtPath(sourcePath);
            Sprite[] source = sourceAssets == null ? null : sourceAssets.OfType<Sprite>().ToArray();
            List<Sprite> expectedFrames = new List<Sprite>();
            if (source == null || source.Length == 0)
            {
                errors.Add("source sprites missing");
            }
            else
            {
                expectedFrames = SelectFrames(spec, source, false);
                if (expectedFrames.Count != spec.ExpectedFrames)
                {
                    errors.Add("expected sprites=" + expectedFrames.Count + " " + ImportHint);
                }

                if (spec.Reverse)
                {
                    expectedFrames.Reverse();
                }
            }

            ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, SpriteBinding());
            int expectedKeys = spec.ExpectedFrames + 1;
            if (keys == null)
            {
                errors.Add("curve missing");
            }
            else
            {
                if (keys.Length != expectedKeys)
                {
                    errors.Add("keyframes=" + keys.Length + " expected=" + expectedKeys);
                }

                bool canCheckSprites = expectedFrames.Count == spec.ExpectedFrames;
                int checkCount = Mathf.Min(keys.Length, expectedKeys);
                for (int i = 0; i < checkCount; i++)
                {
                    float expectedTime = i < spec.ExpectedFrames ? i / spec.Fps : spec.ExpectedFrames / spec.Fps;
                    if (!NearlyEqual(keys[i].time, expectedTime))
                    {
                        errors.Add("time[" + i + "]=" + keys[i].time + " expected=" + expectedTime);
                    }

                    int spriteIndex = Mathf.Min(i, spec.ExpectedFrames - 1);
                    if (canCheckSprites && keys[i].value != expectedFrames[spriteIndex])
                    {
                        errors.Add("sprite[" + i + "] mismatch");
                    }
                    else if (keys[i].value == null)
                    {
                        errors.Add("null sprite at key " + i);
                    }
                }
            }

            LogClipResult(spec.ClipName, errors.Count == 0,
                errors.Count == 0 ? spec.ExpectedFrames + " frames" : string.Join(", ", errors));
        }

        private static void LogClipResult(string clipName, bool pass, string detail)
        {
            if (pass)
            {
                Debug.Log("PASS Clip " + clipName + ": " + detail);
            }
            else
            {
                Debug.LogError("FAIL Clip " + clipName + ": " + detail);
            }
        }

        private static void ValidateController()
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                Debug.LogError("FAIL Controller: asset missing");
                return;
            }

            AnimatorControllerLayer[] layers = controller.layers;
            if (layers == null || layers.Length == 0 || layers[0].stateMachine == null)
            {
                Debug.LogError("FAIL Controller: base state machine missing");
                return;
            }

            AnimatorStateMachine machine = layers[0].stateMachine;
            List<string> errors = new List<string>();

            if (controller.parameters == null || controller.parameters.Length != 0)
            {
                errors.Add("parameters != 0");
            }

            int stateCount = machine.states == null ? 0 : machine.states.Length;
            if (stateCount != StateNames.Length)
            {
                errors.Add("states=" + stateCount + " expected=" + StateNames.Length);
            }

            foreach (string stateName in StateNames)
            {
                AnimatorState state = FindState(machine, stateName);
                if (state == null)
                {
                    errors.Add("missing state " + stateName);
                    continue;
                }

                string expectedClip = "Golem_" + stateName;
                if (state.motion == null || !string.Equals(state.motion.name, expectedClip, StringComparison.Ordinal))
                {
                    errors.Add(stateName + " motion != " + expectedClip);
                }
            }

            if (machine.defaultState == null || !string.Equals(machine.defaultState.name, "Idle", StringComparison.Ordinal))
            {
                errors.Add("default != Idle");
            }

            foreach (string stateName in ToIdleStates)
            {
                ValidateTransition(machine, stateName, "Idle", 0.03f, errors);
            }

            ValidateTransition(machine, "LaserCast", "LaserBeam", 0f, errors);

            AnimatorState death = FindState(machine, "Death");
            if (death != null && death.transitions != null && death.transitions.Length != 0)
            {
                errors.Add("Death has outgoing transitions");
            }

            foreach (string stateName in LoopStates)
            {
                AnimatorState state = FindState(machine, stateName);
                if (state != null && state.transitions != null && state.transitions.Length != 0)
                {
                    errors.Add(stateName + " has outgoing transitions");
                }
            }

            if (errors.Count == 0)
            {
                Debug.Log("PASS Controller: 11 states, Default=Idle");
            }
            else
            {
                Debug.LogError("FAIL Controller: " + string.Join(", ", errors));
            }
        }

        private static void ValidateTransition(AnimatorStateMachine machine, string from, string to,
            float expectedDuration, List<string> errors)
        {
            AnimatorState source = FindState(machine, from);
            if (source == null)
            {
                errors.Add("missing source " + from);
                return;
            }

            AnimatorStateTransition[] transitions = source.transitions;
            if (transitions == null)
            {
                errors.Add("no transitions from " + from);
                return;
            }

            bool found = transitions.Any(transition =>
                transition != null &&
                transition.hasExitTime &&
                NearlyEqual(transition.exitTime, 1f) &&
                transition.hasFixedDuration &&
                NearlyEqual(transition.duration, expectedDuration) &&
                transition.destinationState != null &&
                string.Equals(transition.destinationState.name, to, StringComparison.Ordinal));

            if (!found)
            {
                errors.Add("missing transition " + from + " -> " + to + " (duration=" + expectedDuration + ")");
            }
        }
    }
}
