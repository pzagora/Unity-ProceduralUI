using System;
using System.Collections.Generic;
using Commons.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProceduralUI.Editor
{
    internal static class InspectorSection
    {
        private const float BadgeSize = 14f;
        private const float BadgeSpacing = 3f;
        private const float BadgeRightPadding = 2f;
        private const float TitleGap = 12f;

        private static GUIStyle _headerStyle;

        internal static void SetVisible(VisualElement element, bool visible)
            => element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

        internal static VisualElement Add(VisualElement root, string title, string key,
            Func<IReadOnlyList<SectionBadge>> getBadges)
        {
            var body = InspectorLayout.AddFoldoutSection(root, title, key);
            var section = body.parent.parent;
            var header = section.Q<Button>();
            var badges = new IMGUIContainer();
            badges.style.position = Position.Absolute;
            badges.style.top = 0;
            badges.style.bottom = 0;
            badges.style.right = 6;
            badges.style.maxWidth = Length.Percent(40);
            badges.onGUIHandler = () =>
            {
                var current = getBadges();
                var width = current.Count * (BadgeSize + BadgeSpacing);
                badges.style.width = width;
                var titleRight = header.Q<Label>(className: "zagora-section__title").layout.xMax;
                if (width <= header.layout.width - titleRight - TitleGap && width <= badges.contentRect.width + 1)
                    DrawBadgeGlyphs(badges.contentRect, current);
            };
            header.Add(badges);
            header.clicked += RefreshBadges;
            header.RegisterCallback<GeometryChangedEvent>(_ => RefreshBadges());
            RefreshBadges();
            return body;

            void RefreshBadges()
            {
                var closed = section.ClassListContains("zagora-section--collapsed");
                SetVisible(badges, closed);
                if (closed)
                    badges.style.width = getBadges().Count * (BadgeSize + BadgeSpacing);
            }
        }

        internal static bool DrawHeader(string title, string stateKey, IReadOnlyList<SectionBadge> badges = null)
        {
            using (new EditorGUI.IndentLevelScope())
            {
                var expanded = SessionState.GetBool(stateKey, true);
                _headerStyle ??= new GUIStyle(EditorStyles.foldout) { fontStyle = FontStyle.Bold };
                var rect = EditorGUILayout.GetControlRect();
                var selected = EditorGUI.Foldout(rect, expanded, title, true, _headerStyle);
                if (selected != expanded)
                    SessionState.SetBool(stateKey, selected);

                if (!selected && badges is { Count: > 0 })
                    DrawBadges(rect, title, badges);

                return selected;
            }
        }

        private static void DrawBadges(Rect rect, string title, IReadOnlyList<SectionBadge> badges)
        {
            var titleRight = EditorGUI.IndentedRect(rect).x + _headerStyle.CalcSize(new GUIContent(title)).x;
            var totalWidth = badges.Count * BadgeSize + (badges.Count - 1) * BadgeSpacing;
            var left = rect.xMax - BadgeRightPadding - totalWidth;

            if (left < titleRight + TitleGap)
                return;

            DrawBadgeGlyphs(rect, badges);
        }

        private static void DrawBadgeGlyphs(Rect rect, IReadOnlyList<SectionBadge> badges)
        {
            var totalWidth = badges.Count * BadgeSize + (badges.Count - 1) * BadgeSpacing;
            var left = rect.xMax - BadgeRightPadding - totalWidth;
            var y = rect.y + (rect.height - BadgeSize) * 0.5f;
            for (var i = 0; i < badges.Count; i++)
            {
                var badgeRect = new Rect(left + i * (BadgeSize + BadgeSpacing), y, BadgeSize, BadgeSize);
                badges[i].Draw(badgeRect);
                GUI.Label(badgeRect, new GUIContent(string.Empty, badges[i].Tooltip));
            }
        }
    }
}
