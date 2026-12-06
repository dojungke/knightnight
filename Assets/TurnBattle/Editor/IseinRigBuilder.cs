using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D.Animation;
using TurnBattle;

public static class IseinRigBuilder
{
    [MenuItem("Turn Battle/Validate Isein Rig")]
    public static void Validate()
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TurnBattle/Resources/Allies/IseinRigPrefab.prefab");
        if (asset == null) throw new System.InvalidOperationException("Rig prefab missing");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        try
        {
            var skins = instance.GetComponentsInChildren<SpriteSkin>();
            if (skins.Length < 10) throw new System.InvalidOperationException("Sprite skins missing");
            foreach (var skin in skins)
            {
                if (skin.rootBone == null || skin.boneTransforms == null || skin.boneTransforms.Length == 0)
                    throw new System.InvalidOperationException("Missing skin bones: " + skin.name);
                foreach (var bone in skin.boneTransforms) if (bone == null) throw new System.InvalidOperationException("Missing skin bone: " + skin.name);
            }
            var animation = instance.GetComponent<IseinRigAnimation>();
            if (animation == null || animation.sword == null) throw new System.InvalidOperationException("Rig animation or weapon missing");
            ValidateArmSorting(animation);
            Debug.Log("Isein rig validated: " + skins.Length + " weighted sprites and sword.");
        }
        finally { Object.DestroyImmediate(instance); }
    }
    static void ValidateArmSorting(IseinRigAnimation animation)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var type = typeof(IseinRigAnimation);
        type.GetMethod("Awake", flags).Invoke(animation, null);
        var rig = animation.transform.Find("Rig");
        var right = rig.Find("레이어 7").GetComponent<SpriteRenderer>();
        var left = rig.Find("레이어 7 복사").GetComponent<SpriteRenderer>();
        var body = rig.Find("레이어 16").GetComponent<SpriteRenderer>();
        var scarf = rig.Find("레이어 20").GetComponent<SpriteRenderer>();
        int originalRight = right.sortingOrder, originalLeft = left.sortingOrder;
        foreach (var renderer in rig.GetComponentsInChildren<SpriteRenderer>()) renderer.sortingOrder += 20000;
        animation.SetForegroundOffset(20000); animation.SetPreparing(true);
        type.GetField("aimBlend", flags).SetValue(animation, 1f);
        type.GetMethod("LateUpdate", flags).Invoke(animation, null);
        if (right.sortingLayerID != body.sortingLayerID || right.sortingOrder <= body.sortingOrder || right.sortingOrder <= scarf.sortingOrder || left.sortingOrder != 20000 + originalLeft)
            throw new System.InvalidOperationException("Right arm must render in front while the left arm keeps its original order.");
        animation.SetPreparing(false); type.GetField("aimBlend", flags).SetValue(animation, 0f);
        type.GetMethod("LateUpdate", flags).Invoke(animation, null);
        if (right.sortingOrder != 20000 + originalRight) throw new System.InvalidOperationException("Right arm order did not reset after aiming.");
    }
    [MenuItem("Turn Battle/Build Isein Rig")]
    public static void Build()
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/이세인_파츠분할.psb");
        if (source == null) throw new System.InvalidOperationException("The rigged PSB prefab was not found.");
        var root = new GameObject("Isein Rig");
        try
        {
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(source);
            rig.name = "Rig"; rig.transform.SetParent(root.transform, false);
            rig.transform.localPosition = new Vector3(0, -6.5f, 0);
            var arm = rig.transform.Find("bone_1/bone_3/bone_4");
            if (arm == null || rig.GetComponentsInChildren<SpriteSkin>(true).Length == 0)
                throw new System.InvalidOperationException("Isein's weighted skeleton is incomplete.");
            var controller = root.AddComponent<IseinRigAnimation>();
            var sprites = new System.Collections.Generic.Dictionary<string, Sprite>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath("Assets/이세인_무기추가.psb"))
                if (asset is Sprite sprite) sprites[sprite.name] = sprite;
            if (!sprites.ContainsKey("레이어 23") || !sprites.ContainsKey("레이어 24") || !sprites.ContainsKey("레이어 26"))
                throw new System.InvalidOperationException("Isein weapon sprites are missing.");
            AddWeapon(rig.transform, arm, "석궁", sprites["레이어 23"], new Vector2(252, 206), 12);
            AddWeapon(rig.transform, arm, "석궁줄", sprites["레이어 24"], new Vector2(374, 228), 13);
            controller.sword = AddWeapon(rig.transform, arm, "칼", sprites["레이어 26"], new Vector2(233, 314), 14);
            PrefabUtility.SaveAsPrefabAsset(root, "Assets/TurnBattle/Resources/Allies/IseinRigPrefab.prefab");
            AssetDatabase.SaveAssets();
        }
        finally { Object.DestroyImmediate(root); }
    }
    static SpriteRenderer AddWeapon(Transform rig, Transform arm, string name, Sprite sprite, Vector2 pos, int order)
    {
        var child = new GameObject(name, typeof(SpriteRenderer));
        child.transform.SetParent(rig, false);
        child.transform.localPosition = new Vector3((pos.x + sprite.rect.width * .5f - 311.5f) / 100f,
            (pos.y + sprite.rect.height * .5f) / 100f, 0);
        child.transform.SetParent(arm, true);
        var renderer = child.GetComponent<SpriteRenderer>(); renderer.sprite = sprite; renderer.sortingOrder = order;
        return renderer;
    }
    public static void Inspect()
    {
        var sb = new StringBuilder();
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath("Assets/이세인_파츠분할.psb"))
        {
            sb.AppendLine(asset.GetType().Name + ": " + asset.name);
            if (asset is GameObject go) Describe(go.transform, sb, "");
        }
        File.WriteAllText("isein-rig-report.txt", sb.ToString());
    }
    static void Describe(Transform node, StringBuilder sb, string indent)
    {
        sb.Append(indent).Append(node.name).Append(" pos=").Append(node.localPosition).Append(" components=");
        foreach (var component in node.GetComponents<Component>()) sb.Append(component != null ? component.GetType().Name : "missing").Append(',');
        sb.AppendLine();
        foreach (Transform child in node) Describe(child, sb, indent + "  ");
    }
}
