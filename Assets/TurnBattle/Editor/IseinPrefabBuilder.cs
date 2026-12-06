using TurnBattle;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class IseinPrefabBuilder
{
    const string PrefabPath = "Assets/TurnBattle/Resources/Allies/IseinPartsPrefab.prefab";
    const string AnimationFolder = "Assets/TurnBattle/Animations/Isein";
    const string ControllerPath = AnimationFolder + "/Isein.controller";
    static readonly string[] Parts = { "뒷머리", "꼬리", "오른다리", "왼다리", "오른팔", "몸", "왼팔", "목도리", "머리", "얼굴", "귀" };

    [InitializeOnLoadMethod]
    static void ScheduleBuild()
    {
        EditorApplication.delayCall += () =>
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null || prefab.GetComponent<Animator>() == null || prefab.GetComponent<Animator>().runtimeAnimatorController == null)
                Build();
        };
    }

    [MenuItem("Turn Battle/Setup Isein Animation")]
    public static void Build()
    {
        EnsureFolder("Assets/TurnBattle/Animations"); EnsureFolder(AnimationFolder);
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null) controller = CreateController();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
        {
            var container = new GameObject("Isein Prefab Builder");
            try
            {
                var parts = IseinPartsAnimation.Create(container.transform);
                if (parts == null) { Debug.LogError("Isein animation parts are missing."); return; }
                var animator = parts.gameObject.AddComponent<Animator>(); animator.runtimeAnimatorController = controller; animator.updateMode = AnimatorUpdateMode.UnscaledTime;
                PrefabUtility.SaveAsPrefabAsset(parts.gameObject, PrefabPath);
            }
            finally { Object.DestroyImmediate(container); }
        }
        else
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var animator = root.GetComponent<Animator>();
                if (animator == null) animator = root.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller; animator.updateMode = AnimatorUpdateMode.UnscaledTime;
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Isein Animator and animation clips are ready.");
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/'); AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
    }
    static AnimationClip Clip(string name, float duration, bool loop, float[] peak)
    {
        string path = AnimationFolder + "/" + name + ".anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip != null) return clip;
        clip = new AnimationClip { name = name, frameRate = 30f };
        for (int i = 0; i < Parts.Length; i++)
        {
            float value = peak[i];
            var curve = new AnimationCurve(new Keyframe(0, 0), new Keyframe(duration * .5f, value), new Keyframe(duration, 0));
            for (int j = 0; j < curve.length; j++) AnimationUtility.SetKeyLeftTangentMode(curve, j, AnimationUtility.TangentMode.ClampedAuto);
            for (int j = 0; j < curve.length; j++) AnimationUtility.SetKeyRightTangentMode(curve, j, AnimationUtility.TangentMode.ClampedAuto);
            clip.SetCurve(Parts[i], typeof(Transform), "localEulerAnglesRaw.z", curve);
        }
        var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = loop; AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.CreateAsset(clip, path); return clip;
    }
    static AnimatorController CreateController()
    {
        var idle = Clip("Idle", 2.8f, true, new float[] { 2, 4, 0, 0, 1, .5f, -1, 1, 2, 2, 2 });
        var prepare = Clip("Prepare", .5f, false, new float[] { 2, -2, 0, 0, -5, -1, 7, 2, -3, -3, -3 });
        // Hold the preparation pose until the state changes.
        for (int i = 0; i < Parts.Length; i++)
        {
            var binding = EditorCurveBinding.FloatCurve(Parts[i], typeof(Transform), "localEulerAnglesRaw.z");
            var curve = AnimationUtility.GetEditorCurve(prepare, binding);
            if (curve != null && curve.length == 3) { var keys = curve.keys; keys[2].value = keys[1].value; curve.keys = keys; AnimationUtility.SetEditorCurve(prepare, binding, curve); }
        }
        var attack = Clip("Attack", .38f, false, new float[] { 3, -5, 2, -2, -16, -3, 19, 4, -7, -7, -7 });
        var hit = Clip("Hit", .28f, false, new float[] { -3, 3, -2, 2, 5, 4, -5, -3, 7, 7, 7 });
        var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("Preparing", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
        var machine = controller.layers[0].stateMachine;
        var a = machine.AddState("Idle"); a.motion = idle; machine.defaultState = a;
        var b = machine.AddState("Prepare"); b.motion = prepare;
        var c = machine.AddState("Attack"); c.motion = attack;
        var d = machine.AddState("Hit"); d.motion = hit;
        var toPrepare = a.AddTransition(b); toPrepare.hasExitTime = false; toPrepare.duration = .08f; toPrepare.AddCondition(AnimatorConditionMode.If, 0, "Preparing");
        var toIdle = b.AddTransition(a); toIdle.hasExitTime = false; toIdle.duration = .08f; toIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "Preparing");
        var toAttack = machine.AddAnyStateTransition(c); toAttack.hasExitTime = false; toAttack.duration = .03f; toAttack.canTransitionToSelf = false; toAttack.AddCondition(AnimatorConditionMode.If, 0, "Attack");
        var toHit = machine.AddAnyStateTransition(d); toHit.hasExitTime = false; toHit.duration = .03f; toHit.canTransitionToSelf = false; toHit.AddCondition(AnimatorConditionMode.If, 0, "Hit");
        var attackEnd = c.AddTransition(a); attackEnd.hasExitTime = true; attackEnd.exitTime = 1; attackEnd.duration = .05f;
        var hitEnd = d.AddTransition(a); hitEnd.hasExitTime = true; hitEnd.exitTime = 1; hitEnd.duration = .05f;
        return controller;
    }
}
