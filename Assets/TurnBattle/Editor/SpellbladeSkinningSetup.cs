using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Animation;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.U2D;

// Writes editable Skinning Editor data to the PSD Importer's project metadata.
public static class SpellbladeSkinningSetup
{
    const string Path = "Assets/TurnBattle/Art/Spellblade_Layered.psb";
    const int Columns = 12, Rows = 20;
    static readonly string[] Names = { "Root", "Head", "LeftArm", "RightArm", "LeftLeg", "RightLeg", "Tail", "LeftElbow", "RightElbow" };
    static readonly Vector2[] Points = { new Vector2(.5f,.5f), new Vector2(.5f,.69f), new Vector2(.32f,.61f), new Vector2(.72f,.61f), new Vector2(.41f,.19f), new Vector2(.65f,.19f), new Vector2(.28f,.31f), new Vector2(.29f,.45f), new Vector2(.75f,.45f) };
    static readonly Dictionary<string,int> Order = new Dictionary<string,int> { {"Tail",0}, {"LegLeft",1}, {"LegRight",2}, {"Body",3}, {"ArmLeft",4}, {"ArmRight",5}, {"Head",6}, {"Sword",7} };

    [MenuItem("Turn Battle/Save Spellblade Skinning")]
    public static void Apply()
    {
        var importer = AssetImporter.GetAtPath(Path);
        var factory = new SpriteDataProviderFactories(); factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        if (provider == null) throw new InvalidOperationException("PSB sprite data provider unavailable.");
        provider.InitSpriteEditorDataProvider();
        var boneData = provider.GetDataProvider<ISpriteBoneDataProvider>();
        var meshData = provider.GetDataProvider<ISpriteMeshDataProvider>();
        var characterData = provider.GetDataProvider<ICharacterDataProvider>();
        if (boneData == null || meshData == null || characterData == null) throw new InvalidOperationException("PSB skinning providers unavailable.");
        var data = characterData.GetCharacterData();
        var rects = provider.GetSpriteRects();
        if (data.parts == null || data.parts.Length != Order.Count || rects.Length != Order.Count) throw new InvalidOperationException("Unexpected PSB layers; existing data was not changed.");
        var bones = new SpriteBone[Names.Length];
        var world = new Vector2[Names.Length];
        for (int i = 0; i < bones.Length; i++) world[i] = new Vector2(130 + Points[i].x * 520, 420 + Points[i].y * 1180);
        for (int i = 0; i < bones.Length; i++)
        {
            int parent = i == 0 ? -1 : i == 7 ? 2 : i == 8 ? 3 : 0;
            Vector2 position = parent < 0 ? world[i] : world[i] - world[parent];
            bones[i] = new SpriteBone { name = Names[i], guid = GUID.Generate().ToString(), position = position, rotation = Quaternion.identity, length = i == 2 || i == 3 ? 190 : 90, parentId = parent };
        }
        data.bones = bones;
        for (int i = 0; i < data.parts.Length; i++)
        {
            var part = data.parts[i];
            var rect = rects.FirstOrDefault(x => x.spriteID.ToString() == part.spriteId);
            if (rect == null || !Order.ContainsKey(rect.name)) throw new InvalidOperationException("Unexpected sprite in PSB.");
            part.bones = Enumerable.Range(0, bones.Length).ToArray();
            part.order = Order[rect.name]; data.parts[i] = part;
            var spriteBones = (SpriteBone[])bones.Clone();
            spriteBones[0].position -= new Vector3(part.spritePosition.x, part.spritePosition.y, 0);
            boneData.SetBones(rect.spriteID, spriteBones.ToList());
            var vertices = new Vertex2DMetaData[(Columns+1)*(Rows+1)];
            var indices = new int[Columns*Rows*6];
            for (int y = 0; y <= Rows; y++) for (int x = 0; x <= Columns; x++)
            {
                float px = rect.rect.width*x/Columns, py = rect.rect.height*y/Rows;
                float normalizedY = (part.spritePosition.y + py - 420f)/1180f;
                vertices[y*(Columns+1)+x] = new Vertex2DMetaData { position = new Vector2(px,py), boneWeight = Weight(rect.name, normalizedY) };
            }
            int n=0;
            for(int y=0;y<Rows;y++) for(int x=0;x<Columns;x++) { int a=y*(Columns+1)+x,b=a+1,c=a+Columns+1,d=c+1; indices[n++]=a; indices[n++]=c; indices[n++]=b; indices[n++]=b; indices[n++]=c; indices[n++]=d; }
            var edges = new List<Vector2Int>();
            for(int x=0;x<Columns;x++) { edges.Add(new Vector2Int(x,x+1)); int a=Rows*(Columns+1)+x; edges.Add(new Vector2Int(a,a+1)); }
            for(int y=0;y<Rows;y++) { int a=y*(Columns+1); edges.Add(new Vector2Int(a,a+Columns+1)); edges.Add(new Vector2Int(a+Columns,a+Columns*2+1)); }
            meshData.SetVertices(rect.spriteID,vertices); meshData.SetIndices(rect.spriteID,indices); meshData.SetEdges(rect.spriteID,edges.ToArray());
        }
        characterData.SetCharacterData(data); provider.Apply(); importer.SaveAndReimport();
        Debug.Log("SPELLBLADE_EDITOR_SKIN_SAVED");
    }
    static BoneWeight Weight(string part,float y)
    {
        if(part == "ArmLeft" || part == "ArmRight") { int upper=part == "ArmLeft" ? 2 : 3, lower=part == "ArmLeft" ? 7 : 8; float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.50f,.40f,y)); return new BoneWeight {boneIndex0=upper,weight0=1-blend,boneIndex1=lower,weight1=blend}; }
        int bone=part == "Head" ? 1 : part == "LegLeft" ? 4 : part == "LegRight" ? 5 : part == "Tail" ? 6 : part == "Sword" ? 8 : 0;
        return new BoneWeight {boneIndex0=bone,weight0=1};
    }
}
