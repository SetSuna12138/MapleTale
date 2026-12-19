using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class AchievementLauncher : HudWindowLauncher
    {
        protected override string Address => "UI/CommonWindow";

        private static readonly (string Title, string Goal, int Current, int Target)[] Samples =
        {
            ("初来乍到", "与枫木村的村长交谈", 1, 1),
            ("街坊邻里", "拜访村里的五位居民", 5, 5),
            ("守卫的特训", "在守卫指导下击败十只怪物", 3, 10),
            ("北谷破阵", "击败山谷入口的首领", 0, 1),
            ("穿过雾桥", "将巡逻员的消息带到森林城", 0, 1)
        };

        protected override void AttachView(GameObject instance)
        {
            var window = (RectTransform)instance.transform;
            window.sizeDelta = new Vector2(800, 648);
            window.Find("Background").GetComponent<Image>().raycastTarget = true;
            var title = window.Find("Header/Title").GetComponent<Text>();
            title.text = "成就";
            WindowButton.Bind(window.Find("Header/ClosePlaceholder"), () => instance.SetActive(false));

            var content = window.Find("Content");
            Color gold = new Color32(244, 197, 117, 255);
            Color green = new Color32(159, 213, 155, 255);
            Color cream = new Color32(233, 220, 200, 255);
            int completed = 0;
            for (int i = 0; i < Samples.Length; i++)
            {
                var item = Samples[i];
                bool done = item.Current >= item.Target;
                if (done) completed++;
                var accent = done ? green : gold;
                var row = Add<Image>(content, $"Achievement_{i + 1}", 0, 54 + i * 90, 752, 80,
                    new Color32(65, 50, 44, 225)).rectTransform;
                Add<Image>(row, "Accent", 0, 0, 4, 80, accent);
                Label(row, "Number", $"{i + 1:00}", 20, 24, 48, 22, accent);
                Label(row, "Title", item.Title, 76, 7, 430, 22, gold);
                Label(row, "Goal", item.Goal, 76, 40, 430, 17, cream);
                Label(row, "Status", done ? "已达成" : $"{item.Current} / {item.Target}",
                    550, 10, 176, 18, accent, TextAnchor.MiddleRight);
                var track = Add<Image>(row, "Progress", 550, 51, 176, 6, new Color32(31, 25, 24, 255));
                Add<Image>(track.transform, "Fill", 0, 0, 176f * item.Current / item.Target, 6, accent);
            }

            Label(content, "Chapter", "枫木村见闻", 0, 8, 320, 23, gold);
            Label(content, "Summary", $"已达成  {completed} / {Samples.Length}", 432, 8, 320, 19,
                cream, TextAnchor.MiddleRight);

            void Label(Transform parent, string name, string value, float x, float y, float width,
                int size, Color color, TextAnchor alignment = TextAnchor.MiddleLeft)
            {
                var label = Add<Text>(parent, name, x, y, width, 32, color);
                label.font = title.font;
                label.fontSize = size;
                label.alignment = alignment;
                label.text = value;
            }
        }

        private static T Add<T>(Transform parent, string name, float x, float y, float width,
            float height, Color color) where T : Graphic
        {
            var child = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            var rect = (RectTransform)child.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            var graphic = child.AddComponent<T>();
            graphic.color = color;
            graphic.raycastTarget = false;
            return graphic;
        }
    }
}
