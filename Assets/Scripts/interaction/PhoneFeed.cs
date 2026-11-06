using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace interaction
{
    public class PhoneFeed : MonoBehaviour
    {
        [Header("Content")]
        public Texture2D[] posts;
        public float spacing = 8f;
        public Color backgroundColor = new Color(0.08f, 0.08f, 0.1f, 1f);

        [Header("Screen")]
        public Vector2 screenSizeMeters = new Vector2(0.065f, 0.135f);
        public Vector3 screenLocalPosition = new Vector3(0f, 0f, -0.51f);
        public Vector3 screenLocalEuler = Vector3.zero;
        public float pixelsPerMeter = 5000f;

        [Header("Scrolling")]
        public InputActionProperty scrollAction = new InputActionProperty(
            new InputAction("Phone Scroll", InputActionType.Value, "<XRController>{RightHand}/{Primary2DAxis}", expectedControlType: "Vector2"));
        public float scrollSpeed = 600f;
        public float deadzone = 0.15f;
        public bool invertScroll = false;

        RectTransform content;
        float viewHeight, contentHeight, scroll;

        void OnEnable()
        {
            scrollAction.action?.Enable();
        }

        void OnDisable()
        {
            if (scrollAction.reference == null) scrollAction.action?.Disable();
        }

        void Start() => BuildScreen();

        void Update()
        {
            if (!content || scrollAction.action == null) return;
            float y = scrollAction.action.ReadValue<Vector2>().y;
            if (Mathf.Abs(y) < deadzone) return;
            if (invertScroll) y = -y;

            float maxScroll = Mathf.Max(0f, contentHeight - viewHeight);
            scroll = Mathf.Clamp(scroll + y * scrollSpeed * Time.deltaTime, 0f, maxScroll);
            content.anchoredPosition = new Vector2(0f, scroll);
        }

        void BuildScreen()
        {
            Vector2 sizePx = screenSizeMeters * pixelsPerMeter;
            viewHeight = sizePx.y;

            var canvasGo = new GameObject("PhoneScreen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.layer = gameObject.layer;
            var canvasRect = (RectTransform)canvasGo.transform;
            canvasRect.SetParent(transform, false);
            canvasRect.localPosition = screenLocalPosition;
            canvasRect.localRotation = Quaternion.Euler(screenLocalEuler);
            canvasRect.sizeDelta = sizePx;
            Vector3 parentScale = transform.lossyScale;
            canvasRect.localScale = new Vector3(1f / (pixelsPerMeter * parentScale.x), 1f / (pixelsPerMeter * parentScale.y), 1f / (pixelsPerMeter * parentScale.z));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

            var view = NewUI("Viewport", canvasRect);
            Stretch(view);
            view.gameObject.AddComponent<Image>().color = backgroundColor;
            view.gameObject.AddComponent<RectMask2D>();

            content = NewUI("Content", view);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;

            float y = spacing;
            var validPosts = new List<Texture2D>();
            if (posts != null) foreach (var p in posts) if (p) validPosts.Add(p);
            foreach (var tex in validPosts)
            {
                float width = sizePx.x - 2f * spacing;
                float height = width * tex.height / (float)tex.width;
                var item = NewUI(tex.name, content);
                item.anchorMin = new Vector2(0f, 1f);
                item.anchorMax = new Vector2(1f, 1f);
                item.pivot = new Vector2(0.5f, 1f);
                item.sizeDelta = new Vector2(-2f * spacing, height);
                item.anchoredPosition = new Vector2(0f, -y);
                item.gameObject.AddComponent<RawImage>().texture = tex;
                y += height + spacing;
            }
            contentHeight = y;
            content.sizeDelta = new Vector2(0f, contentHeight);

            if (validPosts.Count == 0) Debug.LogWarning($"PhoneFeed on '{name}': no posts assigned.");
        }

        static RectTransform NewUI(string objectName, Transform parent)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

    #if UNITY_EDITOR
        void Reset()
        {
            const string folder = "Assets/Materials/Bakery/MagazineCovers";
            string[] names = { "01_transgender_insanity", "02_historic_victory", "03_operation_quote", "04_they_them_ad", "05_prison_operations" };
            var list = new List<Texture2D>();
            foreach (var n in names)
            {
                var tex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/{n}.png");
                if (tex) list.Add(tex);
            }
            posts = list.ToArray();
        }
    #endif
    }
}
