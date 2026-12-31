using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Xiyou
{
    public class FxLayer
    {
        class Entry
        {
            public Text text;
            public Vector2 pos;
            public float life;
            public float total;
        }

        Transform _root;
        readonly List<Entry> _live = new List<Entry>();
        AudioSource _audio;
        AudioClip _sfxCard, _sfxHit, _sfxHeal, _sfxWin;

        public void Init(Transform canvas, Transform audioHost)
        {
            GameObject go = UiKit.Panel(canvas, "FxLayer", new Color(0, 0, 0, 0));
            UiKit.Rect(go, 0f, 0f, 1f, 1f, 0f, 0f, 0f, 0f);
            _root = go.transform;

            if (audioHost != null)
            {
                _audio = audioHost.GetComponent<AudioSource>();
                if (_audio == null) _audio = audioHost.gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
            }
            _sfxCard = Tone("sfxCard", 560f, 0.08f);
            _sfxHit = Tone("sfxHit", 180f, 0.16f);
            _sfxHeal = Tone("sfxHeal", 720f, 0.15f);
            _sfxWin = Tone("sfxWin", 880f, 0.5f);
        }

        static AudioClip Tone(string name, float freq, float dur)
        {
            int rate = 44100;
            int n = Mathf.Max(1, (int)(rate * dur));
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / rate;
                float env = 1f - (float)i / n;
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.25f;
            }
            AudioClip clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void Play(AudioClip c)
        {
            if (_audio == null || c == null) return;
            _audio.PlayOneShot(c, 0.6f);
        }

        public void Consume(List<Engine.FxItem> items)
        {
            if (items == null || items.Count == 0) return;
            for (int i = 0; i < items.Count; i++)
            {
                Engine.FxItem it = items[i];
                Color col;
                int size;
                if (it.kind == 2) { col = new Color(1f, 0.92f, 0.6f); size = 18; Play(_sfxCard); }
                else if (it.kind == 1) { col = new Color(0.5f, 1f, 0.6f); size = 26; Play(_sfxHeal); }
                else { col = new Color(1f, 0.4f, 0.4f); size = 28; Play(_sfxHit); }

                float x = 0.1f + (it.seat % 5) * 0.18f;
                float y = it.kind == 2 ? 0.55f : 0.72f;
                Add(it.text, col, size, x, y);
            }
            items.Clear();
        }

        void Add(string txt, Color col, int size, float ax, float ay)
        {
            Text t = UiKit.Label(_root, txt, size, col, TextAnchor.MiddleCenter);
            RectTransform rt = t.rectTransform;
            rt.anchorMin = new Vector2(ax, ay);
            rt.anchorMax = new Vector2(ax, ay);
            rt.sizeDelta = new Vector2(220f, 40f);

            Entry e = new Entry();
            e.text = t;
            e.pos = new Vector2(ax, ay);
            e.total = it_kind_dur(size);
            e.life = e.total;
            _live.Add(e);
        }

        static float it_kind_dur(int size) { return size >= 26 ? 0.9f : 1.1f; }

        public void Tick(float dt)
        {
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                Entry e = _live[i];
                e.life -= dt;
                if (e.life <= 0f)
                {
                    Object.Destroy(e.text.gameObject);
                    _live.RemoveAt(i);
                    continue;
                }
                float p = 1f - e.life / e.total;
                e.text.rectTransform.anchorMin = new Vector2(e.pos.x, e.pos.y + p * 0.12f);
                e.text.rectTransform.anchorMax = new Vector2(e.pos.x, e.pos.y + p * 0.12f);
                Color c = e.text.color;
                c.a = 1f - p;
                e.text.color = c;
            }
        }

        public void PlayWin() { Play(_sfxWin); }
    }
}
