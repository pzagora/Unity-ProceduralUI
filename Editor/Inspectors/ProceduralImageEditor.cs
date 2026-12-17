using System.Collections.Generic;
using System.Linq;
using Commons.Editor;
using UnityEditor;
using UnityEditor.UI;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;
using Image = UnityEngine.UI.Image;
using Slider = UnityEngine.UI.Slider;
using Toggle = UnityEngine.UIElements.Toggle;

namespace ProceduralUI.Editor
{
    [CustomEditor(typeof(ProceduralImage), true)]
    [CanEditMultipleObjects]
    internal sealed class ProceduralImageEditor : ImageEditor
    {
        private SerializedProperty _cornerMode;
        private SerializedProperty _uniformRadius;
        private SerializedProperty _cornerRadii;
        private SerializedProperty _roundedEdge;
        private SerializedProperty _borderWidth;
        private SerializedProperty _falloffDistance;
        private SerializedProperty _sprite;
        private SerializedProperty _type;
        private SerializedProperty _preserveAspect;
        private SerializedProperty _useSpriteMesh;
        private SerializedProperty _raycastTarget;
        private SerializedProperty _maskable;
        private GradientInspector _gradient;
        private ShadowInspector _shadow;

        private static readonly GUIContent SOURCE_SPRITE = new("Source Sprite");
        private static readonly GUIContent RADIUS = new("Radius", "Corner radius in local UI units.");
        private static readonly GUIContent TOP_LEFT = new("Top Left");
        private static readonly GUIContent TOP_RIGHT = new("Top Right");
        private static readonly GUIContent BOTTOM_LEFT = new("Bottom Left");
        private static readonly GUIContent BOTTOM_RIGHT = new("Bottom Right");
        private static readonly GUIContent BORDER = new("Border Width", "Zero fills the shape. Positive values draw an outline.");
        private static readonly GUIContent FALLOFF = new("Edge Softness", "Anti-aliasing distance in local UI units. Zero produces a hard edge.");
        private static readonly GUIContent MASK_CHILDREN = new("Mask Children",
            "Clip child graphics to this image's rounded shape using a uGUI Mask (added and removed automatically).");
        private static readonly GUIContent SHOW_MASK_GRAPHIC = new("Show Mask Graphic",
            "Draw this image as well as using it to mask its children.");
        private const string APPEARANCE = "Appearance";
        private const string SHAPE = "Shape";
        private const string INTERACTION = "Interaction";
        private const string MASKING = "Masking";
        private const string NATIVE_SIZE = "Set Native Size";
        private const string MATERIAL_WARNING = "A custom material must support the Procedural Image vertex data to render corners and outlines.";
        private const string CORNER_MODE_PROPERTY = "cornerMode";
        private const string UNIFORM_RADIUS_PROPERTY = "uniformRadius";
        private const string CORNER_RADII_PROPERTY = "cornerRadii";
        private const string ROUNDED_EDGE_PROPERTY = "roundedEdge";
        private const string BORDER_WIDTH_PROPERTY = "borderWidth";
        private const string FALLOFF_PROPERTY = "falloffDistance";
        private const string SPRITE_PROPERTY = "m_Sprite";
        private const string TYPE_PROPERTY = "m_Type";
        private const string PRESERVE_ASPECT_PROPERTY = "m_PreserveAspect";
        private const string USE_SPRITE_MESH_PROPERTY = "m_UseSpriteMesh";
        private const string TOP_LEFT_PROPERTY = "x";
        private const string TOP_RIGHT_PROPERTY = "y";
        private const string BOTTOM_RIGHT_PROPERTY = "z";
        private const string BOTTOM_LEFT_PROPERTY = "w";
        private const string GRADIENT_PROPERTY = "gradient";
        private const string TEXTURE_PROPERTY = "texture";
        private const string SOURCE_TEXTURE = "Source Texture";
        private const string RAYCAST_TARGET_PROPERTY = "m_RaycastTarget";
        private const string MASKABLE_PROPERTY = "m_Maskable";
        private const string SHAPE_STATE = "ProceduralUI.Inspector.Shape";
        private const string INTERACTION_STATE = "ProceduralUI.Inspector.Interaction";
        private const string MASKING_STATE = "ProceduralUI.Inspector.Masking";

