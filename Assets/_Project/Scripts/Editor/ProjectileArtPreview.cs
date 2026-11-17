using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace WordWars.EditorTools
{
    /// <summary>
    /// 弹道美术预览渲染器（开发工具，不影响打包）。
    /// 菜单：Word Wars/美术/渲染弹道预览；命令行：
    ///   Unity -batchmode -quit -projectPath "…/Word Wars" -executeMethod WordWars.EditorTools.ProjectileArtPreview.RenderAll
    /// 为什么要有：弹道在真机上只有十几到几十像素，「这版箭图在深色墨路上还看不清」这种判断
    /// 必须按 1920×1080、按真实 PPU 出图看，不能靠 Inspector 放大看 —— 放大看永远好看。
    /// 输出目录：Application.temporaryCachePath/WordWarsArtPreview（不污染工程）。
    /// </summary>
    public static class ProjectileArtPreview
    {
        private const int W = 1920;
        private const int H = 1080;

        private static readonly Color Paper = new Color(0.969f, 0.949f, 0.906f, 1f); // #F7F2E7
        private static readonly Color Road = new Color(0.306f, 0.290f, 0.267f, 1f);  // #4E4A44
        private static readonly Color Vermilion = new Color(0.722f, 0.227f, 0.180f, 1f);

        private static string OutDir => Path.Combine(Application.temporaryCachePath, "WordWarsArtPreview");

        [MenuItem("Word Wars/美术/渲染弹道预览")]
        public static void RenderAll()
        {
            Directory.CreateDirectory(OutDir);
            LogSpriteInfo("Assets/_Project/Resources/Art/Projectiles/arrow_bow.png");
            LogSpriteInfo("Assets/_Project/Resources/Art/Projectiles/arrow_cross.png");

            RenderSizes();
            RenderGlowVariants();
            RenderCompare();
            RenderIceFrames();
            RenderZoom();

            Debug.Log("[ArtPreview] 输出目录：" + OutDir);
        }

        // ============ 图 1：四种箭长 × 弓/弩 × 0°/30°，上半纸面 / 下半墨路 ============

        private static void RenderSizes()
        {
            var ctx = BuildScene();
            float[] lengths = { 0.16f, 0.28f, 0.40f, 0.56f };
            string[] chars = { "弓", "弩" };
            float[] angles = { 0f, 30f };
            float x0 = -6.9f, dx = 3.6f;

            for (int i = 0; i < lengths.Length; i++)
            {
                for (int c = 0; c < chars.Length; c++)
                {
                    for (int a = 0; a < angles.Length; a++)
                    {
                        float x = x0 + dx * i;
                        // 纸面区（墨路带在 y ∈ [-1.3, 1.3] 之外）
                        float yPaper = (c == 0 ? 3.6f : 2.2f) - a * 0.45f;
                        Spawn(ctx, chars[c], lengths[i], angles[a], new Vector3(x, yPaper, -0.35f));
                        // 墨路区（压在深色路面上，看是否还认得出）
                        float yRoad = (c == 0 ? -0.2f : -0.78f) - a * 0.35f;
                        Spawn(ctx, chars[c], lengths[i], angles[a], new Vector3(x, yRoad, -0.35f));
                    }
                }
            }
            Capture(ctx, "proj_sizes.png");
        }

        // ============ 图 2：衬底层 A/B ============
        // 列：完全不垫 / 旧方案（圆形软光斑）/ 新方案（头重尾轻的笔锋拖尾）
        // 行：纸面（弓）/ 墨路（弓）/ 墨路（弩），均为 0.50 箭长
        private static void RenderGlowVariants()
        {
            var ctx = BuildScene();
            float[] xs = { -4.6f, 0f, 4.6f };
            Glow[] modes = { Glow.None, Glow.Disc, Glow.Trail };
            for (int col = 0; col < modes.Length; col++)
            {
                Spawn(ctx, "弓", 0.5f, 0f, new Vector3(xs[col], 3.4f, -0.35f), modes[col]);
                Spawn(ctx, "弓", 0.5f, 0f, new Vector3(xs[col], 0.55f, -0.35f), modes[col]);
                Spawn(ctx, "弩", 0.5f, 0f, new Vector3(xs[col], -0.45f, -0.35f), modes[col]);
            }
            Capture(ctx, "proj_glow.png");
        }

        private enum Glow { Inherit, None, Disc, Trail }

        // ============ 图 3：改前 / 改后 对照 ============
        // 「冰」「弓」「弩」= 已出图；「水」= 还没有图，仍走白图条（旧观感）。
        // 行：纸面 / 墨路，均为 0.50 箭长档。
        private static void RenderCompare()
        {
            var ctx = BuildScene();
            string[] chars = { "冰", "水", "弓", "弩" };
            float[] xs = { -4.5f, -1.5f, 1.5f, 4.5f };
            for (int i = 0; i < chars.Length; i++)
            {
                Spawn(ctx, chars[i], 0.5f, 0f, new Vector3(xs[i], 3.2f, -0.35f));
                Spawn(ctx, chars[i], 0.5f, 0f, new Vector3(xs[i], -0.35f, -0.35f));
            }
            Capture(ctx, "proj_compare.png");
        }

        // ============ 图 4：4× 放大，检查像素边缘与拖尾边界 ============

        private static void RenderZoom()
        {
            var ctx = BuildScene();
            ctx.cam.orthographicSize = 0.9f;
            ctx.cam.transform.position = new Vector3(0f, 0.55f, -10f);
            Spawn(ctx, "弓", 0.5f, 0f, new Vector3(-0.55f, 0.62f, -0.35f), Glow.None);
            Spawn(ctx, "弩", 0.5f, 0f, new Vector3(0.55f, 0.62f, -0.35f), Glow.None);
            Spawn(ctx, "弓", 0.5f, 0f, new Vector3(-0.55f, 0.05f, -0.35f), Glow.Trail);
            Spawn(ctx, "弩", 0.5f, 0f, new Vector3(0.55f, 0.05f, -0.35f), Glow.Trail);
            Capture(ctx, "proj_zoom.png");
        }

        private class Ctx
        {
            public Camera cam;
            public GameObject template;
            public Sprite white;
            public GameParams cfg;
        }

        private static Ctx BuildScene()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var white = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Sprites/white.png");
            var cfg = AssetDatabase.LoadAssetAtPath<GameParams>("Assets/_Project/ScriptableObjects/GameParams.asset");
            if (white == null) { Debug.LogError("[ArtPreview] 找不到 white.png"); return null; }

            var camGo = new GameObject("PreviewCam", typeof(Camera));
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Paper;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 100f;

            MakeQuad(white, "Paper", new Vector3(0f, 0f, 4f), new Vector3(40f, 30f, 1f), Paper);
            MakeQuad(white, "Road", new Vector3(0f, 0f, 3f), new Vector3(40f, 2.6f, 1f), Road);

            var tpl = new GameObject("ProjectileTemplate", typeof(SpriteRenderer));
            var view = tpl.AddComponent<ProjectileView>();
            view.Init(white, cfg);
            tpl.SetActive(false);

            return new Ctx { cam = cam, template = tpl, white = white, cfg = cfg };
        }

        private static void MakeQuad(Sprite white, string name, Vector3 pos, Vector3 scale, Color color)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.position = pos;
            go.transform.localScale = scale;
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = white;
            sr.color = color;
        }

        private static ProjectileView Spawn(Ctx ctx, string charId, float length, float angle, Vector3 pos,
                                  Glow glow = Glow.Inherit, float glowAlpha = 0.45f)
        {
            var go = Object.Instantiate(ctx.template, pos, Quaternion.Euler(0f, 0f, angle));

            var view = go.GetComponent<ProjectileView>();
            view.Show(new ProjectileState
            {
                charId = charId,
                position = new Vector2(pos.x, pos.y),
                speed = 10,
                damage = 1,
            });
            go.transform.rotation = Quaternion.Euler(0f, 0f, angle);

            // 只有箭图档才改缩放（等比）；白图兜底的字保留 ProjectileView 自己的 old 口径
            var dot = go.GetComponent<SpriteRenderer>();
            if (dot != null && dot.sprite != ctx.white)
                go.transform.localScale = new Vector3(length, length, 1f);

            var halo = go.transform.Find("Halo");
            if (halo != null)
            {
                var sr = halo.GetComponent<SpriteRenderer>();
                switch (glow)
                {
                    case Glow.Inherit:
                        break;
                    case Glow.None:
                        sr.enabled = false;
                        break;
                    case Glow.Disc: // 旧方案：圆形软光斑
                        var paper = Paper;
                        paper.a = glowAlpha <= 0f ? 0.45f : glowAlpha;
                        sr.color = paper;
                        sr.sprite = ProjectileView.SoftDisc();
                        halo.localPosition = new Vector3(-0.04f, 0f, 0.02f);
                        halo.localScale = new Vector3(1.50f, 0.85f, 1f);
                        break;
                    case Glow.Trail: // 新方案：笔锋拖尾
                        var wash = Paper;
                        wash.a = glowAlpha <= 0f ? 0.45f : glowAlpha;
                        sr.color = wash;
                        sr.sprite = ProjectileView.BrushTrail();
                        halo.localPosition = new Vector3(-0.26f, 0f, 0.02f);
                        halo.localScale = new Vector3(0.78f, 0.42f, 1f);
                        break;
                }
            }
            go.SetActive(true);
            return go.GetComponent<ProjectileView>();
        }

        /// <summary>
        /// 图 4：序列帧胶片条——把冰的每一帧并排摆出来，看「帧与帧之间有没有位移/跳动」。
        /// 这是序列帧最容易翻车的地方：每帧裁切框不一致 → 播放时整条弹道在抖。
        /// </summary>
        private static void RenderIceFrames()
        {
            var ctx = BuildScene();
            var frames = ProjectileArt.GetFrames("冰");
            if (frames == null || frames.Length == 0)
            {
                Debug.LogWarning("[ArtPreview] 冰没有序列帧，跳过胶片条");
                return;
            }
            Debug.Log("[ArtPreview] 冰帧数=" + frames.Length + " 首帧=" + frames[0].name +
                      " ppu=" + frames[0].pixelsPerUnit);

            int n = frames.Length;
            for (int i = 0; i < n; i++)
            {
                float x = -6.4f + i * (12.8f / Mathf.Max(1, n - 1));
                var v = Spawn(ctx, "冰", 0.5f, 0f, new Vector3(x, 3.0f, -0.35f));
                v.SetFrame(i);
                var v2 = Spawn(ctx, "冰", 0.5f, 0f, new Vector3(x, -0.4f, -0.35f));
                v2.SetFrame(i);
            }
            Capture(ctx, "ice_frames.png");
        }

        private static void Capture(Ctx ctx, string fileName)
        {
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            ctx.cam.targetTexture = rt;
            ctx.cam.Render();

            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = null;

            string path = Path.Combine(OutDir, fileName);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(rt);
            Debug.Log("[ArtPreview] wrote " + path);
        }

        private static void LogSpriteInfo(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) { Debug.LogWarning("[ArtPreview] 缺图：" + path); return; }
            var b = sprite.bounds;
            Debug.Log($"[ArtPreview] {Path.GetFileName(path)} rect={sprite.rect.size} ppu={sprite.pixelsPerUnit} " +
                      $"worldSize=({b.size.x:0.###}, {b.size.y:0.###}) tex={sprite.texture.width}x{sprite.texture.height}");
        }
    }
}
