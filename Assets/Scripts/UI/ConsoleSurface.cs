using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Lifeline
{
    // World-space instruments use top-left design coordinates. The same transforms
    // place the graphics and intersect the controller ray, including across tilted panels.
    internal sealed class ConsoleSurface
    {
        public const float Unit = .0015f;
        public static readonly Color Ink = RGB(0x0C1C2A);
        public static readonly Color Plate = RGB(0x1C3549);
        public static readonly Color White = RGB(0xEDF6FC);
        public static readonly Color Muted = RGB(0xA6BCCB);
        public static readonly Color Mint = RGB(0x64F2C7);
        public static readonly Color Amber = RGB(0xFFBD60);
        public static readonly Color Blue = RGB(0x6FD7FF);
        public static readonly Color Red = RGB(0xFF776C);
        public static Color RGB(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);

        public readonly RectTransform Root;
        private readonly Font font;
        private readonly List<Key> keys = new List<Key>();

        internal sealed class Key
        {
            public Image Face;
            public Text Label;
            public Action Select;
            public int Dock = -1;
            public bool Enabled = true;
            public Color Fill = Plate;
            public void Highlight(bool over)
            {
                Face.color = over && Enabled ? Color.Lerp(Fill, White, .25f) : Fill;
            }
        }

        public ConsoleSurface(Transform parent, string name, float x, float y, float z,
            float width, float height, float yaw = 0, float pitch = 0, bool backing = true)
        {
            var canvas = new GameObject(name, typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            Root = (RectTransform)canvas.transform;
            Root.SetParent(parent, false);
            Root.sizeDelta = new Vector2(width, height);
            Root.localScale = Vector3.one * Unit;
            Root.localPosition = new Vector3(x * Unit, y * Unit, z);
            Root.localRotation = Quaternion.Euler(pitch, yaw, 0);
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (!backing) return;
            Box(0, 0, width, height, Ink);
            Box(0, 0, width, 3, RGB(0x45708A));
            Box(0, 0, 62, 4, Mint);
        }

        private T Add<T>(string name, float x, float y, float w, float h) where T : Graphic
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(T));
            var item = go.GetComponent<T>();
            var rect = item.rectTransform;
            rect.SetParent(Root, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            item.raycastTarget = false;
            return item;
        }

        public Image Box(float x, float y, float w, float h, Color color)
        {
            var item = Add<Image>("Plate", x, y, w, h);
            item.color = color;
            return item;
        }

        public RawImage Art(string name, float x, float y, float w, float h)
        {
            var art = Add<RawImage>(name, x, y, w, h);
            art.texture = Resources.Load<Texture2D>(name);
            return art;
        }

        public Text Label(string value, float x, float y, float w, float h, int size,
            Color color, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            var text = Add<Text>("Readout", x, y, w, h);
            text.font = font;
            text.alignment = anchor;
            text.fontSize = size;
            text.color = color;
            text.supportRichText = false;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 12;
            text.resizeTextMaxSize = size;
            text.text = value;
            return text;
        }

        public Key Button(string title, float x, float y, float w, float h, Action select, int size = 24)
        {
            var key = new Key {
                Face = Box(x, y, w, h, Plate),
                Label = Label(title, x + 6, y + 2, w - 12, h - 4, size, White, TextAnchor.MiddleCenter),
                Select = select
            };
            keys.Add(key);
            return key;
        }

        public bool Hit(Ray ray, out Vector3 point, out Key target)
        {
            target = null;
            point = default;
            if (!new Plane(Root.forward, Root.position).Raycast(ray, out float distance)) return false;
            point = ray.GetPoint(distance);
            if (!Root.rect.Contains(Root.InverseTransformPoint(point))) return false;
            foreach (var key in keys)
            {
                var r = key.Face.rectTransform;
                if (key.Enabled && r.rect.Contains(r.InverseTransformPoint(point))) target = key;
            }
            return true;
        }

        public void Highlight(Key hover)
        {
            foreach (var key in keys) key.Highlight(key == hover);
        }
    }
}