        protected override void OnEnable()
        {
            base.OnEnable();
            _cornerMode = serializedObject.FindProperty(CORNER_MODE_PROPERTY);
            _uniformRadius = serializedObject.FindProperty(UNIFORM_RADIUS_PROPERTY);
            _cornerRadii = serializedObject.FindProperty(CORNER_RADII_PROPERTY);
            _roundedEdge = serializedObject.FindProperty(ROUNDED_EDGE_PROPERTY);
            _borderWidth = serializedObject.FindProperty(BORDER_WIDTH_PROPERTY);
            _falloffDistance = serializedObject.FindProperty(FALLOFF_PROPERTY);
            _sprite = serializedObject.FindProperty(SPRITE_PROPERTY);
            _type = serializedObject.FindProperty(TYPE_PROPERTY);
            _preserveAspect = serializedObject.FindProperty(PRESERVE_ASPECT_PROPERTY);
            _useSpriteMesh = serializedObject.FindProperty(USE_SPRITE_MESH_PROPERTY);
            _raycastTarget = serializedObject.FindProperty(RAYCAST_TARGET_PROPERTY);
            _maskable = serializedObject.FindProperty(MASKABLE_PROPERTY);
            _gradient = new GradientInspector(serializedObject.FindProperty(GRADIENT_PROPERTY));
            _shadow = new ShadowInspector(this);

            foreach (var item in targets)
            {
                var gameObject = ((ProceduralImage)item).gameObject;
                ManagedMask.HideManagedMask(gameObject);
                ManagedShadow.HideManagedShadow(gameObject);
            }
        }

        public override bool UseDefaultMargins() => false;

        public override VisualElement CreateInspectorGUI()
        {
            var root = InspectorLayout.Create();
            if (serializedObject.FindProperty("m_Script") is { } scriptProperty)
            {
                var script = InspectorLayout.Field(scriptProperty);
                script.SetEnabled(false);
                root.Add(script);
            }
            AddAppearance(root);
            AddShape(root);
            _gradient.AddTo(root);
            _shadow.AddTo(root);
            var interaction = InspectorSection.Add(root, INTERACTION, INTERACTION_STATE, BuildInteractionBadges);
            var raycast = InspectorLayout.Checkbox(_raycastTarget);
            raycast.RegisterValueChangedCallback(_ => raycast.schedule.Execute(() =>
            {
                foreach (var item in targets.OfType<Graphic>())
                    item.SetRaycastDirty();
            }));
            interaction.Add(raycast);
            interaction.Add(InspectorLayout.Field(serializedObject.FindProperty("m_RaycastPadding"), "Raycast Padding"));
            AddMasking(root);
            return root;
        }

