using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>Moving a scrolling list to what the reader is on, the way the game's own navigation
    /// does it: the view moves only as far as it must, so a row already inside it does not jump.</summary>
    public static class ScrollView
    {
        public static void Reveal(ScrollRect scrollRect, RectTransform source)
        {
            if (scrollRect == null || scrollRect.content == null || source == null)
            {
                return;
            }

            RectTransform viewport = Viewport(scrollRect);
            if (viewport == null)
            {
                return;
            }

            // The layout the bounds are measured against is the one the game has drawn so far; a row
            // the menu created this frame has no rect until the canvas is brought up to date.
            Canvas.ForceUpdateCanvases();

            Bounds itemBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, source);
            Reveal(scrollRect, viewport, itemBounds.min.y, itemBounds.max.y);
        }

        /// <summary>The same for one paragraph of a text drawn as a single mesh, counted from 0 by the
        /// line breaks the text was written with; a wrapped paragraph is every line it takes.</summary>
        public static void RevealParagraph(ScrollRect scrollRect, TMP_Text text, int paragraph)
        {
            RectTransform viewport = scrollRect != null && scrollRect.content != null ? Viewport(scrollRect) : null;
            if (viewport == null || text == null)
            {
                return;
            }

            Canvas.ForceUpdateCanvases();

            TMP_TextInfo info = text.textInfo;
            int current = 0;
            int first = -1;
            int last = -1;
            for (int i = 0; i < info.characterCount && current <= paragraph; i++)
            {
                if (current == paragraph)
                {
                    first = first < 0 ? i : first;
                    last = i;
                }

                if (info.characterInfo[i].character == '\n')
                {
                    current++;
                }
            }

            if (first < 0)
            {
                return;
            }

            float top = info.lineInfo[info.characterInfo[first].lineNumber].ascender;
            float bottom = info.lineInfo[info.characterInfo[last].lineNumber].descender;
            Reveal(
                scrollRect,
                viewport,
                viewport.InverseTransformPoint(text.transform.TransformPoint(0f, bottom, 0f)).y,
                viewport.InverseTransformPoint(text.transform.TransformPoint(0f, top, 0f)).y);
        }

        private static RectTransform Viewport(ScrollRect scrollRect)
        {
            return scrollRect.viewport != null
                ? scrollRect.viewport
                : ((Component)scrollRect).GetComponent<RectTransform>();
        }

        private static void Reveal(ScrollRect scrollRect, RectTransform viewport, float bottom, float top)
        {
            Rect viewportRect = viewport.rect;
            float scrollableHeight = scrollRect.content.rect.height - viewportRect.height;
            if (scrollableHeight <= 0f)
            {
                return;
            }

            float normalized = scrollRect.verticalNormalizedPosition;
            if (top > viewportRect.max.y)
            {
                normalized += (top - viewportRect.max.y) / scrollableHeight;
            }
            else if (bottom < viewportRect.min.y)
            {
                normalized -= (viewportRect.min.y - bottom) / scrollableHeight;
            }
            else
            {
                return;
            }

            scrollRect.verticalNormalizedPosition = Mathf.Clamp01(normalized);
        }
    }
}
