# 大肥鱼的转身与转圈动画

## 查看动作

打开 DScursor 设置面板右上角的「动作预览」，选择「转身回望」「忙碌转圈」或「鲸鱼喷水」。下方两个动图以半速播放，方便观察头发、衣袖和尾巴的变化。

- [转身慢放](turn.gif) 和 [12 帧分解](turn.png) 展示左右转身。视线先移动，头、肩膀和鲸尾随后跟进。
- [转圈慢放](spin.gif) 和 [12 帧分解](spin.png) 展示一整圈。系统忙碌时会逐渐加速，稳定后每秒一圈。正常结束会转完当前一圈，拖动打断时会沿较短的方向回正。
- [鲸鱼喷水](whale-spray.png) 沿用连续点击触发方式。[袖子和坐姿](fixes.png) 展示袖口、手指和并膝坐姿。

## 绘制和测试

程序把[角色三视图](../model/whale.png)嵌入 EXE。脸颊、眼睛、刘海和嘴共享朝向，程序根据相邻角度的轮廓计算中间帧，再按前后关系绘制发箍、蝴蝶结、鲸尾、裙摆和鞋子。例如，角色转向侧面时，脸颊逐渐挡住远侧的眼睛，裙子也会挡住远侧的袖子。

- `tests/TurnPortraitTest.cs` 左右各采样 73 个朝向，检查头顶是否有透明孔洞、脸颊是否断开、正背面是否跳变以及背面是否残留五官。
- `tests/RotationTest.cs` 按半度采样完整转圈，检查起步、收势、行走切入转圈和首尾衔接的画面差异。
- `tests/MotionTest.cs` 从 15 到 480 帧每秒回放 26 组交互，包含忙碌结束与三个角度下的拖动中断。
- `tests/Art.cs` 对 28 个动作各检查 33 个采样画面。程序还包含袖子、坐姿、喷水、轨迹、自由活动、指针和隔离桌面测试。数值检查用于发现回归，画面可用上方慢放和分解图复核。

## 生成演示和发行包

在项目根目录执行以下命令。第一行需要 Python 和 Pillow，第二行需要带 libx264 的 FFmpeg。只需构建、测试和打包时可直接执行第三行，生成的程序和两个压缩包会放在 `dist/` 下。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File ./tests/Demo.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File ./tests/Chase.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File ./build.ps1 -Package
```
