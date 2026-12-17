using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace ProceduralUI.Editor
{
    internal sealed class ColorSlotField
    {
        private static IReadOnlyList<IColorSlotExtension> _extensions;

        private readonly VisualElement _field;
        private readonly List<VisualElement> _slots = new();
        private bool _visible = true;
        private bool _overridden;

        private ColorSlotField(VisualElement field) => _field = field;

        private static IReadOnlyList<IColorSlotExtension> Extensions
            => _extensions ??= TypeCache.GetTypesDerivedFrom<IColorSlotExtension>()
                .Where(type => !type.IsAbstract && !type.IsInterface && type.GetConstructor(Type.EmptyTypes) != null)
                .Select(type => (IColorSlotExtension)Activator.CreateInstance(type))
                .ToList();

        internal static ColorSlotField Add(VisualElement parent, VisualElement field, ColorSlot slot, string label, IReadOnlyList<Object> targets)
        {
            var result = new ColorSlotField(field);
            parent.Add(field);
            foreach (var extension in Extensions)
            {
                var element = extension.CreateSlot(new ColorSlotContext(slot, label, targets, result.SetOverridden));
                if (element == null)
                    continue;

                result._slots.Add(element);
                parent.Add(element);
            }

            return result;
        }

        internal void SetVisible(bool visible)
        {
            _visible = visible;
            Apply();
        }

        private void SetOverridden(bool overridden)
        {
            _overridden = overridden;
            Apply();
        }

        private void Apply()
        {
            InspectorSection.SetVisible(_field, _visible && !_overridden);
            foreach (var slot in _slots)
                InspectorSection.SetVisible(slot, _visible);
        }
    }
}
