using System;
using System.Collections.Generic;
using Object = UnityEngine.Object;

namespace ProceduralUI.Editor
{
    public sealed class ColorSlotContext
    {
        private readonly Action<bool> _setOverridden;

        public ColorSlot Slot { get; }
        public string Label { get; }
        public IReadOnlyList<Object> Targets { get; }

        internal ColorSlotContext(ColorSlot slot, string label, IReadOnlyList<Object> targets, Action<bool> setOverridden)
        {
            Slot = slot;
            Label = label;
            Targets = targets;
            _setOverridden = setOverridden;
        }

        /// <summary>
        /// Hides the slot's own color field while another system provides the color.
        /// </summary>
        public void SetOverridden(bool overridden)
            => _setOverridden(overridden);
    }
}
