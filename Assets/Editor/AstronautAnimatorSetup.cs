using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Crea clips y controller del Astronaut con los sprites existentes y lo asigna en 02 y 03.
/// Menú: Tools > Polish Initial Zone > Build Astronaut Animator
/// </summary>
public static class AstronautAnimatorSetup
{
    public const string ControllerPath = "Assets/Animations/Astronaut/Astronaut.controller";

    private const string AnimFolder = "Assets/Animations/Astronaut";
    private static readonly string[] ScenePaths = { "Assets/Scenes/02_SubnivelesCorp.unity", "Assets/Scenes/03_SubnivelesCorp.unity" };
    private const string SpriteFolder = "Assets/SpaceRunner/Astronaut/";

    private struct ClipSpec
    {
        internal string ClipName;
        internal string SpriteName;
        internal int ExpectedFrames;
        internal float Fps;
        internal WrapMode Wrap;
    }

    private static readonly ClipSpec[] Clips =
    {
        new ClipSpec { ClipName = "Astronaut_Idle", SpriteName = "Astronaut_Idle", ExpectedFrames = 6, Fps = 12f, Wrap = WrapMode.Loop },
        new ClipSpec { ClipName = "Astronaut_Run", SpriteName = "Astronaut_Run", ExpectedFrames = 6, Fps = 14f, Wrap = WrapMode.Loop },
        new ClipSpec { ClipName = "Astronaut_Jump", SpriteName = "Astronaut_Jump", ExpectedFrames = 5, Fps = 12f, Wrap = WrapMode.Once },
        new ClipSpec { ClipName = "Astronaut_Death", SpriteName = "Astronaut_Death", ExpectedFrames = 4, Fps = 10f, Wrap = WrapMode.ClampForever }
    };

    private static readonly string[] StateNames = { "Idle", "Run", "Jump", "Death" };

