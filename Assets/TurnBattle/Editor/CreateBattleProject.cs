using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TurnBattle;

public static class CreateBattleProject
{
    [MenuItem("Turn Battle/Create Example Scene")]
    public static void Create()
    {
        const string dataPath = "Assets/TurnBattle/Example Encounter.asset";
        var config = AssetDatabase.LoadAssetAtPath<BattleConfig>(dataPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<BattleConfig>();
            for (int i = 0; i < 4; i++)
            {
                var ally = i == 0 ? BattleConfig.CreateMage() : i == 1 ? BattleConfig.CreateSpellblade() : i == 2 ? BattleConfig.CreateKnight() : BattleConfig.CreateWhiteMage();
                config.allies.Add(ally);
            }
            for (int i = 0; i < 3; i++)
            {
                var enemy = new EnemyDefinition { name = "Enemy " + (i + 1), maxHealth = 28 + i * 5 };
                enemy.rules.Add(new EnemyActionRule { count = 1, skill = new EnemySkillDefinition { name = "Attack", description = "Attacks one ally.", health = 5 + i } });
                if (i == 2) enemy.rules.Add(new EnemyActionRule { skill = new EnemySkillDefinition { name = "Sweep", description = "Attacks all allies.", health = 5, targetMode = EnemyTargetMode.AllAllies } });
                enemy.rules.Add(new EnemyActionRule { maximumHealthRatio = .5f, skill = new EnemySkillDefinition { name = "Fury", description = "A powerful attack used when wounded.", health = 8 } });
                config.enemies.Add(enemy);
            }
            AssetDatabase.CreateAsset(config, dataPath);
        }
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var view = new GameObject("Battle View").AddComponent<BattleView>(); view.encounter = config;
        view.backgroundSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/TurnBattle/Art/SimpleBackground.png");
        view.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/TurnBattle/Resources/Fonts/NanumGothic.ttf");
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Battle.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Battle.unity", true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Turn Battle example scene created.");
    }
}



