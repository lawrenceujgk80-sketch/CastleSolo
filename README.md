# 失落城堡 2 · CastleSolo

Windows x64 单人冒险辅助面板。可在营地预览装备、宝藏和灵魂石搭配，在单人战斗中使用补给与实时统计。按 **F10** 开关面板。

## 免责声明

CastleSolo 是非官方测试插件，仅供个人离线单人冒险。修改物品或清怪可能导致进度丢失、存档损坏或游戏崩溃。请先独立备份，使用单独进度测试。联机前请退出游戏并移走插件。 **[阅读完整免责声明](DISCLAIMER.md)**

**[下载 v0.8.0 Beta 插件包（r1）](https://github.com/lawrenceujgk80-sketch/CastleSolo/releases/download/v0.8.0-beta/CastleSolo_v0.8.0-beta-r1.zip)** · [安装与使用](docs/GUIDE.md) · [更新说明](CHANGELOG.md) · [发布页](https://github.com/lawrenceujgk80-sketch/CastleSolo/releases/tag/v0.8.0-beta)

> r1 只补充免责声明与文档，插件和还原助手未变。已安装原公开测试版的用户无需重装。插件包不含游戏、存档或 BepInEx。

| 整套灵魂石 | 道具补给 |
| --- | --- |
| ![按形状换组并勾选灵魂石](docs/gems.png) | ![全部消耗品与药水筛选](docs/supplies.png) |
| **战场控制** | **实时统计** |
| ![战场控制与清怪确认入口](docs/battle.png) | ![伤害记录与角色属性](docs/stats.png) |

图片由模拟数据离线绘制。下载插件包后可打开 `CastleSolo/preview.html` 浏览 35 个界面。

## 快速开始

1. 对应 Steam Windows 版 1.1.0.4_8，构建 27646781。先按[教程](docs/GUIDE.md)安装 BepInEx Unity IL2CPP x64 并启动一次游戏。
2. 完全退出游戏。下载上方插件包，解压后把 `BepInEx` 与 `CastleSolo` 两个文件夹合并到 `LostCastle2.exe` 所在目录。
3. 进入单人存档的营地，按 **F10**，首次识别约需 4 秒。先查看「流派 → 整套灵魂石」预览。只有确认加入背包后才会生成。

| 默认键 | 功能 |
| --- | --- |
| F10 | 显示或隐藏面板，隐藏后持续效果仍然有效 |
| F9 | 展开或收起迷你面板，也可直接点击「展开」或「迷你」 |
| F8 | 停止增强和自动补给，取消待确认操作 |
| F6 / F7 | 在单人战斗中恢复生命 / 魔法 |

## 已验证的范围

发布构建通过 253 项离线检查和 1,011 处按钮边界检查。此前的 0.8.0 测试构建完成了单人营地读档、界面切换、灵魂石换组与正常退出检查。新增的 F9 处理、消耗品分类与说明读取仅在模拟环境验证。实战效果、批量生成和保存结果仍需测试。

如果遇到问题，请在 [Issues](https://github.com/lawrenceujgk80-sketch/CastleSolo/issues) 说明游戏版本、场景、操作步骤和现象。可附上去除个人信息后的相关错误行，请勿上传整个存档或完整系统日志。

## 编译与离线测试

在 Windows x64 上使用 .NET Framework 4.x 的 C# 编译器与 Python 3.10 或更高版本。编译需要自己安装的游戏与 BepInEx 生成的 `BepInEx/interop`、`BepInEx/core` 和 `dotnet`。把下面的游戏路径改成本机位置。

```powershell
.\build.ps1 -LoaderRoot 'D:\SteamLibrary\steamapps\common\Lost Castle 2'
python -X utf8 test.py
python -X utf8 package.py
```

单独运行 `test.py` 只需 Windows 编译器和 Python，使用临时模拟存档，建议先关闭游戏。插件输出到 `out`，界面预览图输出到 `test-out`，发布文件输出到 `dist`。GitHub 的 Source code 压缩包是源码，直接安装请下载上方插件包。