        private void AddAppearance(VisualElement root)
        {
            var section = InspectorLayout.AddFoldoutSection(root, APPEARANCE, "ProceduralUI.Inspector.Appearance");
            var sprite = InspectorLayout.AlignField(new ObjectField(SOURCE_SPRITE.text) { objectType = typeof(Sprite), allowSceneObjects = false });
            section.Add(sprite);
            section.Add(InspectorLayout.Field(serializedObject.FindProperty(TEXTURE_PROPERTY), SOURCE_TEXTURE));
            ColorSlotField.Add(section, InspectorLayout.Field(m_Color), ColorSlot.Color, m_Color.displayName, targets);
            section.Add(InspectorLayout.Field(m_Material));
            var materialWarning = InspectorLayout.Hint(MATERIAL_WARNING);
            section.Add(materialWarning);
            section.Add(InspectorLayout.EnumDropdown(_type, "Image Type"));
            var preserve = InspectorLayout.Checkbox(_preserveAspect);
            var useMesh = InspectorLayout.Checkbox(_useSpriteMesh);
            var nativeSize = InspectorLayout.ActionButton(NATIVE_SIZE, SetNativeSize);
            section.Add(preserve);
            section.Add(useMesh);
            section.Add(nativeSize);
            var fillCenter = InspectorLayout.Checkbox(serializedObject.FindProperty("m_FillCenter"));
            var multiplier = InspectorLayout.Field(serializedObject.FindProperty("m_PixelsPerUnitMultiplier"));
            section.Add(fillCenter);
            section.Add(multiplier);
            var borderWarning = new HelpBox("", HelpBoxMessageType.Warning);
            section.Add(borderWarning);

            var filled = new VisualElement();
            section.Add(filled);
            var method = serializedObject.FindProperty("m_FillMethod");
            var originProperty = serializedObject.FindProperty("m_FillOrigin");
            var methodField = InspectorLayout.EnumDropdown(method);
            filled.Add(methodField);
            var origin = new InspectorDropdown("Fill Origin");
            filled.Add(origin);
            var amount = InspectorLayout.Range(serializedObject.FindProperty("m_FillAmount"), 0, 1);
            filled.Add(amount);
            var clockwise = InspectorLayout.Checkbox(serializedObject.FindProperty("m_FillClockwise"), "Clockwise");
            filled.Add(clockwise);
            var drivenHint = InspectorLayout.Hint("Fill Amount is driven by a Slider.");
            filled.Add(drivenHint);

            sprite.RegisterValueChangedCallback(evt =>
            {
                serializedObject.UpdateIfRequiredOrScript();
                _sprite.objectReferenceValue = evt.newValue as Sprite ?? ProceduralImageAssets.WhiteSprite;
                serializedObject.ApplyModifiedProperties();
                foreach (var item in targets)
                    ((ProceduralImage)item).DisableSpriteOptimizations();
                Refresh();
            });
            methodField.RegisterValueChangedCallback(_ =>
            {
                originProperty.intValue = 0;
                serializedObject.ApplyModifiedProperties();
                Refresh();
            });
            origin.RegisterValueChangedCallback(evt =>
            {
                if (evt.newValue < 0)
                    return;
                originProperty.intValue = evt.newValue;
                serializedObject.ApplyModifiedProperties();
            });
            section.TrackSerializedObjectValue(serializedObject, _ => Refresh());
            section.RegisterCallback<ChangeEvent<int>>(_ => section.schedule.Execute(Refresh));
            Refresh();

            void Refresh()
            {
                var image = (ProceduralImage)target;
                var source = _sprite.objectReferenceValue as Sprite;
                var hasSource = source != null && source != ProceduralImageAssets.WhiteSprite;
                sprite.SetValueWithoutNotify(hasSource ? source : null);
                sprite.showMixedValue = _sprite.hasMultipleDifferentValues;
                InspectorSection.SetVisible(materialWarning, m_Material.hasMultipleDifferentValues || m_Material.objectReferenceValue != null);
                var type = _type.hasMultipleDifferentValues ? (Image.Type?)null : (Image.Type)_type.intValue;
                var hasSimpleSize = type == Image.Type.Simple || type == Image.Type.Filled;
                InspectorSection.SetVisible(preserve, hasSimpleSize);
                InspectorSection.SetVisible(useMesh, type == Image.Type.Simple);
                InspectorSection.SetVisible(nativeSize, hasSimpleSize);
                nativeSize.SetEnabled(hasSource && !_sprite.hasMultipleDifferentValues);
                var slicedOrTiled = type is Image.Type.Sliced or Image.Type.Tiled;
                var showTiling = slicedOrTiled && (targets.Length == 1 || targets.All(item => ((Image)item).hasBorder));
                InspectorSection.SetVisible(fillCenter, showTiling && image.hasBorder);
                InspectorSection.SetVisible(multiplier, showTiling);
                var noBorder = slicedOrTiled && source != null && !image.hasBorder;
                var inefficientTiling = noBorder && type == Image.Type.Tiled &&
                    (source.packed || (source.texture != null && source.texture.wrapMode != TextureWrapMode.Repeat));
                borderWarning.text = type == Image.Type.Sliced ? "This sprite has no border."
                    : "For more efficient tiling, use a sprite outside an atlas and set its texture wrap mode to Repeat.";
                InspectorSection.SetVisible(borderWarning, showTiling && ((type == Image.Type.Sliced && noBorder) || inefficientTiling));
                InspectorSection.SetVisible(filled, type == Image.Type.Filled);
                var fill = (Image.FillMethod)method.intValue;
                var names = fill switch
                {
                    Image.FillMethod.Horizontal => new[] { "Left", "Right" },
                    Image.FillMethod.Vertical => new[] { "Bottom", "Top" },
                    Image.FillMethod.Radial90 => new[] { "Bottom Left", "Top Left", "Top Right", "Bottom Right" },
                    Image.FillMethod.Radial180 => new[] { "Bottom", "Left", "Top", "Right" },
                    _ => new[] { "Bottom", "Right", "Top", "Left" }
                };
                origin.SetOptions(names.Select(name => new InspectorDropdown.Option(name)).ToArray(),
                    originProperty.hasMultipleDifferentValues ? -1 : originProperty.intValue);
                origin.SetEnabled(!method.hasMultipleDifferentValues);
                InspectorSection.SetVisible(clockwise, fill > Image.FillMethod.Vertical);
                var driven = image.rectTransform.drivenByObject is Slider slider && slider.fillRect == image.rectTransform;
                amount.SetEnabled(!driven);
                InspectorSection.SetVisible(drivenHint, driven);
            }
        }