    [MenuItem("Tools/Polish Initial Zone/Build Astronaut Animator")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        EnsureFolders();

        int clipCount = 0;
        foreach (ClipSpec spec in Clips)
        {
            Sprite[] frames = LoadFrames(spec);
            if (frames.Length != spec.ExpectedFrames)
            {
                Debug.LogWarning("[AstronautAnimator] " + spec.ClipName + ": expected " + spec.ExpectedFrames +
                                 " sprites, found " + frames.Length + " at " + SpriteFolder + spec.SpriteName + ".png");
                continue;
            }

            if (WriteClip(spec, frames))
                clipCount++;
        }

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        UnityEngine.Object[] controllerAssets = AssetDatabase.LoadAllAssetsAtPath(ControllerPath);
        int assetStateCount = controllerAssets == null ? 0 : controllerAssets.OfType<AnimatorState>().Count();
        bool hasOrphanStates = assetStateCount != StateNames.Length;
        if (controller == null || !ControllerIsValid(controller) || hasOrphanStates)
        {
            if (hasOrphanStates)
                AssetDatabase.DeleteAsset(ControllerPath);
            controller = BuildController();
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        int assigned = 0;
        if (controller == null)
        {
            Debug.LogWarning("[AstronautAnimator] No controller available to assign.");
        }
        else
        {
            foreach (string scenePath in ScenePaths)
            {
                if (AssignToPlayer(controller, scenePath))
                    assigned++;
            }
        }

        int stateCount = CountStates(controller);
        Debug.Log("[AstronautAnimator] Clips=" + clipCount + ", States=" + stateCount +
                  ", Default=Idle, Assigned=" + assigned + "/" + ScenePaths.Length);
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Animations"))
            AssetDatabase.CreateFolder("Assets", "Animations");
        if (!AssetDatabase.IsValidFolder(AnimFolder))
            AssetDatabase.CreateFolder("Assets/Animations", "Astronaut");
    }

    private static Sprite[] LoadFrames(ClipSpec spec)
    {
        string path = SpriteFolder + spec.SpriteName + ".png";
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
        if (assets == null)
            return new Sprite[0];

        string prefix = spec.SpriteName + "_";
        return assets
            .OfType<Sprite>()
            .Where(sprite => sprite != null && HasIndexedName(sprite.name, prefix))
            .OrderBy(sprite => sprite.name, StringComparer.Ordinal)
            .Take(spec.ExpectedFrames)
            .ToArray();
    }

    private static bool HasIndexedName(string spriteName, string prefix)
    {
        if (string.IsNullOrEmpty(spriteName) || !spriteName.StartsWith(prefix, StringComparison.Ordinal))
            return false;
        return int.TryParse(spriteName.Substring(prefix.Length), out _);
    }

    private static bool WriteClip(ClipSpec spec, IReadOnlyList<Sprite> frames)
    {
        if (frames == null || frames.Count == 0)
            return false;

        string path = AnimFolder + "/" + spec.ClipName + ".anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip { name = spec.ClipName };
            AssetDatabase.CreateAsset(clip, path);
        }
        if (clip == null)
        {
            Debug.LogWarning("[AstronautAnimator] Could not create clip at " + path);
            return false;
        }

        clip.frameRate = spec.Fps;
        clip.wrapMode = spec.Wrap;

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = spec.Wrap == WrapMode.Loop || spec.Wrap == WrapMode.PingPong;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        EditorCurveBinding binding = EditorCurveBinding.FloatCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, null);

        ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[frames.Count + 1];
        for (int i = 0; i < frames.Count; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / spec.Fps, value = frames[i] };
        keys[frames.Count] = new ObjectReferenceKeyframe
        {
            time = frames.Count / spec.Fps,
            value = frames[frames.Count - 1]
        };

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
        EditorUtility.SetDirty(clip);
        return true;
    }

    private static AnimatorController BuildController()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        if (controller == null)
        {
            Debug.LogWarning("[AstronautAnimator] Could not create controller at " + ControllerPath);
            return null;
        }

        AnimatorControllerLayer[] layers = controller.layers;
        if (layers == null || layers.Length == 0)
        {
            controller.AddLayer("Base Layer");
            layers = controller.layers;
        }
        if (layers == null || layers.Length == 0 || layers[0].stateMachine == null)
        {
            Debug.LogWarning("[AstronautAnimator] Controller has no base state machine.");
            return controller;
        }

        AnimatorStateMachine machine = layers[0].stateMachine;
        ResetStateMachine(machine);

        foreach (string stateName in StateNames)
        {
            AnimatorState state = machine.AddState(stateName);
            state.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimFolder + "/Astronaut_" + stateName + ".anim");
            if (state.motion == null)
                Debug.LogWarning("[AstronautAnimator] Missing clip for state " + stateName);
        }

        machine.defaultState = FindState(machine, "Idle");
        if (machine.defaultState == null)
            Debug.LogWarning("[AstronautAnimator] Default state Idle not found.");

        EnsureParameter(controller, "IsGrounded", AnimatorControllerParameterType.Bool);
        EnsureParameter(controller, "MoveX", AnimatorControllerParameterType.Float);
        EnsureParameter(controller, "MoveY", AnimatorControllerParameterType.Float);
        EnsureParameter(controller, "PerformMelee", AnimatorControllerParameterType.Trigger);
        EnsureParameter(controller, "Die", AnimatorControllerParameterType.Trigger);

        AddTransition(machine, "Idle", "Run", 0.05f,
            new AnimatorCondition { parameter = "MoveX", mode = AnimatorConditionMode.Greater, threshold = 0.1f });
        AddTransition(machine, "Idle", "Run", 0.05f,
            new AnimatorCondition { parameter = "MoveX", mode = AnimatorConditionMode.Less, threshold = -0.1f });
        AddTransition(machine, "Run", "Idle", 0.05f,
            new AnimatorCondition { parameter = "MoveX", mode = AnimatorConditionMode.Less, threshold = 0.1f },
            new AnimatorCondition { parameter = "MoveX", mode = AnimatorConditionMode.Greater, threshold = -0.1f });
        AddTransition(machine, "Idle", "Jump", 0.08f,
            new AnimatorCondition { parameter = "IsGrounded", mode = AnimatorConditionMode.IfNot, threshold = 0f });
        AddTransition(machine, "Run", "Jump", 0.08f,
            new AnimatorCondition { parameter = "IsGrounded", mode = AnimatorConditionMode.IfNot, threshold = 0f });
        AddTransition(machine, "Jump", "Idle", 0.1f,
            new AnimatorCondition { parameter = "IsGrounded", mode = AnimatorConditionMode.If, threshold = 0f });

        AddAnyStateTransition(machine, "Death", 0.05f,
            new AnimatorCondition { parameter = "Die", mode = AnimatorConditionMode.If, threshold = 0f });

        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void AddAnyStateTransition(AnimatorStateMachine machine, string to, float duration,
        params AnimatorCondition[] conditions)
    {
        AnimatorState target = FindState(machine, to);
        if (target == null)
        {
            Debug.LogWarning("[AstronautAnimator] Cannot add AnyState -> " + to);
            return;
        }

        AnimatorStateTransition transition = machine.AddAnyStateTransition(target);
        transition.hasExitTime = false;
        transition.hasFixedDuration = true;
        transition.duration = duration;
        transition.conditions = conditions == null ? new AnimatorCondition[0] : conditions;
    }

    private static void ResetStateMachine(AnimatorStateMachine machine)
    {
        machine.states = new ChildAnimatorState[0];
        machine.defaultState = null;
        machine.anyStateTransitions = new AnimatorStateTransition[0];
        machine.entryTransitions = new AnimatorTransition[0];
    }

    private static AnimatorState FindState(AnimatorStateMachine machine, string stateName)
    {
        if (machine == null || machine.states == null)
            return null;

        ChildAnimatorState entry = machine.states.FirstOrDefault(item =>
            item.state != null && string.Equals(item.state.name, stateName, StringComparison.Ordinal));
        return entry.state;
    }

    private static int CountStates(AnimatorController controller)
    {
        if (controller == null || controller.layers == null || controller.layers.Length == 0)
            return 0;
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        return machine == null || machine.states == null ? 0 : machine.states.Length;
    }

    private static bool ControllerIsValid(AnimatorController controller)
    {
        if (controller == null || controller.layers == null || controller.layers.Length == 0 ||
            controller.layers[0].stateMachine == null)
            return false;

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        if (machine.states == null || machine.states.Length != StateNames.Length)
            return false;
        foreach (string stateName in StateNames)
        {
            if (FindState(machine, stateName) == null)
                return false;
        }

        if (machine.defaultState == null || !string.Equals(machine.defaultState.name, "Idle", StringComparison.Ordinal))
            return false;

        int transitionCount = 0;
        foreach (ChildAnimatorState entry in machine.states)
        {
            if (entry.state == null || entry.state.transitions == null)
                return false;
            transitionCount += entry.state.transitions.Length;
        }
        if (transitionCount != 6)
            return false;

        if (machine.anyStateTransitions == null || machine.anyStateTransitions.Length != 1)
            return false;

        AnimatorControllerParameter[] parameters = controller.parameters;
        if (parameters == null || parameters.Length != 5)
            return false;

        return parameters.Any(p => p != null && p.name == "IsGrounded" && p.type == AnimatorControllerParameterType.Bool) &&
               parameters.Any(p => p != null && p.name == "MoveX" && p.type == AnimatorControllerParameterType.Float) &&
               parameters.Any(p => p != null && p.name == "MoveY" && p.type == AnimatorControllerParameterType.Float) &&
               parameters.Any(p => p != null && p.name == "PerformMelee" && p.type == AnimatorControllerParameterType.Trigger) &&
               parameters.Any(p => p != null && p.name == "Die" && p.type == AnimatorControllerParameterType.Trigger);
    }

    private static void EnsureParameter(AnimatorController controller, string name, AnimatorControllerParameterType type)
    {
        AnimatorControllerParameter[] parameters = controller.parameters;
        if (parameters != null && parameters.Any(parameter => parameter != null && parameter.name == name))
            return;

        var parameter = new AnimatorControllerParameter { name = name, type = type };
        var list = parameters == null ? new List<AnimatorControllerParameter>() : parameters.ToList();
        list.Add(parameter);
        controller.parameters = list.ToArray();
    }

    private static void AddTransition(AnimatorStateMachine machine, string from, string to, float duration,
        params AnimatorCondition[] conditions)
    {
        AnimatorState source = FindState(machine, from);
        AnimatorState target = FindState(machine, to);
        if (source == null || target == null)
        {
            Debug.LogWarning("[AstronautAnimator] Cannot add transition " + from + " -> " + to);
            return;
        }

        AnimatorStateTransition transition = source.AddTransition(target);
        transition.hasExitTime = false;
        transition.hasFixedDuration = true;
        transition.duration = duration;
        transition.conditions = conditions == null ? new AnimatorCondition[0] : conditions;
    }

    private static bool AssignToPlayer(RuntimeAnimatorController controller, string scenePath)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        GameObject player = scene.GetRootGameObjects().FirstOrDefault(go => go != null && go.name == "Player");
        if (player == null)
        {
            Debug.LogWarning("[AstronautAnimator] Root GameObject 'Player' not found in " + scenePath);
            return false;
        }

        Animator animator = player.GetComponent<Animator>();
        if (animator == null)
            animator = Undo.AddComponent<Animator>(player);
        if (animator == null)
        {
            Debug.LogWarning("[AstronautAnimator] Could not add Animator to Player.");
            return false;
        }

        animator.runtimeAnimatorController = controller;

        PlayerAnimatorBridge bridge = player.GetComponent<PlayerAnimatorBridge>();
        if (bridge == null)
            bridge = Undo.AddComponent<PlayerAnimatorBridge>(player);
        if (bridge == null)
            Debug.LogWarning("[AstronautAnimator] Could not add PlayerAnimatorBridge to Player.");
        else
            Debug.Log("[AstronautAnimator] PlayerAnimatorBridge ensured");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, scenePath);
        return animator.runtimeAnimatorController == controller;
    }
}
