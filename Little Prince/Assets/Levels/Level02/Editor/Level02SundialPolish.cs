using System;
using UnityEditor;
using UnityEngine;
using LittlePrince.Level01;
using LittlePrince.Level02;

// Sundial section polish: shorter dials, key prompts per dial and a framed, easy-to-read charge bar.
public static class Level02SundialPolish
{
    const string Segment = "Assets/Levels/Level02/Segments/Journey_05_Sundials.prefab";
    const float DialWidth = 2.6f, BarY = 4.4f, BarHeight = .42f;

    [MenuItem("Tools/Little Prince/Level02/Polish Sundials")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop play mode first.");
        var root = PrefabUtility.LoadPrefabContents(Segment);
        try
        {
            var dial = root.GetComponent<DesertSundial>();
            foreach (var r in new[] { dial.princeDial, dial.foxDial })
            {
                float scale = DialWidth / r.sprite.bounds.size.x;
                r.transform.localScale = new Vector3(scale, scale, 1);
            }

            var bar = dial.progress.transform;
            bar.localPosition = new Vector3((dial.princeX + dial.foxX) * .5f, BarY, 0);
            dial.barHalfWidth = 2.6f;
            Line(dial.progress, BarHeight, 27);
            dial.progressFrame = Child(bar, "Charge bar frame", dial.progress, BarHeight + .16f, 25);
            dial.progressTrack = Child(bar, "Charge bar track", dial.progress, BarHeight, 26);

            foreach (var old in root.GetComponents<DesertSundialPrompt>()) UnityEngine.Object.DestroyImmediate(old);
            foreach (var role in new[] { CharacterRole.Prince, CharacterRole.Fox })
            {
                var prompt = root.AddComponent<DesertSundialPrompt>();
                prompt.sundial = dial; prompt.role = role; prompt.height = 2.9f;
            }
            PrefabUtility.SaveAsPrefabAsset(root, Segment);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static LineRenderer Child(Transform parent, string name, LineRenderer template, float width, int order)
    {
        var existing = parent.Find(name);
        var obj = existing != null ? existing.gameObject : new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = Vector3.zero;
        var line = obj.GetComponent<LineRenderer>(); if (line == null) line = obj.AddComponent<LineRenderer>();
        line.sharedMaterial = template.sharedMaterial;
        line.useWorldSpace = false;
        Line(line, width, order);
        return line;
    }

    static void Line(LineRenderer line, float width, int order)
    {
        line.positionCount = 2;
        line.startWidth = line.endWidth = width;
        line.numCapVertices = 0;
        line.sortingOrder = order;
        line.enabled = false;
    }
}