        private void AddShape(VisualElement root)
        {
            var section = InspectorSection.Add(root, SHAPE, SHAPE_STATE, BuildShapeBadges);
            var mode = InspectorLayout.EnumDropdown(_cornerMode);
            section.Add(mode);
            var radius = InspectorLayout.Field(_uniformRadius, RADIUS.text, RADIUS.tooltip);
            var edge = InspectorLayout.EnumDropdown(_roundedEdge);
            section.Add(radius);
            section.Add(edge);
            var individual = new VisualElement();
            individual.Add(InspectorLayout.Field(_cornerRadii.FindPropertyRelative(TOP_LEFT_PROPERTY), TOP_LEFT.text));
            individual.Add(InspectorLayout.Field(_cornerRadii.FindPropertyRelative(TOP_RIGHT_PROPERTY), TOP_RIGHT.text));
            individual.Add(InspectorLayout.Field(_cornerRadii.FindPropertyRelative(BOTTOM_LEFT_PROPERTY), BOTTOM_LEFT.text));
            individual.Add(InspectorLayout.Field(_cornerRadii.FindPropertyRelative(BOTTOM_RIGHT_PROPERTY), BOTTOM_RIGHT.text));
            section.Add(individual);
            section.Add(InspectorLayout.Field(_borderWidth, BORDER.text, BORDER.tooltip));
            section.Add(InspectorLayout.Field(_falloffDistance, FALLOFF.text, FALLOFF.tooltip));
            mode.RegisterValueChangedCallback(_ => Refresh());
            section.TrackPropertyValue(_cornerMode, _ => Refresh());
            Refresh();

            void Refresh()
            {
                var current = _cornerMode.hasMultipleDifferentValues ? (CornerMode?)null : (CornerMode)_cornerMode.intValue;
                InspectorSection.SetVisible(radius, current is CornerMode.Uniform or CornerMode.Edge);
                InspectorSection.SetVisible(edge, current == CornerMode.Edge);
                InspectorSection.SetVisible(individual, current == CornerMode.Individual);
            }
        }

