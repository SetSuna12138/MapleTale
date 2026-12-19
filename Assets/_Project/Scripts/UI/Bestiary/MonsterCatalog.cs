using UnityEngine;

namespace Game.UI
{
    internal sealed class MonsterCatalog
    {
        internal readonly string Address, Name, Note;
        internal readonly int EnemyId;
        internal readonly bool Boss;
        private MonsterCatalog(string model, string name, string note, int id = 0, bool boss = false)
        {
            Address = "Bestiary/" + model;
            Name = name;
            Note = note;
            EnemyId = id;
            Boss = boss;
        }

        internal static readonly MonsterCatalog[] Entries =
        {
            new("Slime", "枫林史莱姆", "村外草地 · 蓄力时退开，等它落地再反击。", 1001),
            new("MushroomAngry", "森林蘑菇精", "东林入口 · 注意孢子攻击的范围。", 1003),
            new("MushroomSmile", "笑脸菇", "头顶一把圆伞，总像在朝过路人微笑。"),
            new("Cactus", "仙人掌精", "一身尖刺，最喜欢向阳的空地。"),
            new("TurtleShell", "龟甲兽", "坚硬的甲壳是它随身携带的堡垒。"),
            new("Beholder", "独眼怪", "一只大眼睛，能在暮色里追踪猎物。"),
            new("ChestMonster", "宝箱怪", "仔细看，宝箱的缝隙里藏着一排尖牙。"),
            new("Bear", "裂角兽", "北谷口 · 前蹄抬起时闪出震地范围。", 3002, true)
        };

        internal static MonsterCatalog Find(int id)
        {
            foreach (var entry in Entries)
                if (id != 0 && entry.EnemyId == id) return entry;
            return null;
        }

        // Measure the posed mesh once. Imported skin bounds include space for the whole animation.
        internal static Vector3 Fit(GameObject model, float height, float maxWidth)
        {
            var root = model.transform;
            root.localPosition = Vector3.zero;
            root.localRotation = Quaternion.identity;
            var animator = model.GetComponentInChildren<Animator>();
            if (animator)
            {
                animator.applyRootMotion = false;
                animator.Update(0);
            }
            var bounds = new Bounds();
            bool any = false;
            var mesh = new Mesh();
            try
            {
                foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (!skin.enabled || !skin.sharedMesh) continue;
                    skin.BakeMesh(mesh);
                    mesh.RecalculateBounds();
                    var b = mesh.bounds;
                    for (int i = 0; i < 8; i++)
                    {
                        var point = new Vector3((i & 1) == 0 ? b.min.x : b.max.x,
                            (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                        point = root.parent.InverseTransformPoint(skin.transform.TransformPoint(point));
                        if (!any) bounds = new Bounds(point, Vector3.zero);
                        else bounds.Encapsulate(point);
                        any = true;
                    }
                }
            }
            finally { Object.Destroy(mesh); }
            if (!any || bounds.size.y < .001f) return Vector3.one;
            float scale = Mathf.Min(height / bounds.size.y, maxWidth / Mathf.Max(bounds.size.x, bounds.size.z));
            root.localScale *= scale;
            root.localPosition = -new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) * scale;
            return bounds.size * scale;
        }
    }
}
