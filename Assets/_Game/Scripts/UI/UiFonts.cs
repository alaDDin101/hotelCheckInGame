using UnityEngine;
using UnityEngine.UI;

namespace CheckoutAtDawn.UI
{
    public static class UiFonts
    {
        static Font title;
        static Font body;

        public static Font Title
        {
            get
            {
                if (title == null)
                {
                    title = Load("Fonts/Fredoka-SemiBold");
                }

                return title;
            }
        }

        public static Font Body
        {
            get
            {
                if (body == null)
                {
                    body = Load("Fonts/Nunito-Regular");
                }

                return body;
            }
        }

        public static void Apply(Text text, bool useTitle)
        {
            if (text == null)
            {
                return;
            }

            var font = useTitle ? Title : Body;
            if (font != null)
            {
                text.font = font;
            }
        }

        public static void ApplyTree(Transform root)
        {
            if (root == null)
            {
                return;
            }

            var texts = root.GetComponentsInChildren<Text>(true);
            for (var i = 0; i < texts.Length; i++)
            {
                var useTitle = texts[i].gameObject.name == "Clock" || texts[i].gameObject.name == "Result" || texts[i].gameObject.name == "Title";
                Apply(texts[i], useTitle);
            }
        }

        static Font Load(string path)
        {
            var font = Resources.Load<Font>(path);
            if (font != null)
            {
                return font;
            }

            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
    }
}
