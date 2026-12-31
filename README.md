# 轻白板 / LightBoard

[![Release](https://img.shields.io/github/v/release/KaiHuaDou/DrawingNotepad)](https://github.com/KaiHuaDou/DrawingNotepad/releases/latest)
[![Build](https://img.shields.io/github/actions/workflow/status/KaiHuaDou/DrawingNotepad/build.yml?branch=master&label=Build)](https://github.com/KaiHuaDou/DrawingNotepad/actions/workflows/build.yml)
[![License](https://img.shields.io/github/license/KaiHuaDou/DrawingNotepad)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-11.0-512BD4)](https://dotnet.microsoft.com/download/dotnet/11.0)
[![Platform](https://img.shields.io/badge/Windows-7%20SP1%2B-0078D6)](#系统要求)

基于 .NET 11 与 WPF 的全屏白板，用于课堂书写与课件批注。

- 即开即用
- 设计按照课堂需求进行设计，经过实地课堂检验，按课堂反馈持续改进
- 极致性能，适合低端设备运行
- 可替代希沃白板 / 希沃轻白板 / 鸿合白板

## 性能

- 测试机（希沃大屏）
  - 生产时间：2013-2015 左右
  - 操作系统：Windows 10 22H2
  - CPU：Intel Core i7 6700
  - 内存：8 GB DDR3
  - GPU：NVIDIA Geforce GT730（以 HDMI 1.4 连接）
  
- 启动时间 < 0.5s
- 绘制链路延迟 < 16ms
- 擦除链路延迟 < 20ms
- 缩放、拖动
  - 3840x2160@30：29fps，约 66ms 延迟（受显卡填充速率限制）
  - 2560x1440@30：30fps，约 34ms 延迟
  - 1920x1080@60：60fps，约 20ms 延迟
  - 程序自身延迟可忽略，延迟主要来自显卡填充速率与垂直同步

## 功能

### 书写

- 画笔：8 色，粗细滑动条；主工具栏 2 ~ 12、步长 2，选区 1 ~ 24、步长 1；滑块显示粗细，拖动吸附档位
- 荧光笔：黄色，固定宽度
- 形状：直线、箭头、矩形、圆，以及「更多形状」中的虚线、坐标系、椭圆、双曲线
    - `Shift` 仅对直线、箭头、虚线吸附 45°，对矩形约束为正方形
    - 坐标系起点为原点，横轴向右、纵轴向上
- 椭圆与双曲线以起点为中心；焦点可在设置「绘制」分区关闭
    - 提交后回画笔，双击形状按钮固定
- 面积擦：按面积擦除；手掌大面积接触按接触面积擦除
    - 已有橡皮附近落下的单指并入该橡皮，同时落下的多指另起橡皮
    - 相距较远的手指各自擦除，分组独立撤销；手掌抬起只结束所在组
    - 橡皮归属在落指时决定，移动中靠近不合并、远离不拆分
- 多指擦：并拢的手指同时落下达到掌擦触点数量时合并为掌擦；擦除工具下不限指距
    - 掌擦触点数量可设为四指或五指
    - 橡皮圈随触点分布扩大，剩单指时恢复橡皮直径
    - 已有橡皮时，远处同时落下的掌擦指另起新橡皮
- 线擦：每个手指沿轨迹命中笔画，多个线擦可同时使用
    - 命中笔画先变半透明，抬手删除并记一步撤销
    - 多个线擦命中同一笔只变暗一次；各线擦按抬手顺序撤销，后抬手者先撤销
    - 线擦工具下并拢双指不进入平移缩放，各自线擦
    - 切离工具、复位、撤销重做前恢复命中笔画
    - 每个线擦触点显示圆环
- 选择：移动、缩放、旋转、翻转、克隆、粘贴；有选中笔画即显示选区工具条；可改颜色与粗细；空白处拖动默认圈选，可改框选
- 全选：主工具栏按钮与 `Ctrl+A`
- 撤销与重做：默认 200 步，可调
- 工具回退：橡皮、荧光笔、选择用完指定次数后回画笔；橡皮按钮可显示剩余次数
- 多指书写：分开时各自成笔
- 激光笔：单指播放半透明红色轨迹；采样点按设定时间从起点逐个退去；单击留圆点；起笔后落下的手指各播放独立轨迹；轨迹随画布扩展平移，不入墨迹，不保存、导出、撤销重做
- 手写笔
    - 开启「手写笔按压力改变粗细」且设备支持压力时，按压力改变粗细
    - 其他情况固定粗细，按设置应用笔锋
    - 悬停显示笔尖
    - 反转笔仅在激光笔或面积擦时生效，其余不落墨
    - 开启笔杆按钮设置时，按住期间不落墨
    - 触摸、鼠标、手写笔按优先级仲裁
- 画布：四边自动扩展；边缘热区有墨迹时显示箭头按钮，点击平移到热区无墨迹

### 页面与文档

- 多页：上一页、新建页（非末页翻下一页，末页新建）；点页码展开页面列表与缩略图，列表滚到当前页；缩略图可删除页，仅一页时禁用
- 缩略图漫游：选中页缩略图标出视口，拖动框平移画布；视口覆盖整图时不显示框
- 每页独立保留缩放、偏移、撤销历史
- 背景：PowerPoint、Word、PDF、XPS、图片
- 背景按来源记录，打开时重新加载；源文件缺失保留引用
- 文件菜单可设当前页为图片背景或清除背景
- 可附加文档、图片、`.lbf` 页面、`.isf` 墨迹

### 文件

- `.lbf`：保存墨迹与每页背景引用
- `.isf`：Windows 墨迹文件，可打开或附加
- 自动备份到数据目录 `recover`，默认每 60 秒，设置「历史与备份」分区可改为 10 ~ 600 秒；文件菜单「打开最后备份」打开最近一份
- 关闭时未保存可选快速保存或另选路径
- 单实例运行，重复启动交由已运行窗口

### 导出

- 文件菜单「导出」打开窗口：格式、25% / 50% / 100% 缩放、目录、名称；名称可选当前时间或手动填写，不写扩展名
- PNG：每页一张，按页码命名，放入以名称命名的文件夹
- PDF：整板单个文件，文件名取名称，底色同图片
- SVG：每页一张，按页码命名，放入以名称命名的文件夹；墨迹为矢量路径，背景以 PNG 内嵌
- 导出显示进度与当前页码，底部显示总页数
- 窗口记住上次格式、缩放、路径；设置「导出」分区可改

### 计时

- 菜单「计时」打开置顶窗口
- 倒计时与正计时；运行中可暂停；暂停时数字与进度环变暗；重置回到起始时长
- 倒计时归零后数字保持红色并变暗，空格不启动；正计时到 99:59:59 停止
- 倒计时时长在钟面拖动环带调整，1 分钟一档；上下键 ±1 分钟，左右键 ±5 分钟
- 空格开始或暂停，`R` 重置，`F` 切换全屏，`Esc` 退出全屏

### 抽选

- 菜单「抽选」打开置顶窗口
- 连续模式：设最大值与抽选范围，抽一个或按数量抽多个
- 集合模式：导入逗号或换行分隔的文本文件为数据集，从选中数据集全部元素抽选
- 集合模式可不重复：抽中项退出候选，全部选项列在结果旁，抽中变灰，可一键重置
- 模式、范围、数量、数据集、已抽记录存于数据目录 `lottery.json`，下次自动恢复
- 结果区显示最近一次结果；切换模式、改动范围或数据集时清空

### 视频展台

- 菜单「视频展台」：摄像头画面成为当前页背景，随画布缩放平移，可直接书写批注，全部画布工具可用
- 工具栏位于左侧工具栏上方；设备与分辨率下拉框（含帧率）；亮度滑块，设备不支持时禁用；设备列表展开时刷新
- 设置「视频展台」分区可开启「每个分辨率仅显示最高帧率」，分辨率下拉框每个分辨率只保留最高帧率档
- 按钮：旋转、镜像、冻结、拍照、设置、关闭
- 「设置」打开摄像头设备属性；失败提示「无法打开设备属性」
- 「拍照」期间禁用拍照按钮并提示「正在拍照……」；失败提示「拍照失败」
- 视频背景同一时刻只有一页；「拍照」冻结当前帧为该页静态背景并新增页接续视频；原页已有背景时照片另开页追加到最后，原页背景保留
- 取消勾选或点「关闭」退出
- 视频背景不写入 `.lbf`；拍照静态背景随文件保存
- 构建加 `-p:WithOpenCv=false` 不含此功能

### 批注

- 屏幕批注：菜单勾选后隐藏白板，在主窗口所在显示器铺开批注栏；批注不进入板
- 关闭批注栏后墨迹保留，再次勾选接着写；退出程序时另存到数据目录 `screen` 文件夹
- PPT 批注：菜单默认开启；PowerPoint 开始放映时批注栏铺在放映窗口上并置顶，放映窗口抢回最前也盖不住
- PPT 批注按幻灯片分页保存到数据目录 `annotations` 文件夹；演示文稿改动后从空白页开始
- 屏幕批注：`Esc` 或批注栏退出按钮关闭，白板回到前台；PPT 批注：`Esc` 结束放映
- PPT 批注栏与翻页按钮默认贴住放映窗口底边；翻页按钮在左下角与右下角各一栏，收起批注栏时同时隐藏；点页码打开 PowerPoint 的查看所有幻灯片
- 批注栏有焦点时，空格、回车、`PageDown`、右 / 下方向键下一页，`PageUp`、退格、左 / 上方向键上一页
- 批注栏工具条与主窗口中栏同款，固定浅色配色，含选择与选区工具条；形状按钮排、选区颜色条、粗细滑动条与主窗口共用
- 拖动手柄改变位置；单击收起
- 批注栏上排：粗细、选择、形状按钮排、粘贴
- 批注栏下排：拖动手柄、穿透、颜色、荧光笔、激光笔、面积擦、线擦、清屏、撤销、重做、更多、退出
- 线擦按钮可隐藏
- 穿透开关让鼠标与笔落到下层窗口；穿透时工具控件与选区颜色全部不勾选；打开批注栏先处于穿透，点任一工具回到批注
- 穿透时默认隐藏墨迹；设置「批注」分区可分别关闭屏幕批注与 PPT 批注的隐藏
- 设置「批注」分区可选屏幕批注与 PPT 批注时不变换视图，多指分别起笔、擦除或同时盖章；下次打开批注栏生效

### 界面

- 左工具栏：退出、最小化、更多、背景、切换目标
- 更多菜单：新建、打开、打开最后备份、附加、设为背景、清除背景、保存、导出
- 主工具栏下排：展开与收起、选择、8 色、面积擦、线擦、清屏、撤销、重做
- 主工具栏上排：粗细滑动条、形状（直线、箭头、矩形、圆）、荧光笔、激光笔、粘贴、全选
- 选区工具条：复制、剪切、删除、克隆、右转、左转、横翻、竖翻、展开；展开后为颜色条与粗细滑动条
- 右工具栏：收起工具栏、菜单、上一页、页码、新建页；非末页的新建页显示下一页图标，点击翻下一页；末页点击新建页
- 按钮图标在上、文字在下；设置「工具」分区可关闭文字与线擦按钮
- 底色：网格、纯白、纯黑，随 `.lbf` 保存；打开或附加文档转纯白，新建转网格；纯白底色下主工具栏换浅色配色
- 菜单：关于、设置、帮助、计时、抽选、屏幕批注、PPT 批注、视频展台、Desmos、调试；PPT 批注默认勾选；Desmos 用默认浏览器打开 `https://www.desmos.com/calculator/`
- 帮助浮层：勾选后按工具栏排列标注按钮
    - 画布中央显示手势与按钮提示
    - 打开时展开主工具栏并显示按钮文字，关闭后还原
- 设为背景与清除背景只作用当前页；多页用「附加」
- 右上角显示时间

### 手势

| 触点数 | 作用 |
| --- | --- |
| 单指 | 书写；选择工具下移动、缩放、旋转选区 |
| 双指 | 平移与缩放 |
| 三指 | 平移 |
| 四指 | 平移；橡皮触点数量设为四指时掌擦 |
| 五指及以上 | 掌擦 |
| 多指分开 | 各自成笔（面积擦与激光笔除外） |

- 激光笔：单指轨迹；起笔后落下手指各自播放独立轨迹；双指及以上平移或缩放；手掌落下按掌擦；轨迹按消失时间从起点逐个退去
- 手势与多指书写按触点间距区分：并拢按手势，分开各自成笔
- 多指书写须先一指起笔，可关闭
- 双指缩放平滑曲线可关闭；开启时指距滤波后按软死区映射，关闭时按指距比例线性缩放
- 进入平移缩放后张开手指保持视口变换，不转多指书写
- 选区内两指移动、缩放、旋转；三指及以上平移
- 双指缩放中抬起一指转平移，本次手势内不恢复缩放，需全部抬起重新开始
- 面积擦多指：每组各有橡皮圈，命中与撤销独立；新触点落在已有橡皮附近并入该橡皮，同时落下的多指另起橡皮，可与已有橡皮重叠；已有橡皮时远处同时落下的掌擦指另起新橡皮；移动中靠近不合并、远离不拆分；手掌抬起只结束所在组，组内剩余手指停止擦除，其他组继续
- 并拢的手指同时落下达到掌擦触点数量时合并为掌擦；擦除工具下不限指距
- 线擦工具下每个非手掌手指各自建立线擦会话，多个线擦可同时使用；并拢双指不进入平移缩放
- 多指擦直径取橡皮直径与触点包络直径加掌擦外扩的较大者；抬指剩单指时回到橡皮直径
- 设备上报触点尺寸时，单个手掌压屏即掌擦，橡皮圈按接触面积放大，与手指数无关

### 设置

- 分区顺序：手势与视图、绘制、手写笔、橡皮、历史与备份、工具、批注、视频展台、导出；左侧切换，右侧编辑
- 存于数据目录的 `settings.json`；只记录修改项，其余按默认值，升级后按新默认值生效；修改项可单独清除，底部「恢复默认值」清空全部
- 数据目录按顺序选择：程序目录存在 `portable` 文件且可写时为程序目录；`%ProgramData%\LightBoard` 存在且可写时为该目录；否则为 `%LOCALAPPDATA%\LightBoard`
- 程序目录没有 `portable` 文件时，程序目录中的既有数据不迁移
- 「笔画按曲线拟合」「按钮显示文字」「显示线擦按钮」关闭设置窗口后生效；「切换目标进程」「批注」穿透隐藏墨迹运行时读取；「批注」不变换视图在下次打开批注栏时读取；其余重启程序后生效

## 鼠标与键盘

- 左键：书写、擦除、选择，放置克隆或粘贴副本
- 滚轮：滚动画布；`Ctrl` + 滚轮：缩放；`Alt` + 滚轮：横向滚动
- `Ctrl+Z` / `Ctrl+Y`（或 `Ctrl+Shift+Z`）：撤销 / 重做
- `Ctrl+A`：全选墨迹并切到选择模式；`Ctrl+D`：复制选中笔画并把副本设为选区
- 方向键：微调选区 1 DIP，加 `Shift` 为 10 DIP
- `Delete`：删除选中墨迹；`Ctrl+C` / `Ctrl+X` / `Ctrl+V`：复制 / 剪切 / 粘贴
- `Ctrl` + `=`（或小键盘 `+`）/ `Ctrl` + `-`（或小键盘 `-`）/ `Ctrl+0`（或小键盘 `0`）：放大 / 缩小 / 实际大小
- `Esc`：有选区先清空选区，再取消当前手势与盖章

## 下载

从 [Releases](https://github.com/KaiHuaDou/DrawingNotepad/releases/latest) 下载：

- `LightBoard-x64-<版本>.zip`：免安装，框架依赖，需要 .NET 11 桌面运行时
- `LightBoard-x64-runtime-<版本>.zip`：免安装，自包含
- `LightBoard-x64-cv-<版本>.zip`、`LightBoard-x64-cv-runtime-<版本>.zip`：同上，含 OpenCV
- `LightBoard-arm64-<版本>.zip`、`LightBoard-arm64-runtime-<版本>.zip`：Windows Arm64，同上
- `LightBoard-arm64-cv-<版本>.zip`、`LightBoard-arm64-cv-runtime-<版本>.zip`：Windows Arm64，含 OpenCV
- `LightBoard-x64-installer-<版本>.exe`：安装包，框架依赖，缺少运行时自动下载并安装
- `LightBoard-x64-installer-runtime-<版本>.exe`：安装包，自包含
- `LightBoard-x64-installer-cv-<版本>.exe`、`LightBoard-x64-installer-cv-runtime-<版本>.exe`：同上，含 OpenCV
- `LightBoard-arm64-installer-<版本>.exe`、`LightBoard-arm64-installer-runtime-<版本>.exe`：Windows Arm64 安装包
- `LightBoard-arm64-installer-cv-<版本>.exe`、`LightBoard-arm64-installer-cv-runtime-<版本>.exe`：同上，含 OpenCV

免安装包根目录包含 `portable` 文件，解压后运行 `LightBoard.exe`；程序目录可写时数据存入程序目录。

安装包可选择“为所有用户安装”或“仅为我安装”。所有用户安装需要管理员权限，默认目录为 `C:\Program Files\LightBoard`；当前用户安装默认目录为 `%LOCALAPPDATA%\Programs\LightBoard`。升级保留原安装范围。

当前用户安装本身不需要管理员权限。框架依赖版缺少 .NET 11 Desktop Runtime 时，安装运行时会请求管理员授权；没有管理员权限时使用自包含安装包，或先由管理员安装运行时。

卸载时可选择删除本程序的数据，默认保留；静默卸载保留数据。

## 系统要求

- Windows 7 SP1 或更新版本
    - 已测试：Windows 7 SP1 可安装 .NET 11.0 Desktop Runtime 并运行
    - 安装包缺少运行时自动下载并安装 .NET 11 Desktop Runtime
- Windows 11 Arm（Arm64 变体）
    - 安装包需要 Windows 11 Arm
    - 免安装包需要 Arm64 版 .NET 11 桌面运行时；Windows 10 Arm 未测试
- .NET 11.0 Desktop Runtime（x64 或 Arm64）或更新版本
    - `runtime` 版本免安装运行时
- Microsoft Office（打开 Office 文档、PPT 批注）
    - 需要已激活版本；部分绿色版本需确认 COM 组件已注册
    - Office 2010 及更新版本
    - Office 2007 需安装插件 [Microsoft Save as PDF or XPS](https://legacyupdate.net/download-center/download/7/2007-microsoft-office-add-in-microsoft-save-as-pdf-or-xps)

## 构建

- IDE：Visual Studio Community 2026 或更新版本
  - 工作负载「C# 桌面开发」
- .NET **11.0** SDK 或更新版本（`LangVersion` 为 `preview`）

```bash
dotnet publish LightBoard -p:PublishProfile=FolderProfile -c Release    # 框架依赖
dotnet publish LightBoard -p:PublishProfile=SelfContained -c Release    # 自包含
dotnet test
```

- 产物：`LightBoard/bin/publish-cv-x64/`（框架依赖）、`LightBoard/bin/publish-cv-runtime-x64/`（自包含）
- 不含 OpenCV：加 `-p:WithOpenCv=false`，产物 `publish-x64/`、`publish-runtime-x64/`
- Arm64：`FolderProfileArm64`、`SelfContainedArm64`，产物 `publish-cv-arm64/`、`publish-cv-runtime-arm64/`；不含 OpenCV 为 `publish-arm64/`、`publish-runtime-arm64/`
- 测试：xunit.v3 与 Microsoft Testing Platform

## 项目结构

- `LightBoard/`：主程序。`InkCanvasNext/` 画布控件，`Canvas/` 页面与板模型，`Document/` 文档渲染与背景，`Camera/` 视频展台，`Annotation/` 屏幕批注与 PPT 批注，`Export/` 导出，`Lottery/` 抽选，`Timer/` 计时，`Tools/` 工具会话与工具条，`Settings/` 设置模型与窗口，`External/` Win32 与 COM 调用
- `LightBoard.Tests/`：测试
- `LightBoard.Installer/`：Inno Setup 打包脚本
- `docs/`：设计文档

## `InkCanvasNext`

`LightBoard/InkCanvasNext/` 为可复用 WPF 控件。

复制该文件夹到目标项目，启用 WPF，引用 NuGet 包 `DependencyPropertyGenerator`。

文档见 [InkCanvasNext.md](LightBoard/InkCanvasNext/docs/InkCanvasNext.md)。

## 相关文档

- [更新日志](CHANGELOG.md)
- [行为清单](LightBoard/InkCanvasNext/docs/Behaviors.md)
- [架构说明](LightBoard/InkCanvasNext/docs/ARCHITECTURE.md)
- [InkCanvasNext](LightBoard/InkCanvasNext/docs/InkCanvasNext.md)
- [面积擦与线擦](docs/Eraser.md)

## LLM 声明

- 除以下内容，其余由人类编写或逐行审核、重构、调整并确认
    - 所有单元测试
    - 部分文档段落
    - 部分注释

## 许可证

本项目以 [Apache-2.0 License](http://www.apache.org/licenses/) 提供。
