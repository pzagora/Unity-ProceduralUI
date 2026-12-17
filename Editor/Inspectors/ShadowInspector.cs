using System.Collections.Generic;
using System.Linq;
using Commons.Editor;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProceduralUI.Editor
{
    internal sealed class ShadowInspector
    {
        private readonly UnityEditor.Editor _editor;

        private const string TITLE = "Shadow";
        private const string STATE = "ProceduralUI.Inspector.Shadow";
        private static readonly GUIContent ENABLED = new("Enabled");
        private static readonly GUIContent COLOR = new("Color", "Solid shadow color.");
        private static readonly GUIContent STRENGTH = new("Strength", "Shadow opacity while sampling the content color.");
        private static readonly GUIContent SAMPLE = new("Sample Content Color", "Tint the shadow with the content's own colors instead of a solid color.");
        private static readonly GUIContent OFFSET = new("Offset", "Shadow position relative to the content, in local UI units.");
        private static readonly GUIContent SIZE = new("Size", "Blur radius in local UI units.");
        private static readonly GUIContent SPREAD = new("Spread", "Extra padding grown around the shape before blurring, in local UI units.");

        internal ShadowInspector(UnityEditor.Editor editor) => _editor = editor;

        internal void AddTo(VisualElement root)
        {
            var section = InspectorSection.Add(root, TITLE, STATE, BuildBadges);
            var enabled = InspectorLayout.AlignField(new Toggle(ENABLED.text));
            enabled.AddToClassList("zagora-checkbox");
            section.Add(enabled);
            var fields = new VisualElement();
            section.Add(fields);
            var current = System.Array.Empty<UIShadow>();
            enabled.RegisterValueChangedCallback(evt =>
            {
                foreach (var target in _editor.targets)
                    if (target is ProceduralImage image && image)
                        ManagedShadow.SetEnabled(image.gameObject, evt.newValue);
                EditorApplication.QueuePlayerLoopUpdate();
                Refresh();
            });
            section.schedule.Execute(Refresh).Every(200);

            void Refresh()
            {
                var images = _editor.targets.OfType<ProceduralImage>().Where(image => image).ToArray();
                if (images.Length == 0)
                    return;

                var shadows = images.Select(image => image.GetComponent<UIShadow>()).Where(shadow => shadow).ToArray();
                enabled.showMixedValue = shadows.Length > 0 && shadows.Length != images.Length;
                enabled.SetValueWithoutNotify(shadows.Length == images.Length);
                if (shadows.SequenceEqual(current))
                    return;

                current = shadows;
                fields.Unbind();
                fields.Clear();
                if (shadows.Length > 0)
                    AddFields(fields, shadows);
            }
        }

        private static void AddFields(VisualElement fields, UIShadow[] shadows)
        {
            var serialized = new SerializedObject(shadows);
            var sample = serialized.FindProperty("sampleContentColor");
            var color = serialized.FindProperty("color");
            var sampling = InspectorLayout.Checkbox(sample, SAMPLE.text, SAMPLE.tooltip);
            var strength = InspectorLayout.Range(STRENGTH.text, 0, 1);
            strength.tooltip = STRENGTH.tooltip;
            fields.Add(sampling);
            var colorSlot = ColorSlotField.Add(fields, InspectorLayout.Field(color, COLOR.text, COLOR.tooltip), ColorSlot.ShadowColor,
                COLOR.text, shadows);
            fields.Add(strength);
            fields.Add(InspectorLayout.Field(serialized.FindProperty("offset"), OFFSET.text, OFFSET.tooltip));
            fields.Add(InspectorLayout.Field(serialized.FindProperty("size"), SIZE.text, SIZE.tooltip));
            fields.Add(InspectorLayout.Field(serialized.FindProperty("spread"), SPREAD.text, SPREAD.tooltip));
            strength.RegisterValueChangedCallback(evt =>
            {
                serialized.UpdateIfRequiredOrScript();
                var mixed = color.hasMultipleDifferentValues;
                if (!mixed)
                    SetAlpha(color, evt.newValue);
                else
                {
                    foreach (var shadow in shadows)
                    {
                        using var single = new SerializedObject(shadow);
                        SetAlpha(single.FindProperty("color"), evt.newValue);
                    }
                }
                RefreshShadows();
            });
            sampling.RegisterValueChangedCallback(evt => ShowColor(!evt.newValue));
            fields.TrackSerializedObjectValue(serialized, _ =>
            {
                ShowColor(sample.hasMultipleDifferentValues || !sample.boolValue);
                RefreshShadows();
            });
            fields.Bind(serialized);
            ShowColor(sample.hasMultipleDifferentValues || !sample.boolValue);

            static void SetAlpha(SerializedProperty property, float alpha)
            {
                var value = property.colorValue;
                value.a = alpha;
                property.colorValue = value;
                property.serializedObject.ApplyModifiedProperties();
            }

            void ShowColor(bool showColor)
            {
                colorSlot.SetVisible(showColor);
                InspectorSection.SetVisible(strength, !showColor);
                strength.SetValueWithoutNotify(color.colorValue.a);
                strength.showMixedValue = color.hasMultipleDifferentValues;
            }

            void RefreshShadows()
            {
                foreach (var shadow in shadows)
                    if (shadow != null)
                        shadow.Refresh();
                EditorApplication.QueuePlayerLoopUpdate();
            }
        }

        internal void Draw()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                if (!InspectorSection.DrawHeader(TITLE, STATE, BuildBadges()))
                    return;

                using (new EditorGUI.IndentLevelScope())
                    DrawBody();
            }
        }

        private void DrawBody()
        {
            var targets = _editor.targets;
            var shadows = new List<UIShadow>();
            foreach (var item in targets)
                if (item != null && ((ProceduralImage)item).TryGetComponent<UIShadow>(out var shadow) && shadow != null)
                    shadows.Add(shadow);

            EditorGUI.showMixedValue = shadows.Count != 0 && shadows.Count != targets.Length;
            EditorGUI.BeginChangeCheck();
            var enabled = EditorGUILayout.Toggle(ENABLED, shadows.Count == targets.Length);
            EditorGUI.showMixedValue = false;
            if (EditorGUI.EndChangeCheck())
            {
                foreach (var item in targets)
                    ManagedShadow.SetEnabled(((ProceduralImage)item).gameObject, enabled);
                EditorApplication.QueuePlayerLoopUpdate();
                return;
            }

            if (shadows.Count == 0)
                return;

            var serialized = new SerializedObject(shadows.ToArray());
            serialized.Update();

            EditorGUI.BeginChangeCheck();
            var sample = serialized.FindProperty("sampleContentColor");
            var colorProperty = serialized.FindProperty("color");
            EditorGUILayout.PropertyField(sample, SAMPLE);
            if (!sample.hasMultipleDifferentValues && sample.boolValue)
                DrawStrength(colorProperty);
            else
                EditorGUILayout.PropertyField(colorProperty, COLOR);

            EditorGUILayout.PropertyField(serialized.FindProperty("offset"), OFFSET);
            EditorGUILayout.PropertyField(serialized.FindProperty("size"), SIZE);
            EditorGUILayout.PropertyField(serialized.FindProperty("spread"), SPREAD);

            if (EditorGUI.EndChangeCheck())
            {
                serialized.ApplyModifiedProperties();
                foreach (var shadow in shadows)
                    shadow.Refresh();
                EditorApplication.QueuePlayerLoopUpdate();
            }
        }

        private static void DrawStrength(SerializedProperty colorProperty)
        {
            EditorGUI.showMixedValue = colorProperty.hasMultipleDifferentValues;
            EditorGUI.BeginChangeCheck();
            var strength = EditorGUILayout.Slider(STRENGTH, colorProperty.colorValue.a, 0f, 1f);
            if (EditorGUI.EndChangeCheck())
            {
                var value = colorProperty.colorValue;
                value.a = strength;
                colorProperty.colorValue = value;
            }

            EditorGUI.showMixedValue = false;
        }

        private IReadOnlyList<SectionBadge> BuildBadges()
        {
            var badges = new List<SectionBadge>();
            if (_editor.target is ProceduralImage image && image.TryGetComponent<UIShadow>(out var shadow))
            {
                var color = shadow.Color;
                badges.Add(SectionBadge.Create(
                    $"Shadow: size {shadow.Size:0.##}, spread {shadow.Spread:0.##}",
                    rect => BadgeGlyphs.Swatch(rect, color, color)));
            }

            return badges;
        }
    }

    internal static class ManagedShadow
    {
        internal static void SetEnabled(GameObject gameObject, bool enabled)
        {
            var has = gameObject.TryGetComponent<UIShadow>(out var shadow);
            if (enabled && !has)
            {
                shadow = Undo.AddComponent<UIShadow>(gameObject);
                Hide(shadow);
            }
            else if (!enabled && has)
            {
                Undo.DestroyObjectImmediate(shadow);
            }
        }

        internal static void HideManagedShadow(GameObject gameObject)
        {
            if (gameObject != null && gameObject.TryGetComponent<UIShadow>(out var shadow))
                Hide(shadow);
        }

        private static void Hide(UIShadow shadow)
        {
            if ((shadow.hideFlags & HideFlags.HideInInspector) != 0)
                return;

            shadow.hideFlags |= HideFlags.HideInInspector;
        }
    }
}
