using System.IO;
using UnityEditor;
using UnityEngine;

public static class IseinWeaponInspect
{
    public static void Install()
    {
        const string prefabPath = "Assets/TurnBattle/Resources/Allies/IseinPartsPrefab.prefab";
        var assets = AssetDatabase.LoadAllAssetsAtPath("Assets/이세인_무기추가.psb");
        var sprites = new System.Collections.Generic.Dictionary<string, Sprite>();
        foreach (var asset in assets) if (asset is Sprite sprite) sprites[sprite.name] = sprite;
        if (!sprites.ContainsKey("레이어 23") || !sprites.ContainsKey("레이어 24") || !sprites.ContainsKey("레이어 26"))
            throw new System.InvalidOperationException("Isein weapon sprites are missing.");
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var arm = root.transform.Find("왼팔");
            if (arm == null) throw new System.InvalidOperationException("Isein arm is missing.");
            var weapon = arm.Find("무기");
            if (weapon == null) { weapon = new GameObject("무기").transform; weapon.SetParent(arm, false); }
            Put(weapon, "석궁", sprites["레이어 23"], new Vector2(252, 206), 12);
            Put(weapon, "석궁줄", sprites["레이어 24"], new Vector2(374, 228), 13);
            Put(weapon, "칼", sprites["레이어 26"], new Vector2(233, 314), 14);
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
    }
    static void Put(Transform parent, string name, Sprite sprite, Vector2 position, int order)
    {
        var child = parent.Find(name);
        if (child == null) { child = new GameObject(name, typeof(SpriteRenderer)).transform; child.SetParent(parent, false); }
        var rect = sprite.rect;
        child.localPosition = new Vector3((position.x + rect.width * .5f - 285f) / 100f,
            (position.y + rect.height * .5f - 1204f + 455f) / 100f, 0);
        var renderer = child.GetComponent<SpriteRenderer>(); renderer.sprite = sprite; renderer.sortingOrder = order;
    }
    public static void Export()
    {
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath("Assets/이세인_무기추가.psb"))
        {
            if (!(asset is Sprite sprite) || (sprite.name != "레이어 26" && sprite.name != "레이어 24" && sprite.name != "레이어 23")) continue;
            var source = sprite.texture;
            var rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(source, rt);
            var previous = RenderTexture.active; RenderTexture.active = rt;
            var rect = sprite.rect;
            var image = new Texture2D((int)rect.width, (int)rect.height, TextureFormat.RGBA32, false);
            image.ReadPixels(rect, 0, 0); image.Apply();
            File.WriteAllBytes(Path.Combine("C:/Users/user/GameProject", sprite.name + ".png"), image.EncodeToPNG());
            RenderTexture.active = previous; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(image);
        }
    }
}
