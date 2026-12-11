using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Lavapotion.Utilities;
using SongsOfConquest.Client.Adventure;
using SongsOfConquest.Client.UI;
using SongsOfConquestAccess.UI;
using TMPro;
using UnityEngine;

namespace SongsOfConquestAccess.Adapters
{
    public sealed class StoryTextAdapter : IStoryTextAdapter
    {
        private static readonly AccessTools.FieldRef<StoryText, Async> LoreAsyncRef =
            AccessTools.FieldRefAccess<StoryText, Async>("_loreAsync");

        private static readonly AccessTools.FieldRef<StoryText, UITransform> ContainerRef =
            AccessTools.FieldRefAccess<StoryText, UITransform>("_container");

        private static readonly AccessTools.FieldRef<StoryText, UITextMesh> TitleTextRef =
            AccessTools.FieldRefAccess<StoryText, UITextMesh>("_titleText");

        private static readonly AccessTools.FieldRef<StoryText, CanvasGroup> HeaderCanvasGroupRef =
            AccessTools.FieldRefAccess<StoryText, CanvasGroup>("_headerCanvasGroup");

        private static readonly AccessTools.FieldRef<StoryText, UITextMesh> LoreTextRef =
            AccessTools.FieldRefAccess<StoryText, UITextMesh>("_loreText");

        private static readonly AccessTools.FieldRef<StoryText, Coroutine> TypeRoutineRef =
            AccessTools.FieldRefAccess<StoryText, Coroutine>("_typeRoutine");

        private static readonly MethodInfo AbortCurrentStateMethod =
            AccessTools.Method(typeof(StoryText), "AbortCurrentState");

        private readonly StoryText _storyText;

        public StoryTextAdapter(StoryText storyText)
        {
            _storyText = storyText;
        }

        public object SourceKey
        {
            get { return _storyText; }
        }

        /// <summary>The line's own token, the subject the story text's lore source is keyed on
        /// (adapter-lifetime-plan.md): <c>Show</c> assigns a fresh <c>Async</c> for every line, over a
        /// panel that is still up as well, and <c>ForceHide</c> clears it. One field read.</summary>
        public static object OpeningOf(StoryText storyText)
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
            if (_storyText == null || LoreAsyncRef(_storyText) == null)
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
            if (_storyText == null || HeaderCanvasGroupRef == null)
            {
                return false;
            }

            CanvasGroup header = HeaderCanvasGroupRef(_storyText);
            Component component = header as Component;
            return header != null
                && header.alpha > 0.001f
                && component != null
                && component.gameObject != null
                && component.gameObject.activeInHierarchy;
        }

        private string GetText(AccessTools.FieldRef<StoryText, UITextMesh> textRef)
        {
            if (_storyText == null || textRef == null)
            {
                return string.Empty;
            }

            return UITextMeshTextUtility.GetEffectiveText(textRef(_storyText));
        }

    }
}
