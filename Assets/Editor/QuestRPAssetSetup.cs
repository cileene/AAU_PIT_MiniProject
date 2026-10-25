using UnityEditor;
using UnityEngine;

// One-click setup for the Meta Quest render pipeline asset.
// Copies Mobile_RPAsset into Quest_RPAsset, tunes it for Quest (MSAA 4x, no HDR, APV),
// and assigns it to the "Meta Quest (Build Profile)" quality level.
public static class QuestRPAssetSetup
{
    const string SourcePath = "Assets/Settings/Mobile_RPAsset.asset";
    const string QuestPath = "Assets/Settings/Quest_RPAsset.asset";
    const string PCPath = "Assets/Settings/PC_RPAsset.asset";
    const string QuestQualityLevel = "Meta Quest (Build Profile)";

    [MenuItem("Tools/Setup Quest RP Asset (APV)")]
    static void Setup()
    {
        // Create the Quest asset as a copy of the mobile one, so it keeps the mobile renderer and settings.
        if (AssetDatabase.LoadMainAssetAtPath(QuestPath) == null && !AssetDatabase.CopyAsset(SourcePath, QuestPath))
        {
            Debug.LogError($"QuestRPAssetSetup: could not copy {SourcePath} to {QuestPath}.");
            return;
        }
        var questAsset = AssetDatabase.LoadMainAssetAtPath(QuestPath);

        var quest = new SerializedObject(questAsset);
        quest.FindProperty("m_MSAA").intValue = 4;              // 4x MSAA removes the jagged, "lo-res" look in the headset
        quest.FindProperty("m_RenderScale").floatValue = 1f;
        quest.FindProperty("m_SupportsHDR").boolValue = false;  // HDR costs bandwidth on Quest for no sharpness gain
        quest.FindProperty("m_LightProbeSystem").intValue = 1;  // 1 = Adaptive Probe Volumes
        quest.FindProperty("m_ProbeVolumeSHBands").intValue = 1; // 1 = L1, the cheapest option
        quest.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(questAsset);

        // Turn APV on for the PC asset too, so the Editor shows the same probe lighting as the headset.
        var pcAsset = AssetDatabase.LoadMainAssetAtPath(PCPath);
        if (pcAsset)
        {
            var pc = new SerializedObject(pcAsset);
            pc.FindProperty("m_LightProbeSystem").intValue = 1;
            pc.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pcAsset);
        }

        // Point the Quest quality level at the new asset.
        var qualityManager = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0];
        var quality = new SerializedObject(qualityManager);
        var levels = quality.FindProperty("m_QualitySettings");
        bool assigned = false;
        for (int i = 0; i < levels.arraySize; i++)
        {
            var level = levels.GetArrayElementAtIndex(i);
            if (level.FindPropertyRelative("name").stringValue != QuestQualityLevel) continue;
            level.FindPropertyRelative("customRenderPipeline").objectReferenceValue = questAsset;
            assigned = true;
        }
        quality.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();

        if (assigned)
            Debug.Log($"QuestRPAssetSetup: {QuestPath} created and assigned to '{QuestQualityLevel}'.");
        else
            Debug.LogWarning($"QuestRPAssetSetup: {QuestPath} created, but no quality level named '{QuestQualityLevel}' was found.");
    }
}