        private void AddMasking(VisualElement root)
        {
            var section = InspectorSection.Add(root, MASKING, MASKING_STATE, BuildMaskingBadges);
            section.Add(InspectorLayout.Checkbox(_maskable));
            var enabled = InspectorLayout.AlignField(new Toggle(MASK_CHILDREN.text) { tooltip = MASK_CHILDREN.tooltip });
            enabled.AddToClassList("zagora-checkbox");
            section.Add(enabled);
            var details = new VisualElement();
            section.Add(details);
            var previous = System.Array.Empty<Mask>();
            enabled.RegisterValueChangedCallback(evt =>
            {
                foreach (var item in targets)
                    if (item is ProceduralImage image && image)
                        ManagedMask.SetMaskChildren(image.gameObject, evt.newValue);
                Refresh();
            });
            section.schedule.Execute(Refresh).Every(200);

            void Refresh()
            {
                var images = targets.OfType<ProceduralImage>().Where(image => image).ToArray();
                if (images.Length == 0)
                    return;

                var masks = images.Select(image => image.GetComponent<Mask>()).Where(mask => mask).ToArray();
                enabled.showMixedValue = masks.Length > 0 && masks.Length != images.Length;
                enabled.SetValueWithoutNotify(masks.Length == images.Length);
                if (masks.SequenceEqual(previous))
                    return;

                previous = masks;
                details.Unbind();
                details.Clear();
                if (masks.Length == 0)
                    return;
                var serialized = new SerializedObject(masks);
                details.Add(InspectorLayout.Checkbox(serialized.FindProperty(ManagedMask.ShowMaskGraphicProperty),
                    SHOW_MASK_GRAPHIC.text, SHOW_MASK_GRAPHIC.tooltip));
                details.Bind(serialized);
            }
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawAppearance();
            EditorGUILayout.Space(6);
            DrawShape();
            EditorGUILayout.Space(6);
            _gradient.Draw();
            EditorGUILayout.Space(6);
            _shadow.Draw();
            EditorGUILayout.Space(6);
            DrawInteraction();
            EditorGUILayout.Space(6);
            DrawMasking();
            serializedObject.ApplyModifiedProperties();
        }

