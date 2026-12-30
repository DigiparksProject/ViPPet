using System.Linq;
using Mapbox.Examples;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One-click setup for smooth walk/run movement in the MapBoxScene.
/// Tools > ViPPet > Setup Map Movement (with MapBoxScene open). Safe to run multiple times.
/// </summary>
public static class MapMovementSetup
{
    private const string ControllerPath = "Assets/Animation/ViPPet.controller";
    private const string MoveClipPath = "Assets/Animation/ani_Dog_Move.fbx";
    private const string MoveSpeedParam = "MoveSpeed";
    private const string MoveStateName = "Move";
    private const string PlayerObjectName = "PlayerTarget";

    [MenuItem("Tools/ViPPet/Setup Map Movement")]
    public static void Setup()
    {
        bool sceneOk = SetupScene();
        bool animatorOk = SetupAnimator();

        string msg =
            (sceneOk ? "Scene: PlayerTarget set up. Save the scene (Ctrl+S).\n" : "Scene: PlayerTarget NOT found. Open MapBoxScene and run again.\n") +
            (animatorOk ? "Animator: ViPPet.controller set up." : "Animator: setup failed, see Console.");
        EditorUtility.DisplayDialog("Map Movement Setup", msg, "OK");
    }

    private static bool SetupScene()
    {
        GameObject player = GameObject.Find(PlayerObjectName);
        if (player == null)
        {
            Debug.LogWarning($"[MapMovementSetup] No '{PlayerObjectName}' in the open scene.");
            return false;
        }

        var immediate = player.GetComponent<ImmediatePositionWithLocationProvider>();
        if (immediate != null && immediate.enabled)
        {
            Undo.RecordObject(immediate, "Disable ImmediatePosition");
            immediate.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(immediate);
        }

        var rotate = player.GetComponent<RotateWithLocationProvider>();
        if (rotate != null && rotate.enabled)
        {
            Undo.RecordObject(rotate, "Disable RotateWithLocation");
            rotate.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(rotate);
        }

        if (player.GetComponent<SmoothPositionWithLocationProvider>() == null)
        {
            Undo.AddComponent<SmoothPositionWithLocationProvider>(player);
        }

        EditorSceneManager.MarkSceneDirty(player.scene);
        Debug.Log("[MapMovementSetup] PlayerTarget updated.");
        return true;
    }

    private static bool SetupAnimator()
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            Debug.LogError($"[MapMovementSetup] Controller not found at {ControllerPath}");
            return false;
        }

        var clip = AssetDatabase.LoadAllAssetsAtPath(MoveClipPath)
            .OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview"));
        if (clip == null)
        {
            Debug.LogError($"[MapMovementSetup] No AnimationClip found in {MoveClipPath}");
            return false;
        }

        Undo.RecordObject(controller, "Setup Map Movement Animator");

        if (!controller.parameters.Any(p => p.name == MoveSpeedParam))
        {
            controller.AddParameter(MoveSpeedParam, AnimatorControllerParameterType.Float);
        }

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState idle = sm.defaultState;
        if (idle == null)
        {
            Debug.LogError("[MapMovementSetup] Base layer has no default state.");
            return false;
        }

        AnimatorState move = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == MoveStateName);
        if (move == null)
        {
            move = sm.AddState(MoveStateName, new Vector3(250f, 300f, 0f));
        }
        move.motion = clip;
        move.speedParameterActive = true;
        move.speedParameter = MoveSpeedParam;

        if (!idle.transitions.Any(t => t.destinationState == move))
        {
            var toMove = idle.AddTransition(move);
            toMove.hasExitTime = false;
            toMove.duration = 0.15f;
            toMove.AddCondition(AnimatorConditionMode.Greater, 0.1f, MoveSpeedParam);
        }

        if (!move.transitions.Any(t => t.destinationState == idle))
        {
            var toIdle = move.AddTransition(idle);
            toIdle.hasExitTime = false;
            toIdle.duration = 0.2f;
            toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, MoveSpeedParam);
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        Debug.Log("[MapMovementSetup] ViPPet.controller updated.");
        return true;
    }
}
