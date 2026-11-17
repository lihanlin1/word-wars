# AI 提示词库（Word Wars / 墨守）

> 用法：**母版 + 主体 + 负向** 三段拼起来直接贴。母版负责"风格统一"，主体负责"这是什么东西"，
> 负向负责"别给我加戏"。每批只出一个类别，一次出 4~8 张挑 1 张。

---

## 0. 三条铁律

1. **一图一物。** 一张图只出一个东西（一支箭、一块石头、一个图标），不要"箭和一叠纸"。
2. **背景必须能抠。** 要么纯白、要么透明。不要渐变、不要场景、不要地面投影。
3. **留白 ≥ 10%。** 主体不要顶到画布边缘，旋转和描边都需要余量。

---

## 1. 母版提示词（风格锚，每张图都带）

```text
traditional Chinese ink wash painting, single-color black ink on warm rice paper,
dry brush strokes with visible bristle texture, flying-white (飞白) streaks,
occasional ink splatter dots, high contrast, minimal, elegant, slightly rough edges,
flat orthographic side view, object centered, isolated on pure white background,
even lighting, no shadow, no color, no text, no border, no frame
```

**负向提示词（每张都带）**

```text
colorful, saturated colors, gradient background, scene, landscape, ground shadow, drop shadow,
3d render, photorealistic, depth of field, bokeh, glow, lens flare, neon,
text, watermark, signature, logo, frame, border, multiple objects, clutter, busy background,
low contrast, blurry, jpeg artifacts
```

**通用参数建议**

| 项 | 建议 |
|---|---|
| 尺寸 | 主体用 1024×1024 出，再裁；狭长物（箭/路）用 1024×512 或 1344×768 |
| 步数/CFG | 按模型默认；CFG 别太高（>9 会把墨洗成硬边） |
| 种子 | 同一批**固定种子**只变主体词；定稿后把种子记进本文件 |
| 参考图 | 有 img2img/reference 就喂已定稿的 `arrow_bow.png`，权重 0.3~0.5 |

---

## 2. 弹道（本作最值钱的一类资源）

已定稿参考：`arrow_bow.png`（羽箭 + 飞白 + 溅点）、`arrow_cross.png`（重矢 + 墨点）。
下面每个都要求：**箭尖朝右、横置、长轴水平、含尾迹飞白**——出图后不用转正，直接裁边即可。

### 2.1 矛（AOE 溅射，长枪/戟）

```text
a single long spear in flight, iron spearhead pointing right, horizontal,
black ink brush painting, thick shaft with a few binding knots, wet ink bleeding into paper,
long trailing ink streaks behind the butt end, splatter dots, isolated on pure white background,
side view, no shadow
```

### 2.2 水（缓速/湿，水珠或水刃）

```text
a single crescent-shaped water blade flying to the right, horizontal,
black ink wash, translucent grey wash inside, wet edges, droplets trailing behind,
isolated on pure white background, side view, no shadow
```

### 2.3 冰（冻结控制，冰棱）

```text
a single sharp ice shard flying to the right, horizontal, faceted crystal shape,
black ink line work with cold grey wash, thin frost streaks trailing, small shattered fragments,
isolated on pure white background, side view, no shadow
```

### 2.4 法（符咒/光弹）

```text
a single flying paper talisman (符) tilted to the right, horizontal orientation,
black ink brush, one vertical stroke of seal script suggested as abstract ink marks (no readable text),
faint ink halo around it, trailing paper fibers, isolated on pure white background, no shadow
```

> ⚠️ 符纸类**不要出现可读文字**——AI 写的字一定是错的，而且会和游戏里的塔字打架。只要笔势。

### 2.5 炮（炮弹/墨球）

```text
a single round ink projectile in flight, horizontal, dark solid ink sphere with rough dry-brush edge,
short comet-like ink trail behind, splatter, isolated on pure white background, side view, no shadow
```

