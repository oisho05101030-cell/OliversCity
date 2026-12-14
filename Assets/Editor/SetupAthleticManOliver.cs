using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
using System.Collections.Generic;
public class SetupAthleticManOliver
{
    [MenuItem("Tools/Setup Athletic Man on Oliver")]
    public static void Run()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("Stop Play Mode before running Setup Athletic Man on Oliver."); return; }
        string glbPath = "Assets/Characters/Athletic_man/Athletic_man.glb";
        AssetImporter imp = AssetImporter.GetAtPath(glbPath);
        if (imp == null) { Debug.LogError("Athletic_man.glb not found at " + glbPath); return; }
        var allAssets = AssetDatabase.LoadAllAssetsAtPath(glbPath);
        var rawClips = allAssets.OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToArray();
        string animDir = "Assets/Characters/Athletic_man/Animations";
        if (!AssetDatabase.IsValidFolder(animDir)) AssetDatabase.CreateFolder("Assets/Characters/Athletic_man", "Animations");
        HashSet<string> loopNames = new HashSet<string> { "Idle", "Walk", "Run", "Walk backwards", "Fall", "Swim forward (front crawl)", "Ride bicycle", "Drive car", "Crouch idle", "Pistol idle (low ready)", "Pistol walk", "Pistol run", "Rifle idle (low ready)", "Rifle walk (aiming)", "Rifle run", "Cover idle" };
        Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
        foreach (var rc in rawClips)
        {
            string safeName = string.Join("_", rc.name.Split(Path.GetInvalidFileNameChars()));
            string clipPath = animDir + "/" + safeName + ".anim";
            AnimationClip copy = Object.Instantiate(rc);
            copy.name = rc.name;
            if (rc.name == "Jump" || rc.name == "Jump start")
            {
                foreach (var b in AnimationUtility.GetCurveBindings(copy))
                {
                    if (b.propertyName.EndsWith("m_LocalPosition.y") || b.propertyName == "RootT.y")
                    {
                        AnimationCurve cv = AnimationUtility.GetEditorCurve(copy, b);
                        if (cv != null && cv.length > 0)
                        {
                            float baseY = cv.keys[0].value;
                            Keyframe[] ks = cv.keys;
                            for (int k = 0; k < ks.Length; k++) { float dy = ks[k].value - baseY; if (dy > 0f) ks[k].value = baseY + dy * 0.22f; }
                            cv.keys = ks;
                            AnimationUtility.SetEditorCurve(copy, b, cv);
                        }
                    }
                }
            }
            var settings = AnimationUtility.GetAnimationClipSettings(copy);
            settings.loopTime = loopNames.Contains(rc.name);
            AnimationUtility.SetAnimationClipSettings(copy, settings);
            if (File.Exists(clipPath)) AssetDatabase.DeleteAsset(clipPath);
            AssetDatabase.CreateAsset(copy, clipPath);
            clips[rc.name] = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        }
        string ctrlPath = "Assets/Characters/Athletic_man/AthleticManController.controller";
        if (File.Exists(ctrlPath)) AssetDatabase.DeleteAsset(ctrlPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("MotionSpeed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("Jump", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("Swimming", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("RidingBike", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("Crouching", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("WeaponMode", AnimatorControllerParameterType.Int);
        ctrl.AddParameter("Punch", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Kick", AnimatorControllerParameterType.Trigger);
        var sm = ctrl.layers[0].stateMachine;
        AnimatorState AddState(string n, string clipKey, bool isDef = false)
        {
            var st = sm.AddState(n);
            if (clips.ContainsKey(clipKey)) st.motion = clips[clipKey];
            if (isDef) sm.defaultState = st;
            return st;
        }
        var sIdle = AddState("Idle", "Idle", true);
        var sWalk = AddState("Walk", "Walk");
        var sRun = AddState("Run", "Run");
        var sJump = AddState("Jump", "Jump");
        var sFall = AddState("Fall", "Fall");
        var sSwim = AddState("Swim", "Swim forward (front crawl)");
        var sBike = AddState("RideBicycle", "Ride bicycle");
        var sCrouch = AddState("CrouchIdle", "Crouch idle");
        var sPunch = AddState("Punch", "Punch");
        var sKick = AddState("FrontKick", "Front kick");
        var sPIdle = AddState("PistolIdle", "Pistol idle (low ready)");
        var sPWalk = AddState("PistolWalk", "Pistol walk");
        var sPRun = AddState("PistolRun", "Pistol run");
        var sRIdle = AddState("RifleIdle", "Rifle idle (low ready)");
        var sRWalk = AddState("RifleWalk", "Rifle walk (aiming)");
        var sRRun = AddState("RifleRun", "Rifle run");
        void Link(AnimatorState a, AnimatorState b, float dur, params System.Action<AnimatorStateTransition>[] conds)
        {
            var t = a.AddTransition(b); t.hasExitTime = false; t.duration = dur;
            foreach (var c in conds) c(t);
        }
        Link(sIdle, sWalk, 0.10f, t => t.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Speed"));
        Link(sWalk, sIdle, 0.14f, t => t.AddCondition(AnimatorConditionMode.Less, 0.12f, "Speed"));
        Link(sWalk, sRun, 0.12f, t => t.AddCondition(AnimatorConditionMode.Greater, 7.5f, "Speed"));
        Link(sRun, sWalk, 0.14f, t => t.AddCondition(AnimatorConditionMode.Less, 7.0f, "Speed"));
        Link(sIdle, sPIdle, 0.12f, t => t.AddCondition(AnimatorConditionMode.Equals, 1, "WeaponMode"));
        Link(sPIdle, sIdle, 0.12f, t => t.AddCondition(AnimatorConditionMode.NotEqual, 1, "WeaponMode"));
        Link(sPIdle, sPWalk, 0.12f, t => t.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Speed"));
        Link(sPWalk, sPIdle, 0.15f, t => t.AddCondition(AnimatorConditionMode.Less, 0.12f, "Speed"));
        Link(sPWalk, sPRun, 0.15f, t => t.AddCondition(AnimatorConditionMode.Greater, 7.5f, "Speed"));
        Link(sPRun, sPWalk, 0.15f, t => t.AddCondition(AnimatorConditionMode.Less, 7.0f, "Speed"));
        Link(sIdle, sRIdle, 0.12f, t => t.AddCondition(AnimatorConditionMode.Equals, 2, "WeaponMode"));
        Link(sRIdle, sIdle, 0.12f, t => t.AddCondition(AnimatorConditionMode.NotEqual, 2, "WeaponMode"));
        Link(sRIdle, sRWalk, 0.12f, t => t.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Speed"));
        Link(sRWalk, sRIdle, 0.15f, t => t.AddCondition(AnimatorConditionMode.Less, 0.12f, "Speed"));
        Link(sRWalk, sRRun, 0.15f, t => t.AddCondition(AnimatorConditionMode.Greater, 7.5f, "Speed"));
        Link(sRRun, sRWalk, 0.15f, t => t.AddCondition(AnimatorConditionMode.Less, 7.0f, "Speed"));
        var tJump = sm.AddAnyStateTransition(sJump); tJump.hasExitTime = false; tJump.duration = 0.06f; tJump.canTransitionToSelf = false; tJump.AddCondition(AnimatorConditionMode.If, 0, "Jump");
        Link(sJump, sFall, 0.12f, t => t.AddCondition(AnimatorConditionMode.IfNot, 0, "Jump"), t => t.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded"));
        foreach (var airState in new[] { sJump, sFall })
        {
            Link(airState, sRun, 0.08f, t => t.AddCondition(AnimatorConditionMode.If, 0, "Grounded"), t => t.AddCondition(AnimatorConditionMode.IfNot, 0, "Jump"), t => t.AddCondition(AnimatorConditionMode.Greater, 7.5f, "Speed"));
            Link(airState, sWalk, 0.08f, t => t.AddCondition(AnimatorConditionMode.If, 0, "Grounded"), t => t.AddCondition(AnimatorConditionMode.IfNot, 0, "Jump"), t => t.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Speed"));
            Link(airState, sIdle, 0.10f, t => t.AddCondition(AnimatorConditionMode.If, 0, "Grounded"), t => t.AddCondition(AnimatorConditionMode.IfNot, 0, "Jump"));
        }
        var tSwim = sm.AddAnyStateTransition(sSwim); tSwim.hasExitTime = false; tSwim.duration = 0.15f; tSwim.canTransitionToSelf = false; tSwim.AddCondition(AnimatorConditionMode.If, 0, "Swimming");
        Link(sSwim, sIdle, 0.18f, t => t.AddCondition(AnimatorConditionMode.IfNot, 0, "Swimming"));
        var tBike = sm.AddAnyStateTransition(sBike); tBike.hasExitTime = false; tBike.duration = 0.12f; tBike.canTransitionToSelf = false; tBike.AddCondition(AnimatorConditionMode.If, 0, "RidingBike");
        Link(sBike, sIdle, 0.15f, t => t.AddCondition(AnimatorConditionMode.IfNot, 0, "RidingBike"));
        var tCrouch = sm.AddAnyStateTransition(sCrouch); tCrouch.hasExitTime = false; tCrouch.duration = 0.12f; tCrouch.canTransitionToSelf = false; tCrouch.AddCondition(AnimatorConditionMode.If, 0, "Crouching");
        Link(sCrouch, sIdle, 0.15f, t => t.AddCondition(AnimatorConditionMode.IfNot, 0, "Crouching"));
        var tPunch = sm.AddAnyStateTransition(sPunch); tPunch.hasExitTime = false; tPunch.duration = 0.06f; tPunch.canTransitionToSelf = false; tPunch.AddCondition(AnimatorConditionMode.If, 0, "Punch");
        var tPunchExit = sPunch.AddTransition(sIdle); tPunchExit.hasExitTime = true; tPunchExit.exitTime = 0.85f; tPunchExit.duration = 0.12f;
        var tKick = sm.AddAnyStateTransition(sKick); tKick.hasExitTime = false; tKick.duration = 0.06f; tKick.canTransitionToSelf = false; tKick.AddCondition(AnimatorConditionMode.If, 0, "Kick");
        var tKickExit = sKick.AddTransition(sIdle); tKickExit.hasExitTime = true; tKickExit.exitTime = 0.85f; tKickExit.duration = 0.12f;
        AssetDatabase.SaveAssets();
        GameObject oliver = GameObject.Find("Oliver");
        GameObject glbPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(glbPath);
        if (oliver != null && glbPrefab != null)
        {
            for (int i = oliver.transform.childCount - 1; i >= 0; i--)
            {
                Transform ch = oliver.transform.GetChild(i);
                if (ch.GetComponentInChildren<Camera>() != null || ch.GetComponentInChildren<AudioListener>() != null) continue;
                Object.DestroyImmediate(ch.gameObject);
            }
            GameObject stray = GameObject.Find("OliverVisualRig"); if (stray != null) Object.DestroyImmediate(stray);
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(glbPrefab, oliver.transform);
            model.name = "AthleticManModel";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            foreach (var col in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
            Animator anim = model.GetComponentInChildren<Animator>(true);
            if (anim == null) anim = model.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            EditorSceneManager.MarkSceneDirty(oliver.scene);
            EditorSceneManager.SaveOpenScenes();
        }
        Debug.Log("===== JUMP & BEACH FIX APPLIED =====");
    }
}
