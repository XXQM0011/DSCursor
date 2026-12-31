<div align="center">
  <img src="docs/icon.png" width="90" height="90" alt="大肥鱼头像">
  <h1>DScursor</h1>
  <p>一只住在 Windows 桌面上的 DeepSeek 大肥鱼。她会追着光标跑，抱着铁盆等饭，也会在你打字时拨小算盘。</p>
  <p>
    <a href="https://github.com/XXQM0011/DSCursor/releases/latest/download/DScursor-Windows.zip"><strong>下载 Windows 免安装版</strong></a> ·
    <a href="https://github.com/XXQM0011/DSCursor/releases/latest">发行说明</a> ·
    <a href="docs/settings.png">设置面板</a> ·
    <a href="guide.txt">使用手册</a>
  </p>
  <img src="docs/chase.gif" width="540" alt="大肥鱼跟着光标在海边慢走、转身、小跑，追上后挥手">
  <p><sub>Windows 10 / 11　·　.NET Framework 4.8　·　无需管理员权限　·　离线运行</sub></p>
</div>

> **[v2.1.0](https://github.com/XXQM0011/DSCursor/releases/tag/v2.1.0) · 大肥鱼换上了三视图里的蓝裙子。** 打开「动作预览」看看她怎样[回头](docs/turn.gif)、[转圈](docs/spin.gif)，或在跟随模式下快速连点四五次，看她[喷出一小股水花](docs/whale-spray.png)。本版共 28 个动作，配色统一为原画蓝色。

## 第一次见面

1. 下载 **[DScursor-Windows.zip](https://github.com/XXQM0011/DSCursor/releases/latest/download/DScursor-Windows.zip)**，解压到任意文件夹。若有其他光标替换程序在运行，先从托盘退出它们。
2. 双击 **DScursor.exe**。初次启动会打开设置。试试右上角的「动作预览」，或在海景里点右键，直接挑选 28 个动作中的一个。
3. 按 **Esc** 收起设置，把鼠标移到桌面空白处，试着拖一碗白米饭给她。海景只出现在预览中，桌面上的角色和道具都能点击穿透。

单击托盘里的蓝发头像打开设置，双击暂停或继续，右键可切换模式或退出。找不到头像时，再次双击程序也能打开设置。

## 让她跟着你，或者自己去玩

在设置的海景下方或托盘菜单里打开 **活动模式**。

| 模式 | 她会做什么 | 鼠标指针 |
| --- | --- | --- |
| **跟随光标** | 跟着鼠标慢走、小跑、转身，追上后挥挥手。 | 红点或系统指针 |
| **定点停留** | 选一个位置让她坐下。左键确认，右键或 Esc 取消。再点一次可换位置。 | 系统指针 |
| **自由活动** | 自己散步、折返、小跑，累了坐下休息。多屏时可以先定点选屏，再切换到自由活动。 | 系统指针 |

定点和自由活动时会停止鼠标监听。回到跟随模式后，程序会恢复你上次选择的红点设置。只想让她暂时消失，可以点「暂停陪伴」。

<p align="center">
  <img src="docs/settings.png" width="410" alt="DScursor 设置面板，含三种活动模式、三档大小和六种道具">
</p>

## 和大肥鱼互动

角色使用三视图中的原画蓝色，支持小、中、大三档。道具有白米饭、空铁盆、鲑鱼饭团、鲸鱼抱枕、算力币和手电筒。

| 跟随时试试 | 她的反应 |
| --- | --- |
| 左键单击、按住拖动、松开 | 使用、追逐或接住抛出的道具 |
| 右键 / Shift + 右键 | 比心眨眼 / 抱臂鼓脸 |
| 中键 / 滚动滚轮 / 快速连点三次 | 顶铁盆 / 翻跟头 / 抱尾巴 |
| 移近脑袋并稍作停留 | 捂脸偷笑，尾巴开心地拍打 |
| 连点四五次，再多点几次 | 先像鲸鱼一样喷出水花，再举白旗求饶。停手后从铁盆后面偷看 |
| 悬停在链接或按钮上 / 移进输入框 | 好奇探头 / 拿起小铅笔记笔记 |
| 持续打字 | 坐到稍远的地方点头，递咖啡，拨小算盘 |
| 系统忙碌 / 识别到错误对话框 | 转圈等待 / 掉眼泪、举叉牌、摊手 |

**放着不动也有戏。** 约 3 秒后她会坐下玩道具，15 秒左右张望，接着会托腮思考、提裙鞠躬。30 秒打盹吐泡泡，45 秒趴在鲸鱼抱枕上睡觉。再动鼠标就能叫醒她。

![28 个动作预览，包括比心、鼓脸、转身、偷看、打盹和惊醒](docs/reactions.png)

[转身慢放](docs/turn.gif) · [转身分解](docs/turn.png) · [转圈慢放](docs/spin.gif) · [转圈分解](docs/spin.png) · [鲸鱼喷水](docs/whale-spray.png)

[袖子和坐姿](docs/fixes.png) · [互动动图](docs/preview.gif) · [姿势一览](docs/poses.png) · [60 帧追逐视频](docs/chase.mp4) · [自由活动视频](docs/roaming.mp4)

## 常见问题

<details>
<summary><strong>怎样保留系统指针？退出后怎样恢复？</strong></summary>

在跟随模式中关闭「红点光标」，她仍会跟随和互动。启用红点只会暂时替换当前 Windows 会话中的常用指针，拖动道具时红点会隐藏。暂停、关闭红点或退出会重新载入系统指针方案。

启用红点时会启动一个同名守护进程，主程序意外退出后会尝试恢复指针。如果没有恢复，双击同目录的 `RestoreCursor.cmd`，也可以在 Windows 鼠标属性中重新应用指针方案。

</details>

<details>
<summary><strong>怎样降低资源占用？</strong></summary>

普通模式不限制渲染帧率。开启「省电模式」后，目标为每秒 60 帧。悬停在托盘头像上可以看到实际渲染帧率，具体表现取决于机器负载。暂时不用时可双击头像暂停。

</details>

<details>
<summary><strong>程序会读取我的输入吗？为什么有的按钮没有反应？</strong></summary>

程序在本地根据系统最近一次输入的时间变化估算打字节奏，仅在右键按下瞬间判断 Shift 状态。它不记录按键、输入内容或鼠标轨迹，不读取错误对话框文字，也不需要联网。

互动依据标准光标、Windows 辅助功能提供的控件类型和标准错误框图标。部分游戏、自绘控件、网页提示或应用内部报错可能识别不到。

</details>

<details>
<summary><strong>配置保存在哪里？怎样从上一版升级？</strong></summary>

退出上一版，启动 DScursor。首次运行会沿用上一版的活动模式、定点位置、红点偏好、大小、道具和省电设置，保留旧配置。旧版的配色字段会被忽略，之后的修改只写入 `%LOCALAPPDATA%\DScursor\settings.txt`。程序不会自动配置开机启动。当前发行版未做代码签名。

</details>

## 从源码构建

在装有 .NET Framework 4.8 的 Windows 桌面环境下，从项目根目录运行下列命令。构建使用系统的 C# 编译器，生成的程序可以独立运行。

~~~powershell
powershell.exe -NoProfile -File .\build.ps1 -Package
~~~

| 参数 | 结果 |
| --- | --- |
| 无参数 | 编译 `DScursor.exe`，生成图标和动作图 |
| `-Test` | 额外检查实际渲染的整段转身、跟随轨迹、自由活动、三种模式切换、设置迁移和模拟指针恢复 |
| `-Package` | 测试通过后，在 `dist/` 生成 Windows 免安装包和源码包 |

三视图嵌入 EXE，由 C# 和 GDI+ 分层绘制。转身时，视线、头、身体和鲸尾依次跟进。脸颊、刘海、眼睛和发饰随朝向逐帧更新，转到背面时长发盖住肩膀。忙碌结束时角色会减速转完当前一圈，拖动时会沿较短的方向回正。

测试用 7 种帧率回放 26 组交互，逐半度检查整圈画面，另外检查左右转身时的脸颊、头顶和背面遮挡。隔离桌面测试覆盖选位、取消、切换模式和帧率，模拟接口验证红点的启用与恢复。演示中的转身和转圈均为半速回放。

[源码](src) · [测试](tests) · [动画绘制与演示生成](docs/animation.md) · [问题反馈](https://github.com/XXQM0011/DSCursor/issues)

重新生成演示时，`tests/Demo.ps1` 需要 Python 和 Pillow，`tests/Chase.ps1` 需要带 libx264 的 FFmpeg。演示使用程序自带的绘制代码，缩短了部分等待时间。

## 致谢

灵感来自社区里的 DeepSeek 大肥鱼表情包。走跑、转向与起身的节奏参考了 [SpaceX-Vision/CatCursor](https://github.com/SpaceX-Vision/CatCursor)。这是非官方桌宠项目，与 DeepSeek 官方无隶属关系。
