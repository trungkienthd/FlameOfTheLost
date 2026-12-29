using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FlameOfTheLost.Editor
{
    public static class AnimationClipBatchUtility
    {
        [MenuItem("Assets/Animation/Add Rebirth VFX Sprite", false, 2000)]
        private static void AddRebirthVFXSprite()
        {
            AnimationClip[] clips = Selection.objects
                .OfType<AnimationClip>()
                .ToArray();

            EditorCurveBinding binding = EditorCurveBinding.PPtrCurve("RebirthVFX", typeof(SpriteRenderer), "m_Sprite");

            int modifiedCount = 0;

            foreach (AnimationClip clip in clips)
            {
                // Skip clips that already contain this property.
                if (AnimationUtility.GetObjectReferenceCurveBindings(clip).Contains(binding)) continue;

                Undo.RecordObject(clip, "Add Rebirth VFX Sprite");

                ObjectReferenceKeyframe[] keyframes =
                {
                    new ObjectReferenceKeyframe
                    {
                        time = 0f,
                        value = null
                    }
                };

                AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

                EditorUtility.SetDirty(clip);
                modifiedCount++;
            }

            AssetDatabase.SaveAssets();

            Debug.Log($"Modified {modifiedCount}/{clips.Length} animation clips.");
        }

        [MenuItem("Assets/Animation/Add Rebirth VFX Sprite", true)]
        private static bool ValidateAddRebirthVFXSprite()
        {
            return Selection.objects.OfType<AnimationClip>().Any();
        }
    }
}