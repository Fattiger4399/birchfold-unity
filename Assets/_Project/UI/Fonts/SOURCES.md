# 桦坡村 UI 字体

源文件来自 Google Fonts 的 ofl 目录。四份 OFL 1.1 许可及原作者声明与字体同目录保存。静态 TTF 由 fontTools 4.69.1 的 varLib.instancer 从完整可变 TTF 实例化，更新字重名称并保留原始字符集。Inter 的 opsz 固定为源文件默认值。

| 家族 | 上游 | 字重 | 用途 |
| --- | --- | --- | --- |
| Noto Serif SC | [完整 TTF](https://github.com/google/fonts/blob/main/ofl/notoserifsc/NotoSerifSC%5Bwght%5D.ttf) | Regular 400、SemiBold 600 | 中文标题 |
| Noto Sans SC | [完整 TTF](https://github.com/google/fonts/blob/main/ofl/notosanssc/NotoSansSC%5Bwght%5D.ttf) | Regular 400、Medium 500 | 中文正文 |
| EB Garamond | [完整 TTF](https://github.com/google/fonts/blob/main/ofl/ebgaramond/EBGaramond%5Bwght%5D.ttf) | Regular 400、SemiBold 600 | 英文标题 |
| Inter | [完整 TTF](https://github.com/google/fonts/blob/main/ofl/inter/Inter%5Bopsz,wght%5D.ttf) | Regular 400、Medium 500 | 英文正文、数值 |

`Coverage.json` 记录每个静态 TTF 的 SHA-256、字重、最佳 cmap 大小和缺字列表。取所列 UTF-8 源文件内全部可打印字符的并集，逐字检查两款 Noto 的所有字重。西文字体检查其中的 ASCII 与拉丁字符。TextCore 的西文资产各自回退到对应的 Noto 家族。

在 Unity 6000.0.84f1 的 Edit Mode 运行 `Sin/UI/Build Vellum Assets` 可补建动态 SDFAA 字体、刷新图标索引并配置贴图导入。运行 `Sin/UI/Capture Arcane Vellum` 可用工程根目录的 `VerificationRenders/02_bg3_tactical_village.png` 和预览快照抓取两档分辨率。日月盘、舆图、宝石、装备及辅助图案取自本项目 `Prototypes/vellum` 的矢量图形。战场棋子和轨迹仅用于编辑器验收。
