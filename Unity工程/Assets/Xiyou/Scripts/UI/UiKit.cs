using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

namespace Xiyou
{
    public static class UiKit
    {
        static Font _font;

        public static Font UiFont()
        {
            if (_font != null) return _font;
            try { _font = Font.CreateDynamicFontFromOSFont(new string[] { "Microsoft YaHei", "SimHei", "SimSun", "Noto Sans CJK SC", "Arial" }, 16); }
            catch { }
            if (_font == null) { try { _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { } }
            if (_font == null) { try { _font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { } }
            return _font;
        }

        public static RectTransform Rect(GameObject go, float ax, float ay, float bx, float by, float l, float t, float r, float b)
        {
            RectTransform rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(ax, ay);
            rt.anchorMax = new Vector2(bx, by);
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        public static GameObject Panel(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return go;
        }

        public static Text Label(Transform parent, string txt, int size, Color color, TextAnchor anchor)
        {
            GameObject go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Text t = go.GetComponent<Text>();
            t.font = UiFont();
            t.text = txt;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Button Btn(Transform parent, string txt, int size, Color bg, UnityAction cb)
        {
            GameObject go = new GameObject("Btn", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.color = bg;
            Button b = go.GetComponent<Button>();
            b.targetGraphic = img;
            if (cb != null) b.onClick.AddListener(cb);
            Text t = Label(go.transform, txt, size, Color.white, TextAnchor.MiddleCenter);
            Rect(t.gameObject, 0f, 0f, 1f, 1f, 4f, 2f, 4f, 2f);
            return b;
        }

        public static void Clear(Transform t)
        {
            if (t == null) return;
            int n = t.childCount;
            for (int i = 0; i < n; i++)
            {
                GameObject go = t.GetChild(i).gameObject;
                go.SetActive(false);
                Object.Destroy(go);
            }
        }

        public static Color HpColor(int hp, int max)
        {
            if (hp <= 1) return new Color(1f, 0.35f, 0.35f);
            if (hp * 2 <= max) return new Color(1f, 0.7f, 0.3f);
            return new Color(0.5f, 0.95f, 0.55f);
        }
    }
}
