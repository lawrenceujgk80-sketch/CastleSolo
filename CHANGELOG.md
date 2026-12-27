# CastleSolo v0.8.0 Beta

## 免责声明

CastleSolo 是非官方测试插件，仅供个人离线单人冒险。修改物品或清怪可能导致进度丢失、存档损坏或游戏崩溃。请先独立备份，使用单独进度测试。联机前请退出游戏并移走插件。 **[阅读完整免责声明](https://github.com/lawrenceujgk80-sketch/CastleSolo/blob/main/DISCLAIMER.md)**

**[下载含免责声明的 r1 插件包](https://github.com/lawrenceujgk80-sketch/CastleSolo/releases/download/v0.8.0-beta/CastleSolo_v0.8.0-beta-r1.zip)** · [校验文件](https://github.com/lawrenceujgk80-sketch/CastleSolo/releases/download/v0.8.0-beta/SHA256SUMS-r1.txt)

《失落城堡 2》Windows x64 单人冒险插件，适配 Steam 构建 27646781。r1 仅补充免责声明与文档，插件和还原助手与原公开测试包完全相同，已安装的用户无需重装。原包及其校验文件保留供核对。

## 本版功能

- 图鉴新增主动道具、全部消耗品、药水和食物。按名称或编号搜索，确认后可在战斗房间掉落 1、3 或 5 件。
- 战场控制提供连续闪避和技能快速充能，保留动作限制与魔法消耗。
- 可冻结当前波次的敌人，或二次确认后清理当前怪物。清怪可能影响首领和进度，不能用 F8 撤销。
- 实时统计支持悬浮显示近 5 秒 DPS、累计伤害和角色属性。
- 单人营地可按流派预览整套灵魂石，按形状换组、勾选后确认追加。中途停止会保留已经生成的部分。

## 发布前修订

- 「全部消耗品」包含药水，避免只有药水时列表为空。两个页签共用药水收藏，详情优先读取效果说明。
- F9 增加松键补判，避免漏掉按下事件时无法展开。长按、重复事件和改键已有模拟测试。暂停时若仍无响应，请点击小窗右上角「展开」。
- 保留分类图标和首次营地识别等待时间。未启用游戏原生物品贴图。

## 测试与限制

发布构建通过 253 项离线检查，覆盖 35 个界面和 1,011 处按钮边界。此前测试构建完成单人营地与正常退出检查。修订后的快捷键和消耗品分类尚未实机复测，战斗效果、实际物品生成和写入后的持久性也未实测。

## 安装

下载 **CastleSolo_v0.8.0-beta-r1.zip**。需要 BepInEx Unity IL2CPP x64。完全退出游戏后，将包内两个文件夹合并到游戏根目录。进入单人营地按 **F10**，首次识别约需 4 秒。

[安装与使用教程](https://github.com/lawrenceujgk80-sketch/CastleSolo/blob/main/docs/GUIDE.md) · [问题反馈](https://github.com/lawrenceujgk80-sketch/CastleSolo/issues)
