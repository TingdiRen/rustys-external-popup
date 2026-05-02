using System;
using System.Collections.Generic;
using System.Reflection;
using RustysExternalPopup.Core;
using UnityEngine;

public sealed class SpeechBubblePresenter
{
    private readonly Dictionary<Transform, BubbleView> _views = new Dictionary<Transform, BubbleView>();
    private Sprite _backgroundSprite;

    public bool TryShow(PopupMessage message, float seconds, float verticalOffset)
    {
        Transform target = FindTarget(message);
        if (target == null)
        {
            return false;
        }

        BubbleView view;
        if (!_views.TryGetValue(target, out view) || view == null || view.Root == null)
        {
            view = CreateView(target, verticalOffset);
            _views[target] = view;
        }

        view.Show(Format(message), seconds);
        return true;
    }

    public void Tick()
    {
        var expired = new List<Transform>();
        foreach (KeyValuePair<Transform, BubbleView> pair in _views)
        {
            if (pair.Value == null || pair.Value.Root == null)
            {
                expired.Add(pair.Key);
                continue;
            }

            pair.Value.Tick();
        }

        for (int i = 0; i < expired.Count; i++)
        {
            _views.Remove(expired[i]);
        }
    }

    private Transform FindTarget(PopupMessage message)
    {
        string target = message != null ? message.Target : null;

        ChatterAI[] chatters = UnityEngine.Object.FindObjectsOfType<ChatterAI>();
        Transform chatter = FindChatter(chatters, target);
        if (chatter != null)
        {
            return chatter;
        }

        WorkerAI[] workers = UnityEngine.Object.FindObjectsOfType<WorkerAI>();
        Transform worker = FindByGameObjectName(workers, target);
        if (worker != null)
        {
            return worker;
        }

        CharacterInteraction[] interactions = UnityEngine.Object.FindObjectsOfType<CharacterInteraction>();
        Transform interactionWorker = FindInteractionWorker(interactions, target);
        if (interactionWorker != null)
        {
            return interactionWorker;
        }

        return null;
    }

    private Transform FindChatter(ChatterAI[] chatters, string target)
    {
        if (chatters == null || chatters.Length == 0)
        {
            return null;
        }

        if (!String.IsNullOrWhiteSpace(target))
        {
            for (int i = 0; i < chatters.Length; i++)
            {
                string chatterName = GetPrivateString(chatters[i], "chatterName");
                if (String.Equals(chatterName, target, StringComparison.OrdinalIgnoreCase)
                    || String.Equals(chatters[i].gameObject.name, target, StringComparison.OrdinalIgnoreCase))
                {
                    return chatters[i].transform;
                }
            }
        }

        return chatters[0].transform;
    }