### 2.6 烬（对空点杀，火星/灰烬）

```text
a single burning ember streak flying to the right, horizontal,
black ink with tiny grey ash flakes and a few dry-brush sparks, minimal,
isolated on pure white background, side view, no shadow, no actual fire color
```

> 本项目**全场只用墨色**；"火"靠形状和拖尾表达，不要橙色。真需要一点色，用朱砂 `#B83A2E` 一两个点。

### 2.7 镜（镜像，碎片）

```text
a single shard of broken mirror flying to the right, horizontal, sharp angular fragment,
black ink outline with a pale grey inner wash, thin crack lines, small glass dust trailing,
isolated on pure white background, side view, no shadow
```

### 2.8 雷（链电）

```text
a single short lightning bolt shape flying to the right, horizontal, jagged ink stroke,
dry brush with flying-white, a few branching sparks, isolated on pure white background,
side view, no shadow, no glow halo
```

### 2.9 弓 / 弩（已定稿，留档备查）

```text
a single feathered arrow in flight, arrowhead pointing right, horizontal,
black ink brush painting, fletching with flying-white streaks, motion trails, ink splatter dots,
isolated on pure white background, side view, no shadow
```

```text
a single heavy crossbow bolt / short javelin in flight, diamond-shaped iron head pointing right,
horizontal, thick shaft with rope bindings, dense ink splatter and speed streaks behind,
isolated on pure white background, side view, no shadow
```

---

## 3. P0 铺底三件套

### 3.1 宣纸纹理（P0-1）

```text
seamless tileable warm rice paper texture, very subtle, visible long fibers,
faint creases, extremely light ink dust, flat scan, no patterns, no stains, no vignette,
even tone, 1:1, high resolution
```

后处理：**不要直接当背景**。导入后把 alpha 压到 8~12%，颜色乘宣纸底色 `#F7F2E7`，只留纤维。

### 3.2 墨路（P0-2）

```text
a single bold horizontal ink stroke, thick solid black brush band with slightly frayed dry edges,
long horizontal format, uniform darkness in the center, isolated on white background,
no gradient, no texture inside, seamless left and right ends
```

> 路面是**平铺**的：左右两端必须在同一条水平线上、颜色一致，拼接不露缝。
> 更稳的做法是出"一张长图"整条路铺一次，而不是 1 格 1 块。

### 3.3 命中墨点（P0-3）

```text
a single small ink splash burst, radial splatter dots, one heavier center blob,
black ink on white, isolated, centered, no motion, 1:1
```

出 3 张不同密度即可当 3 帧用（间隔 40ms、缩放 0.8→1.15→1.0、透明度 1→0.7→0）。

---

## 4. P1 差异件

### 4.1 塔基（P1-2）

```text
a small flat ink medallion / stone plinth seen from above, irregular rough circle,
black ink outline with very pale grey interior, isolated on white, centered, 1:1,
no text, no symbol, no shadow
```

> 验收：把字放上去，**字还是第一眼看到的**。看不出来就再淡一档。

### 4.2 敌人形状（P1-3）

按族各出一张（兽 / 虫 / 鬼 / 器），统一"墨团剪影 + 干笔边缘"：

```text
a compact dark ink silhouette of a {beast / insect / ghost / vessel}, front-facing,
solid black ink blob with dry-brush edges, tiny irregular splatter, no facial features,
isolated on pure white background, centered, 1:1, no shadow
```

> **不要画脸、不要画眼睛**：敌的字才是身份，脸会抢戏，而且（字 + 脸）两层信息会糊。

### 4.3 UI 纸卡 / 按钮（P1-4）

```text
a single torn-edged paper card, warm off-white rice paper, very subtle fiber,
irregular deckle edge, flat, isolated on white, centered, 1:1, no shadow, no text
```

导入后设 **Sprite Border（九宫格）**，边 12~16px，这样拉伸不糊边。

### 4.4 印章（标题/结算用）