        private void DrawAppearance()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField(APPEARANCE, EditorStyles.boldLabel);
                using (new EditorGUI.IndentLevelScope())
                {
                    DrawSprite();
                    AppearanceControlsGUI();
                    if (m_Material.objectReferenceValue != null || m_Material.hasMultipleDifferentValues)
                        EditorGUILayout.HelpBox(MATERIAL_WARNING, MessageType.Info);

                    TypeGUI();
                    if (!_type.hasMultipleDifferentValues && (Image.Type)_type.intValue is Image.Type.Simple or Image.Type.Filled)
                    {
                        EditorGUILayout.PropertyField(_preserveAspect);
                        if ((Image.Type)_type.intValue == Image.Type.Simple)
                            EditorGUILayout.PropertyField(_useSpriteMesh);

                        DrawNativeSize();
                    }
                }
            }
        }

        private void DrawSprite()
        {
            var rect = EditorGUILayout.GetControlRect();
            EditorGUI.BeginProperty(rect, SOURCE_SPRITE, _sprite);
            EditorGUI.showMixedValue = _sprite.hasMultipleDifferentValues;
            var sprite = _sprite.objectReferenceValue as Sprite;
            if (sprite == ProceduralImageAssets.WhiteSprite)
                sprite = null;

            EditorGUI.BeginChangeCheck();
            var selected = EditorGUI.ObjectField(rect, SOURCE_SPRITE, sprite, typeof(Sprite), false) as Sprite;
            if (EditorGUI.EndChangeCheck())
            {
                _sprite.objectReferenceValue = selected != null ? selected : ProceduralImageAssets.WhiteSprite;
                foreach (var item in targets)
                    ((ProceduralImage)item).DisableSpriteOptimizations();
            }

            EditorGUI.showMixedValue = false;
            EditorGUI.EndProperty();
            EditorGUILayout.PropertyField(serializedObject.FindProperty(TEXTURE_PROPERTY), new GUIContent(SOURCE_TEXTURE));
        }

        private void DrawNativeSize()
        {
            using (new EditorGUI.DisabledScope(_sprite.hasMultipleDifferentValues ||
                       _sprite.objectReferenceValue == null || _sprite.objectReferenceValue == ProceduralImageAssets.WhiteSprite))
            {
                var rect = EditorGUI.IndentedRect(EditorGUILayout.GetControlRect());
                if (!GUI.Button(rect, NATIVE_SIZE))
                    return;

                SetNativeSize();
            }
        }

        private void SetNativeSize()
        {
            serializedObject.ApplyModifiedProperties();
            foreach (var item in targets)
            {
                var image = (ProceduralImage)item;
                Undo.RecordObject(image.rectTransform, NATIVE_SIZE);
                image.SetNativeSize();
                PrefabUtility.RecordPrefabInstancePropertyModifications(image.rectTransform);
            }
        }

        private void DrawShape()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                if (!InspectorSection.DrawHeader(SHAPE, SHAPE_STATE, BuildShapeBadges()))
                    return;
                using (new EditorGUI.IndentLevelScope())
                {
                    EditorGUILayout.PropertyField(_cornerMode);
                    if (!_cornerMode.hasMultipleDifferentValues)
                        DrawCornerSettings((CornerMode)_cornerMode.intValue);

                    EditorGUILayout.Space(4);
                    EditorGUILayout.PropertyField(_borderWidth, BORDER);
                    EditorGUILayout.PropertyField(_falloffDistance, FALLOFF);
                }
            }
        }

        private void DrawCornerSettings(CornerMode mode)
        {
            switch (mode)
            {
                case CornerMode.Uniform:
                    EditorGUILayout.PropertyField(_uniformRadius, RADIUS);
                    break;
                case CornerMode.Individual:
                    EditorGUILayout.PropertyField(_cornerRadii.FindPropertyRelative(TOP_LEFT_PROPERTY), TOP_LEFT);
                    EditorGUILayout.PropertyField(_cornerRadii.FindPropertyRelative(TOP_RIGHT_PROPERTY), TOP_RIGHT);
                    EditorGUILayout.PropertyField(_cornerRadii.FindPropertyRelative(BOTTOM_LEFT_PROPERTY), BOTTOM_LEFT);
                    EditorGUILayout.PropertyField(_cornerRadii.FindPropertyRelative(BOTTOM_RIGHT_PROPERTY), BOTTOM_RIGHT);
                    break;
                case CornerMode.Edge:
                    EditorGUILayout.PropertyField(_roundedEdge);
                    EditorGUILayout.PropertyField(_uniformRadius, RADIUS);
                    break;
            }
        }

        private void DrawInteraction()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                if (!InspectorSection.DrawHeader(INTERACTION, INTERACTION_STATE, BuildInteractionBadges()))
                    return;
                using (new EditorGUI.IndentLevelScope())
                    RaycastControlsGUI();
            }
        }

        private void DrawMasking()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                if (!InspectorSection.DrawHeader(MASKING, MASKING_STATE, BuildMaskingBadges()))
                    return;
                using (new EditorGUI.IndentLevelScope())
                {
                    MaskableControlsGUI();
                    DrawMaskControls();
                }
            }
        }

        private void DrawMaskControls()
        {
            var masks = new List<Mask>();
            var withMask = 0;
            foreach (var item in targets)
            {
                var gameObject = ((ProceduralImage)item).gameObject;
                if (gameObject.TryGetComponent<Mask>(out var mask))
                {
                    masks.Add(mask);
                    withMask++;
                }
            }

            EditorGUI.showMixedValue = withMask != 0 && withMask != targets.Length;
            EditorGUI.BeginChangeCheck();
            var enabled = EditorGUILayout.Toggle(MASK_CHILDREN, withMask == targets.Length);
            if (EditorGUI.EndChangeCheck())
            {
                foreach (var item in targets)
                    ManagedMask.SetMaskChildren(((ProceduralImage)item).gameObject, enabled);
            }
            EditorGUI.showMixedValue = false;

            if (masks.Count == 0)
                return;

            using (new EditorGUI.IndentLevelScope())
            {
                var serialized = new SerializedObject(masks.ToArray());
                EditorGUILayout.PropertyField(serialized.FindProperty(ManagedMask.ShowMaskGraphicProperty), SHOW_MASK_GRAPHIC);
                serialized.ApplyModifiedProperties();
            }
        }

        private IReadOnlyList<SectionBadge> BuildShapeBadges()
        {
            var badges = new List<SectionBadge>();

            if (!_cornerMode.hasMultipleDifferentValues && TryGetMaxRadius(out var maxRadius) && maxRadius > 0f)
                badges.Add(SectionBadge.Create(CornerTooltip((CornerMode)_cornerMode.intValue), BadgeGlyphs.RoundedRect));

            if (!_borderWidth.hasMultipleDifferentValues && _borderWidth.floatValue > 0f)
                badges.Add(SectionBadge.Create($"Outline width {_borderWidth.floatValue:0.##}", BadgeGlyphs.Ring));

            if (!_falloffDistance.hasMultipleDifferentValues && _falloffDistance.floatValue > 0f)
                badges.Add(SectionBadge.Create($"Edge softness {_falloffDistance.floatValue:0.##}", BadgeGlyphs.Softness));

            return badges;
        }

        private IReadOnlyList<SectionBadge> BuildInteractionBadges()
        {
            var badges = new List<SectionBadge>();

            if (!_raycastTarget.hasMultipleDifferentValues && _raycastTarget.boolValue)
                badges.Add(SectionBadge.Create("Raycast Target: on", BadgeGlyphs.Crosshair));

            return badges;
        }

        private IReadOnlyList<SectionBadge> BuildMaskingBadges()
        {
            var badges = new List<SectionBadge>();

            if (!_maskable.hasMultipleDifferentValues && _maskable.boolValue)
                badges.Add(SectionBadge.Create("Maskable: on", BadgeGlyphs.FilledSquare));

            if (target is ProceduralImage image && image.TryGetComponent<Mask>(out var mask) && mask.enabled)
                badges.Add(SectionBadge.Create("Masks children", BadgeGlyphs.Mask));

            return badges;
        }

        private bool TryGetMaxRadius(out float maxRadius)
        {
            maxRadius = 0f;
            switch ((CornerMode)_cornerMode.intValue)
            {
                case CornerMode.Uniform:
                case CornerMode.Edge:
                    if (_uniformRadius.hasMultipleDifferentValues)
                        return false;
                    maxRadius = _uniformRadius.floatValue;
                    return true;
                case CornerMode.Individual:
                    if (_cornerRadii.hasMultipleDifferentValues)
                        return false;
                    var radii = _cornerRadii.vector4Value;
                    maxRadius = Mathf.Max(Mathf.Max(radii.x, radii.y), Mathf.Max(radii.z, radii.w));
                    return true;
                case CornerMode.Round:
                    maxRadius = 1f;
                    return true;
                default:
                    return false;
            }
        }

        private string CornerTooltip(CornerMode mode)
        {
            switch (mode)
            {
                case CornerMode.Uniform:
                    return $"Corners: Uniform, radius {_uniformRadius.floatValue:0.##}";
                case CornerMode.Individual:
                    var r = _cornerRadii.vector4Value;
                    return $"Corners: Individual (TL {r.x:0.##}, TR {r.y:0.##}, BR {r.z:0.##}, BL {r.w:0.##})";
                case CornerMode.Edge:
                    var rounded = _roundedEdge.hasMultipleDifferentValues
                        ? string.Empty
                        : _roundedEdge.boolValue ? ", rounded edge" : ", straight edge";
                    return $"Corners: Edge, radius {_uniformRadius.floatValue:0.##}{rounded}";
                case CornerMode.Round:
                    return "Corners: Round (pill)";
                default:
                    return "Corners";
            }
        }
    }
}
