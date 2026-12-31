using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Xiyou
{
    public class XiyouBootstrap : MonoBehaviour
    {
        public Vector2 ReferenceResolution = new Vector2(1280, 720);
        public static string LastError = "";

        GameUI _ui;
        GameObject _canvasGo;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            if (Object.FindObjectOfType<XiyouBootstrap>() != null) return;
            GameObject go = new GameObject("XiyouAutoBoot");
            go.AddComponent<XiyouBootstrap>();
            Debug.Log("[Xiyou] AutoBoot 已创建启动对象");
        }

        void Awake()
        {
            Application.targetFrameRate = 60;

            _canvasGo = new GameObject("XiyouCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = _canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = _canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = 0.5f;

            if (Object.FindObjectOfType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                es.transform.SetParent(transform, false);
            }

            try
            {
                Catalog.Load();
                Debug.Log("[Xiyou] 配表武将数=" + Catalog.Heroes.Count);
                _ui = new GameUI();
                _ui.Init(_canvasGo.transform, transform);
                _ui.ShowSelect();
                Debug.Log("[Xiyou] 界面初始化完成");
            }
            catch (System.Exception ex)
            {
                Debug.LogException(ex);
                LastError = ex.ToString();
                ShowFatal(_canvasGo.transform, ex.ToString());
            }
        }

        static void ShowFatal(Transform canvas, string msg)
        {
            GameObject go = new GameObject("FatalError", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Text));
            go.transform.SetParent(canvas, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.02f, 0.02f);
            rt.anchorMax = new Vector2(0.98f, 0.98f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            UnityEngine.UI.Text t = go.GetComponent<UnityEngine.UI.Text>();
            t.font = UiKit.UiFont();
            t.fontSize = 16;
            t.color = new Color(1f, 0.35f, 0.35f);
            t.alignment = TextAnchor.UpperLeft;
            t.text = "【启动失败】把这段发给开发者：\n\n" + msg;
            go.transform.SetAsLastSibling();
        }

        void Update()
        {
            if (_ui == null) return;
            if (Object.FindObjectOfType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                es.transform.SetParent(transform, false);
                Debug.Log("[Xiyou] 补建 EventSystem");
            }
            try
            {
                _ui.E.Tick();
                _ui.Refresh();
            }
            catch (System.Exception ex)
            {
                Debug.LogException(ex);
            }
        }

        void OnGUI()
        {
            if (string.IsNullOrEmpty(LastError)) return;
            GUI.color = Color.white;
            GUI.backgroundColor = new Color(0f, 0f, 0f, 0.85f);
            GUILayout.BeginArea(new Rect(20f, 20f, Screen.width - 40f, Screen.height - 40f));
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("【运行错误】把这段截图发给开发者：");
            GUILayout.Label(LastError);
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }
    }
}