    private Transform FindByGameObjectName(Component[] components, string target)
    {
        if (components == null || components.Length == 0)
        {
            return null;
        }

        if (!String.IsNullOrWhiteSpace(target))
        {
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] != null && String.Equals(components[i].gameObject.name, target, StringComparison.OrdinalIgnoreCase))
                {
                    return components[i].transform;
                }
            }
        }

        return components[0] != null ? components[0].transform : null;
    }

    private Transform FindInteractionWorker(CharacterInteraction[] interactions, string target)
    {
        if (interactions == null || interactions.Length == 0)
        {
            return null;
        }

        string[] names = { "rusty", "haiku", "forbic", "pinion", "echo", "slate" };
        for (int i = 0; i < interactions.Length; i++)
        {
            CharacterInteraction interaction = interactions[i];
            if (interaction == null)
            {
                continue;
            }

            for (int j = 0; j < names.Length; j++)
            {
                if (!String.IsNullOrWhiteSpace(target) && !String.Equals(target, names[j], StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                FieldInfo field = typeof(CharacterInteraction).GetField(names[j], BindingFlags.Public | BindingFlags.Instance);
                Component component = field != null ? field.GetValue(interaction) as Component : null;
                if (component != null)
                {
                    return component.transform;
                }
            }
        }

        return null;
    }

    private string GetPrivateString(object instance, string fieldName)
    {
        if (instance == null)
        {
            return null;
        }

        FieldInfo field = instance.GetType().GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
        return field != null ? field.GetValue(instance) as string : null;
    }

    private BubbleView CreateView(Transform target, float verticalOffset)
    {
        GameObject root = new GameObject("ExternalPopupSpeechBubble");
        root.transform.SetParent(target, false);
        root.transform.localPosition = new Vector3(0f, verticalOffset, 0f);
        root.transform.localRotation = Quaternion.identity;

        GameObject fill = CreateSpriteChild(root.transform, "Fill", new Color(1f, 1f, 1f, 0.95f), 32000);
        GameObject top = CreateSpriteChild(root.transform, "BorderTop", Color.black, 32002);
        GameObject bottom = CreateSpriteChild(root.transform, "BorderBottom", Color.black, 32002);
        GameObject left = CreateSpriteChild(root.transform, "BorderLeft", Color.black, 32002);
        GameObject right = CreateSpriteChild(root.transform, "BorderRight", Color.black, 32002);

        GameObject text = new GameObject("Text");
        text.transform.SetParent(root.transform, false);
        text.transform.localPosition = new Vector3(0f, 0.02f, -0.01f);
        var textMesh = text.AddComponent<TextMesh>();
        textMesh.anchor = TextAnchor.MiddleCenter;
        textMesh.alignment = TextAlignment.Center;
        textMesh.characterSize = 0.12f;
        textMesh.fontSize = 40;
        textMesh.color = Color.black;
        var textRenderer = text.GetComponent<MeshRenderer>();
        textRenderer.sortingOrder = 32001;

        return new BubbleView(
            root,
            fill.transform,
            top.transform,
            bottom.transform,
            left.transform,
            right.transform,
            textMesh,
            textRenderer);
    }

    private GameObject CreateSpriteChild(Transform parent, string name, Color color, int sortingOrder)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent, false);
        var renderer = child.AddComponent<SpriteRenderer>();
        renderer.sprite = GetBackgroundSprite();
        renderer.color = color;
        renderer.sortingOrder = sortingOrder;
        return child;
    }

    private Sprite GetBackgroundSprite()
    {
        if (_backgroundSprite != null)
        {
            return _backgroundSprite;
        }

        var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        _backgroundSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        return _backgroundSprite;
    }

    private static string Format(PopupMessage message)
    {
        return message != null ? message.Message : String.Empty;
    }

    private sealed class BubbleView
    {
        private readonly Transform _fill;
        private readonly Transform _top;
        private readonly Transform _bottom;
        private readonly Transform _left;
        private readonly Transform _right;
        private readonly TextMesh _text;
        private readonly MeshRenderer _textRenderer;
        private float _hideAt;

        public BubbleView(
            GameObject root,
            Transform fill,
            Transform top,
            Transform bottom,
            Transform left,
            Transform right,
            TextMesh text,
            MeshRenderer textRenderer)
        {
            Root = root;
            _fill = fill;
            _top = top;
            _bottom = bottom;
            _left = left;
            _right = right;
            _text = text;
            _textRenderer = textRenderer;
            Root.SetActive(false);
        }

        public GameObject Root { get; private set; }

        public void Show(string text, float seconds)
        {
            SpeechBubbleLayout layout = SpeechBubbleLayout.Create(text, 160, 24, 5);
            _text.text = layout.Text;
            Root.SetActive(true);
            ResizeFrame(layout);
            _hideAt = Time.time + Math.Max(1f, seconds);
        }

        public void Tick()
        {
            Root.transform.rotation = Quaternion.identity;
            if (Root.activeSelf && Time.time >= _hideAt)
            {
                Root.SetActive(false);
            }
        }

        private void ResizeFrame(SpeechBubbleLayout layout)
        {
            Bounds bounds = _textRenderer.bounds;
            Vector3 lossyScale = Root.transform.lossyScale;
            float parentScaleX = Math.Max(0.001f, Math.Abs(lossyScale.x));
            float parentScaleY = Math.Max(0.001f, Math.Abs(lossyScale.y));

            float textWidth = bounds.size.x / parentScaleX;
            float textHeight = bounds.size.y / parentScaleY;
            if (textWidth <= 0.01f || textHeight <= 0.01f)
            {
                textWidth = layout.Width;
                textHeight = layout.Height;
            }

            float paddingX = 0.34f;
            float paddingY = 0.22f;
            float border = 0.045f;
            float width = Math.Max(layout.Width, textWidth + paddingX * 2f);
            float height = Math.Max(layout.Height, textHeight + paddingY * 2f);

            _fill.localPosition = Vector3.zero;
            _fill.localScale = new Vector3(width, height, 1f);

            _top.localPosition = new Vector3(0f, height * 0.5f, 0f);
            _top.localScale = new Vector3(width + border * 2f, border, 1f);

            _bottom.localPosition = new Vector3(0f, -height * 0.5f, 0f);
            _bottom.localScale = new Vector3(width + border * 2f, border, 1f);

            _left.localPosition = new Vector3(-width * 0.5f, 0f, 0f);
            _left.localScale = new Vector3(border, height + border * 2f, 1f);

            _right.localPosition = new Vector3(width * 0.5f, 0f, 0f);
            _right.localScale = new Vector3(border, height + border * 2f, 1f);
        }

    }
}
