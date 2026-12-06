using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D.Animation;
using TurnBattle;

public static class SpellbladeRigValidation
{
    [MenuItem("Turn Battle/Validate Spellblade Rig")]
    public static void Validate()
    {
        var parent = new GameObject("Spellblade Rig Validation");
        try
        {
            var rig = SpellbladePartsAnimation.Create(parent.transform);
            if (rig == null) throw new InvalidOperationException("Failed to create weighted spellblade rig.");
            var skins = rig.GetComponentsInChildren<SpriteSkin>();
            if (skins.Length != 8) throw new InvalidOperationException("Spellblade requires eight imported weighted layers.");
            foreach (var skin in skins)
                if (skin.rootBone == null || skin.boneTransforms == null || skin.boneTransforms.Length != 9)
                    throw new InvalidOperationException("Spellblade skin or bones are missing: " + skin.name);
            var sword = rig.transform.Find("Rig/Root/RightArm/RightElbow/Sword");
            if (sword == null || sword.GetComponent<SpriteRenderer>() == null)
                throw new InvalidOperationException("Separate sword sprite is missing.");
            var body = rig.transform.Find("Rig/Body").GetComponent<SpriteRenderer>();
            var rootBone = rig.transform.Find("Rig/Root");
            Debug.Log("SPELLBLADE_ALIGNMENT root=" + rootBone.position + " body=" + body.bounds.center + " bounds=" + body.bounds.size);
            if (Mathf.Abs(rootBone.localToWorldMatrix.MultiplyPoint3x4(Vector3.zero).x - rig.transform.position.x) > .01f)
                throw new InvalidOperationException("Spellblade skeleton is not centered on its actor anchor.");
            Debug.Log("SPELLBLADE_WEIGHTED_RIG_VALIDATED");
        }
        finally { UnityEngine.Object.DestroyImmediate(parent); }
    }
}


