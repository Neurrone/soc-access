using System.Collections.Generic;
using System.Reflection;
using DG.Tweening;
using HarmonyLib;
using SongsOfConquest.Client.Adventure;
using SongsOfConquest.Client.UI;
using SongsOfConquestAccess.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SongsOfConquestAccess.Adapters
{
    public sealed class LetterboxStoryTextAdapter : IStoryTextAdapter
    {
        private static readonly AccessTools.FieldRef<LetterboxStoryText, UITransform> ContainerRef =
            AccessTools.FieldRefAccess<LetterboxStoryText, UITransform>("_container");

        private static readonly AccessTools.FieldRef<LetterboxStoryText, UITextMesh> TitleTextRef =
            AccessTools.FieldRefAccess<LetterboxStoryText, UITextMesh>("_titleText");

        private static readonly AccessTools.FieldRef<LetterboxStoryText, UITextMesh> LoreTextRef =
            AccessTools.FieldRefAccess<LetterboxStoryText, UITextMesh>("_loreText");

        private static readonly AccessTools.FieldRef<LetterboxStoryText, Image> TopLetterboxRef =
            AccessTools.FieldRefAccess<LetterboxStoryText, Image>("_topLetterbox");

        private static readonly AccessTools.FieldRef<LetterboxStoryText, Image> BottomLetterboxRef =
            AccessTools.FieldRefAccess<LetterboxStoryText, Image>("_bottomLetterbox");

        private static readonly AccessTools.FieldRef<LetterboxStoryText, CanvasGroup> GradientsRef =
            AccessTools.FieldRefAccess<LetterboxStoryText, CanvasGroup>("_gradients");

        private static readonly AccessTools.FieldRef<LetterboxStoryText, CanvasGroup> TextCanvasGroupRef =
            AccessTools.FieldRefAccess<LetterboxStoryText, CanvasGroup>("_textCanvasGroup");

        private static readonly AccessTools.FieldRef<LetterboxStoryText, Coroutine> TypeRoutineRef =
            AccessTools.FieldRefAccess<LetterboxStoryText, Coroutine>("_typeRoutine");

        private static readonly AccessTools.FieldRef<LetterboxStoryText, Lavapotion.Utilities.Async> LoreAsyncRef =
            AccessTools.FieldRefAccess<LetterboxStoryText, Lavapotion.Utilities.Async>("_loreAsync");

        private static readonly MethodInfo AbortCurrentStateMethod =
            AccessTools.Method(typeof(LetterboxStoryText), "AbortCurrentState");

        private readonly LetterboxStoryText _storyText;

        public LetterboxStoryTextAdapter(LetterboxStoryText storyText)
        {
            _storyText = storyText;
        }

        public object SourceKey
        {
            get { return _storyText; }
        }

        /// <summary>The line's own token, the subject the story text's letterbox source is keyed on
        /// (adapter-lifetime-plan.md): <c>Show</c> assigns a fresh <c>Async</c> for every line, over a
        /// band that is still up as well, and the hide clears it. One field read.</summary>
        public static object OpeningOf(LetterboxStoryText storyText)
        {
            return storyText != null ? LoreAsyncRef(storyText) : null;
        }

        public string Title
        {
            get { return IsTitleVisible() ? SpokenLines.Clean(GetText(TitleTextRef)) : string.Empty; }
        }

        public string Body
        {
            get { return _body.Joined(RawBody); }
        }

        /// <summary>Whether the source is drawing any body at all.</summary>
        public bool HasBody
        {
            get { return _body.HasAny(RawBody); }
        }

        /// <summary>The paragraphs the game broke the lore text into, kept apart rather than
        /// collapsed: the story is read a paragraph at a time.</summary>
        public IList<string> BodyLines
        {
            get { return _body.Lines(RawBody); }
        }

        // The body, split at most once a frame: the guard, the node and the screen's own name all
        // ask for it (AGENTS.md, Performance).
        private readonly BodyText _body = new BodyText();

        private string RawBody
        {
            get { return GetText(LoreTextRef); }
        }

        public bool IsPresent()
        {
            if (_storyText == null)
            {
                return false;
            }

            UITransform container = ContainerRef(_storyText);
            if (container == null)
            {
                return false;
            }

            Component component = container as Component;
            return GameObjects.IsLive(component)
                && GameObjects.IsLiveSceneObject(component)
                && HasTextStarted();
        }

        public bool AdvanceNow()
        {
            if (!IsPresent() || AbortCurrentStateMethod == null)
            {
                return false;
            }

            bool wasTyping = IsTyping();
            AbortCurrentStateMethod.Invoke(_storyText, null);
            if (wasTyping && IsPresent())
            {
                CompleteVisibleTextTweens();
                AbortCurrentStateMethod.Invoke(_storyText, null);
            }

            return true;
        }

        private bool IsTyping()
        {
            return _storyText != null && TypeRoutineRef(_storyText) != null;
        }

        private bool HasTextStarted()
        {
            UITextMesh loreText = _storyText != null ? LoreTextRef(_storyText) : null;
            TMP_Text tmpText = loreText as TMP_Text;
            return !IsTyping()
                || tmpText == null
                || tmpText.maxVisibleCharacters > 0;
        }

        private bool IsTitleVisible()
        {
            if (_storyText == null || TitleTextRef == null)
            {
                return false;
            }

            UITextMesh titleText = TitleTextRef(_storyText);
            Component component = titleText as Component;
            return titleText != null
                && titleText.Active
                && component != null
                && component.gameObject != null
                && component.gameObject.activeInHierarchy;
        }

        private void CompleteVisibleTextTweens()
        {
            CompleteTween(TextCanvasGroupRef(_storyText));
            CompleteTween(GradientsRef(_storyText));

            Image topLetterbox = TopLetterboxRef(_storyText);
            if (topLetterbox != null)
            {
                CompleteTween(topLetterbox.rectTransform);
            }

            Image bottomLetterbox = BottomLetterboxRef(_storyText);
            if (bottomLetterbox != null)
            {
                CompleteTween(bottomLetterbox.rectTransform);
            }
        }

        private static void CompleteTween(object target)
        {
            if (target != null)
            {
                DOTween.Kill(target, true);
            }
        }

        private string GetText(AccessTools.FieldRef<LetterboxStoryText, UITextMesh> textRef)
        {
            if (_storyText == null || textRef == null)
            {
                return string.Empty;
            }

            return UITextMeshTextUtility.GetEffectiveText(textRef(_storyText));
        }

    }
}