```text
a single square Chinese seal stamp, vermilion red ink only, rough carved border,
abstract seal-script strokes (no readable characters), worn edges, isolated on white, 1:1
```

> 这是全作**唯一建议用红色**的美术件（朱砂 `#B83A2E`），因为它本身就是"印"。

---

## 5. P2 场面

### 5.1 章节远景（每章 1 张，2048×1152）

```text
a vast minimal Chinese ink landscape, { 草原：distant grassland with low hills / 水泽：wide water with reeds and mist / 幽夜：night forest with fog and faint moon / 火山：volcanic ridge with ash and smoke },
single-color black ink wash, 90% empty paper, extremely low contrast, no detail in the foreground,
no characters, no buildings, no text, horizontal, panoramic
```

> 远景的作用是"背景呼吸"，不是"景点"。验收：眯眼看只看到一片灰，睁开眼字清楚。

### 5.2 Boss 立绘（蛟 / 枭 / 麟 / 傩）

```text
a single { giant serpent / owl / qilin / masked deity } drawn in bold Chinese ink brush,
dramatic silhouette, splashing ink, dynamic pose, full body, isolated on pure white background,
no color except black ink and a hint of vermilion, no text, vertical composition
```

> Boss 是"这一章值不值"的门面，值得单独一批（每只出 8~12 张挑 1 张），不要和杂项混着出。

### 5.3 图标（商店/天赋/卡面）

```text
a single minimal ink icon of { obj }, centered, thick brush stroke, solid black on white,
1:1, no text, no border, no shadow, high contrast, readable at 32px
```

验收必须**缩到 32px 看**，看不清就重新出（AI 很容易画出"128px 才好看"的图）。

---

## 6. 一致性的 6 个技巧

1. **固定母版 + 固定负向 + 固定种子**，只改主体词。
2. 把**已定稿的图当参考图**（reference / img2img 0.3~0.5），比任何文字描述都管用。
3. **一批只出一个类别**，不要在一次会话里混着出箭、石头和图标。
4. **对比度上限**：所有背景件出图后先压到 ≤20% 不透明度再放进游戏试，不够再加。
5. **同一批图统一墨色**：后处理时把 RGB 压成 `#11100F`（`prep_sprite.py --ink 17,16,15`），
   不然十张图十个黑，放到一起就是"不统一"。
6. **留 seed 记录**：定稿那一张的 seed + prompt 抄进本文件，换模型/补图时能复现。

---

## 7. 出图后处理（一条命令）

```powershell
# 白底墨稿 → 透明底 + 裁边 + 留白 + Unity .meta
python design/tools/prep_sprite.py art_raw/arrow_spear.png `
    --out "Word Wars/Assets/_Project/Resources/Art/Projectiles" `
    --name arrow_spear --key white --ppu auto --meta
```

- `--key white`：白底抠墨（半透明边缘的 RGB 压成墨色，消白毛）
- `--rotate -42.9`：斜图转正到 +X（弹道必须）
- `--trim --pad 0.06`：裁透明边 + 留 6% 余量
- `--ppu auto`：PPU = 图宽 → 世界宽正好 1 格
- `--meta`：直接写好导入设置（Sprite / MipMap / Trilinear / Uncompressed / Full Rect）

---

## 8. 待补清单（勾一个做一个）

- [ ] P0-1 宣纸纹理
- [ ] P0-2 墨路笔触
- [ ] P0-3 命中墨点（3 帧）
- [ ] P1-1 弹道：矛 / 水 / 冰 / 法 / 炮 / 烬 / 镜 / 雷（8 张）
- [ ] P1-2 塔基
- [ ] P1-3 敌人形状（兽/虫/鬼/器）
- [ ] P1-4 UI 纸卡边 + 印章
- [ ] P2-1 四章远景
- [ ] P2-2 Boss 立绘 ×4
- [ ] P2-3 泼墨转场（8 帧）
- [ ] P2-4 图标三档
