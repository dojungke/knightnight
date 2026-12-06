using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D.Animation;
using TurnBattle;

public static class SpellbladePrefabBuilder
{
    const string Source = "Assets/TurnBattle/Art/Spellblade_Layered.psb";
    const string Destination = "Assets/TurnBattle/Resources/Allies/SpellbladeRigPrefab.prefab";

    [MenuItem("Turn Battle/Add Spellblade Test Member")]
    public static void AddTestMember()
    {
        var view = UnityEngine.Object.FindAnyObjectByType<BattleView>();
        var run = view != null ? view.EditorRun : null;
        if (run == null || run.Stage != RunStage.Map) throw new InvalidOperationException("Start a run and open its map first.");
        foreach (var ally in run.EditorAvailableAllies)
            if (ally != null && ally.name == "마검사") { run.EditorAddPartyMember(ally); return; }
        throw new InvalidOperationException("Spellblade is not available in this run.");
    }

    [MenuItem("Turn Battle/Build Spellblade Rig")]
    public static void Build()
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Source);
        if (source == null) throw new InvalidOperationException("Imported spellblade PSB rig is missing.");
        var root = new GameObject("Spellblade Rig");
        try
        {
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(source);
            rig.name = "Rig"; rig.transform.SetParent(root.transform, false);
            rig.transform.localPosition = new Vector3(-3.9f, -10.1f, 0);
            var skeleton = rig.transform.Find("Root");
            if (skeleton == null || skeleton.Find("RightArm/RightElbow") == null || rig.GetComponentsInChildren<SpriteSkin>(true).Length < 8)
                throw new InvalidOperationException("Imported spellblade skeleton or weighted layers are incomplete.");
            // The PSD importer already offsets its skeleton by the document pivot.
            // Center the root bone on the actor anchor instead of applying that offset twice.
            var rootOffset = root.transform.InverseTransformPoint(skeleton.position);
            rig.transform.localPosition -= new Vector3(rootOffset.x, 0f, 0f);
            string[] names = { "Tail", "LegLeft", "LegRight", "Body", "ArmLeft", "ArmRight", "Head", "Sword" };
            for (int i = 0; i < names.Length; i++)
            {
                var layer = rig.transform.Find(names[i]);
                if (layer == null || layer.GetComponent<SpriteRenderer>() == null) throw new InvalidOperationException("Missing PSB layer " + names[i]);
                layer.GetComponent<SpriteRenderer>().sortingOrder = i;
            }
            // Hands must be visible over the handle during the two-handed pose.
            rig.transform.Find("ArmLeft").GetComponent<SpriteRenderer>().sortingOrder = 8;
            rig.transform.Find("ArmRight").GetComponent<SpriteRenderer>().sortingOrder = 7;
            rig.transform.Find("Head").GetComponent<SpriteRenderer>().sortingOrder = 9;
            var sword = rig.transform.Find("Sword");
            var sourceSword = sword.GetComponent<SpriteRenderer>();
            var skin = sword.GetComponent<SpriteSkin>();
            if (skin != null) skin.enabled = false;
            sourceSword.enabled = false;
            var elbow = skeleton.Find("RightArm/RightElbow");
            var held = new GameObject("Sword", typeof(SpriteRenderer));
            held.transform.SetParent(elbow, false);
            held.transform.position = sword.position;
            var heldRenderer = held.GetComponent<SpriteRenderer>();
            heldRenderer.sprite = sourceSword.sprite; heldRenderer.sortingOrder = 5;
            // The source sheet displays the weapon beside the figure; place its grip in the hand.
            held.transform.position += new Vector3(-1.85f, .75f, 0);
            root.AddComponent<SpellbladePartsAnimation>();
            PrefabUtility.SaveAsPrefabAsset(root, Destination);
            AssetDatabase.SaveAssets();
            Debug.Log("SPELLBLADE_IMPORTED_PREFAB_BUILT");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
}
