using UnityEngine;

namespace Game.Bootstrap
{
    internal static class GoldenLeaves
    {
        // 一次提交整片落叶。顶点保存初始中心，UV 描述叶尖、叶脉和两翼。
        public static Mesh Build()
        {
            const int count = 96;
            var points = new Vector3[count * 8];
            var uv = new Vector2[points.Length];
            var triangles = new int[count * 24];
            Vector2[] leaf =
            {
                new(0, -1), new(-.39f, -.34f), new(0, -.34f), new(.39f, -.34f),
                new(-.31f, .37f), new(0, .37f), new(.31f, .37f), new(0, 1)
            };
            int[] faces = { 0,1,2, 0,2,3, 1,4,2, 2,4,5, 2,5,3, 3,5,6, 4,7,5, 5,7,6 };
            for (int i = 0; i < count; i++)
            {
                float x = (i * 37 % count) / 95f;
                float y = (i * 61 % count) / 95f;
                float z = (i * 23 % count) / 95f;
                var center = new Vector3(-4.5f + x * 14f, 3.4f + y * 6.6f, -6f + z * 17f);
                for (int j = 0; j < leaf.Length; j++)
                {
                    points[i * 8 + j] = center;
                    uv[i * 8 + j] = leaf[j];
                }
                for (int j = 0; j < faces.Length; j++)
                    triangles[i * faces.Length + j] = i * 8 + faces[j];
            }
            return new Mesh
            {
                name = "VFX_BridgeGoldenLeaves", vertices = points, uv = uv, triangles = triangles,
                bounds = new Bounds(new Vector3(2, 4, 2), new Vector3(24, 20, 24))
            };
        }
    }
}
