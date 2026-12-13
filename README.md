# 轻白板 / LightBoard

[![Release](https://img.shields.io/github/v/release/KaiHuaDou/DrawingNotepad)](https://github.com/KaiHuaDou/DrawingNotepad/releases/latest)
[![Build](https://img.shields.io/github/actions/workflow/status/KaiHuaDou/DrawingNotepad/build.yml?branch=master&label=Build)](https://github.com/KaiHuaDou/DrawingNotepad/actions/workflows/build.yml)
[![License](https://img.shields.io/github/license/KaiHuaDou/DrawingNotepad)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-11.0-512BD4)](https://dotnet.microsoft.com/download/dotnet/11.0)
[![Platform](https://img.shields.io/badge/Windows-7%20SP1%2B-0078D6)](#系统要求)

基于 .NET 11 和 WPF 的全屏白板，用于课堂书写与课件批注。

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
  - 3840x2160@30 -> 29fps 约 66ms 延迟（受显卡填充速率限制）
  - 2560x1440@30 -> 30fps 约 34ms 延迟
  - 1920x1080@60 -> 60fps 约 20ms 延迟
  - 程序延迟在显卡填充速率和垂直同步造成的延迟前基本可以忽略

## 功能

### 书写

- 画笔 8 种颜色、5 档粗细，另有黄色荧光笔、激光笔、直线与圆
- 橡皮按面积擦除；四指或五指并拢按下即掌擦，设备上报触点尺寸时手掌压屏直接按接触面积擦除
- 选择后可移动、缩放、旋转、翻转、克隆或粘贴；选区工具条可把选区旋转 90°、镜像翻转，也可改选中笔画的颜色与粗细；空白处拖动默认套索圈选，可在设置中改为对角线矩形框选
- 撤销与重做，默认 200 步，可在设置中调整
- 橡皮、荧光笔、选择可在设置中设为用完指定次数操作后自动回到画笔，橡皮圈上可显示剩余次数
- 多人同时书写：触点间距超过阈值的多指各自成笔
- 激光笔：单指播放半透明红色轨迹，每个采样点在设定时间后从头部逐个消失；两指及以上平移或缩放，手掌压屏不擦除；轨迹不进入墨迹集合，不保存、不导出、不参与撤销与重做
- 支持手写笔：按设备压力改变粗细、反转笔擦除、笔杆按钮临时擦除、悬停显示笔尖；与触摸、鼠标按优先级仲裁
- 画布四边自动扩展
- 边缘热区内有墨迹时，该侧出现箭头按钮，点击平移画布直到热区无墨迹

### 页面与文档

- 多页白板：上一页 / 下一页，末页再点新建；点击页码展开页面列表与缩略图，列表滚到当前页
- 缩略图漫游：选中页的缩略图标出主画布的可见范围，拖动该框平移画布；视口覆盖整张缩略图时不显示框
- 每页独立保留缩放、偏移与撤销历史
- 页面背景支持 PowerPoint、Word、PDF、XPS 与图片
- 背景按来源记录，打开文件时重新加载；源文件缺失时保留引用
- 文件菜单可把当前页设为图片背景或清除背景
- 可将文档、图片、`.lbf` 的页面或 `.isf` 墨迹附加到当前板

### 文件

- `.lbf`：保存墨迹与每页的背景引用
- `.isf`：Windows 墨迹文件，可打开或附加
- 按设置的间隔把整块板备份到程序目录的 `recover`，默认每分钟；文件菜单的「打开最后备份」打开最近一份
- 关闭时若有未保存内容，可选择快速保存或另选路径
- 单实例运行，重复启动时交由已运行的窗口处理

### 导出

- 文件菜单的「导出」打开导出窗口，选择格式、25% / 50% / 100% 缩放、目录与名称；名称可选当前时间或手动填写，不写扩展名
- PNG：每页一张，按页码命名，放进以名称命名的文件夹
- PDF：整板导出为单个文件，文件名取名称，底色与图片导出相同
- SVG：每页一张，按页码命名，放进以名称命名的文件夹，墨迹为矢量路径，页背景以 PNG 内嵌
- 导出过程显示进度与当前页码，窗口底部显示总页数
- 导出窗口记住上次的格式、缩放与路径，设置窗口的「导出」分区可修改

### 计时

- 菜单的「计时」打开计时窗口，窗口置顶
- 倒计时与正计时两种模式，运行中可暂停；暂停时数字与进度环一同变暗，重置回到本轮开始时的时长
- 倒计时归零后数字保持红色并变暗，空格不启动；正计时到 99:59:59 停止
- 倒计时的时长在钟面上拖动环带调整，1 分钟一档，也可用上下键增减 1 分钟、左右键增减 5 分钟
- 空格开始或暂停，`R` 重置，`F` 切换全屏，`Esc` 退出全屏

### 抽选

- 菜单的「抽选」打开抽选窗口，窗口置顶
- 连续模式：设定最大值与抽选范围，抽一个或按数量抽多个
- 集合模式：导入多个逗号或换行分隔的文本文件作为数据集，从选中数据集的全部元素中抽选
- 集合模式可开启不重复抽取：抽中的项退出候选，全部选项列在结果旁，抽中的变灰，可一键重置记录
- 模式、范围、数量、数据集与已抽记录保存在程序目录的 `lottery.json`，下次打开自动恢复
- 结果区显示最近一次结果；切换模式、改动范围或改动数据集时清空

### 视频展台

- 菜单的「视频展台」：摄像头画面成为当前页的背景，与其他图片背景一样随画布缩放平移，直接在视频上书写批注，全部画布工具可用
- 展台工具栏用下拉框选择设备与分辨率（列表含帧率），拖动亮度滑块调整画面；设备列表在展开时刷新，亮度不可用时滑块禁用
- 视频背景同一时刻只有一页；「拍照」把当前帧冻结为该页的静态背景并新增一页接续视频；该页已有背景时照片另开一页追加到最后，原页背景保留
- 取消勾选或按展台工具栏的关闭按钮退出；旋转、镜像、冻结画面，多台设备在下拉框中切换
- 视频背景不写入 `.lbf`（拍照生成的静态背景与其他图片背景一致，随文件保存）
- 构建加 `-p:WithOpenCv=false` 时不含此功能

### 批注

- 屏幕批注：菜单勾选后隐藏白板，在主窗口所在的显示器上铺开批注栏，批注不进入板
- 屏幕批注的墨迹在关闭批注栏后保留，再次勾选接着写；退出程序时另存到程序目录的 `screen` 文件夹
- 放映批注：菜单项默认开启，PowerPoint 开始放映时批注栏铺在放映窗口上并保持置顶，放映窗口重新抢回最前也盖不住批注栏
- 放映批注按幻灯片分页保存，存到程序目录的 `annotations` 文件夹；演示文稿改动后从空白页开始
- 屏幕批注按 `Esc` 或批注栏的退出按钮关闭，白板回到前台；放映批注的 `Esc` 结束放映
- 放映批注的翻页按钮在左下角与右下角各一栏，收起批注栏时仍显示；批注栏拿到焦点时，空格、回车、`PageDown`、右 / 下方向键翻到下一页，`PageUp`、退格、左 / 上方向键翻到上一页
- 批注栏工具条与主窗口中栏同款，固定用浅色配色，含选择与选区工具条
- 拖动手柄改变批注栏位置，单击手柄把整栏收成一个按钮；展开后为粗细、直线、圆、粘贴
- 穿透开关让鼠标与笔落到下层窗口，工具控件的勾选清空；打开批注栏时先处于穿透，点任一工具回到批注

### 界面

- 左工具栏：关闭、最小化、文件菜单、背景、切换窗口
- 文件菜单：新建、打开、打开最后备份、附加、设为背景、清除背景、保存、导出
- 主工具栏：展开与收起、选择、颜色、荧光笔、激光笔、橡皮、撤销、重做、清屏；展开后为粗细、直线、圆、粘贴
- 选区工具条：复制、剪切、删除、克隆、顺时针 / 逆时针旋转 90°、水平 / 垂直翻转；展开后为选中笔画的颜色与粗细
- 右工具栏：收起工具栏、菜单、上一页、页码、下一页
- 工具栏、批注栏与选区工具条的按钮为图标在上、文字在下，设置窗口的「工具栏」分区可关闭文字
- 底色：背景弹窗里选网格、纯白、纯黑，随 `.lbf` 保存；打开或附加文档转纯白，新建转网格；纯白底色下主工具栏换浅色配色
- 菜单：关于、设置、帮助、计时、抽选、屏幕批注、放映批注、视频展台与调试
- 帮助浮层：菜单勾选后压暗画布，按工具栏排列标注各按钮，画布中央列出手势；打开时展开主工具栏，关闭时还原
- 设为背景与清除背景只作用当前页；铺多页用「附加」
- 右上角显示时间

### 手势

| 触点数 | 作用 |
| --- | --- |
| 单指 | 书写；选择工具下移动、缩放、旋转选区 |
| 双指 | 平移与缩放 |
| 三指 | 平移 |
| 四指 | 平移；橡皮触点数量设为四指时改为掌擦 |
| 五指及以上 | 掌擦 |
| 多指分开 | 各自成笔（擦除工具与激光笔除外） |

- 激光笔单指播放半透明红色轨迹，双指及以上平移或缩放，手掌压屏不擦除；轨迹按设置中的消失时间从起点逐个退去。
- 手势与多指书写按触点间距区分：间距不超过阈值时按画布手势处理，超过时各自成笔。
- 多指书写须先有一指起笔，可在设置中关闭该限制。
- 选区存在时，选区内两指为移动、缩放与旋转，三指及以上为平移。
- 双指缩放中抬起一指转入平移，本次手势内不恢复缩放，需全部抬起重新开始。
- 设备上报触点尺寸时，单个手掌压屏即掌擦，橡皮圈按接触面积放大，与手指数无关。

### 设置

- 设置窗口按手势、书写、激光笔、手写笔、边缘滚动提示、橡皮、撤销、工具回退、工具栏、切换目标、自动备份与导出分区，左侧切换分区，右侧编辑
- 设置保存在程序目录的 `settings.json`，只记录有修改的项，其余照默认值，升级后按新的默认值生效
- 「笔画按曲线拟合」「切换目标进程」与「按钮显示文字」在设置窗口关闭后生效，其余项重启程序后生效

## 鼠标与键盘

- 左键：书写、擦除、选择，放置克隆或粘贴的副本
- 滚轮：滚动画布；`Ctrl` + 滚轮：缩放；`Alt` + 滚轮：横向滚动
- `Ctrl+Z` / `Ctrl+Y`（或 `Ctrl+Shift+Z`）：撤销 / 重做
- `Ctrl+A`：全选墨迹并切到选择模式；`Ctrl+D`：复制选中笔画并把副本设为选区
- 方向键：微调选区 1 DIP，加 `Shift` 为 10 DIP
- `Delete`：删除选中墨迹；`Ctrl+C` / `Ctrl+X` / `Ctrl+V`：复制 / 剪切 / 粘贴
- `Ctrl` + `=`（或小键盘 `+`）/ `Ctrl` + `-`（或小键盘 `-`）/ `Ctrl+0`（或小键盘 `0`）：放大 / 缩小 / 实际大小
- `Esc`：有选区时先清空选区，再取消当前手势与盖章

## 下载

从 [Releases](https://github.com/KaiHuaDou/DrawingNotepad/releases/latest) 下载：

- `LightBoard-x64-<版本>.zip`：免安装（框架依赖），需要 .NET 11 桌面运行时
- `LightBoard-x64-runtime-<版本>.zip`：免安装（自包含）
- `LightBoard-x64-cv-<版本>.zip`、`LightBoard-x64-cv-runtime-<版本>.zip`：同上，含 OpenCV（带视频展台）
- `LightBoard-arm64-<版本>.zip`、`LightBoard-arm64-runtime-<版本>.zip`：Windows Arm64，其余同上
- `LightBoard-arm64-cv-<版本>.zip`、`LightBoard-arm64-cv-runtime-<版本>.zip`：Windows Arm64，含 OpenCV
- `LightBoard-x64-installer-<版本>.exe`：安装包（框架依赖），需要 .NET 11 桌面运行时
- `LightBoard-x64-installer-runtime-<版本>.exe`：安装包（自包含）
- `LightBoard-x64-installer-cv-<版本>.exe`、`LightBoard-x64-installer-cv-runtime-<版本>.exe`：同上，含 OpenCV（带视频展台）
- `LightBoard-arm64-installer-<版本>.exe`、`LightBoard-arm64-installer-runtime-<版本>.exe`：Windows Arm64 安装包
- `LightBoard-arm64-installer-cv-<版本>.exe`、`LightBoard-arm64-installer-cv-runtime-<版本>.exe`：同上，含 OpenCV

免安装包解压后运行 `LightBoard.exe`。

## 系统要求

- Windows 7 SP1 或更新版本
    - 已测试：Windows 7 SP1 上可安装 .NET 11.0 Desktop Runtime 并运行本程序
    - 安装包（`LightBoard-*-installer*.exe`）需要 Windows 10 或更新版本
- Windows 11 Arm（Arm64 变体）
    - 安装包（`LightBoard-arm64-installer*.exe`）需要 Windows 11 Arm
    - 免安装包需要 Arm64 版 .NET 11 桌面运行时，Windows 10 Arm 未测试
- .NET 11.0 Desktop Runtime（x64 或 Arm64）或更新版本
    - 使用 `runtime` 版本可免安装运行时
- Microsoft Office（打开 Office 文档、放映批注时需要）
    - 需要已激活版本，部分绿色版本需确认 COM 组件已注册
    - Office 2010 及更新版本
    - Office 2007 需安装插件 [Microsoft Save as PDF or XPS](https://legacyupdate.net/download-center/download/7/2007-microsoft-office-add-in-microsoft-save-as-pdf-or-xps)

## 构建

- IDE：Visual Studio Community 2026 或更新版本
  - 工作负载 「C# 桌面开发」
- .NET **11.0** SDK 或更新版本（`LangVersion` 为 `preview`）

```bash
dotnet publish LightBoard -p:PublishProfile=FolderProfile -c Release    # 框架依赖
dotnet publish LightBoard -p:PublishProfile=SelfContained -c Release    # 自包含
dotnet test
```

产物在 `LightBoard/bin/publish-cv-x64/`（框架依赖）与 `LightBoard/bin/publish-cv-runtime-x64/`（自包含）。加 `-p:WithOpenCv=false` 构建不含 OpenCV 的变体，两者分别为 `LightBoard/bin/publish-x64/` 与 `LightBoard/bin/publish-runtime-x64/`。

Arm64 使用 `FolderProfileArm64` 与 `SelfContainedArm64`，产物在 `LightBoard/bin/publish-cv-arm64/` 与 `LightBoard/bin/publish-cv-runtime-arm64/`，不含 OpenCV 的变体为 `publish-arm64/` 与 `publish-runtime-arm64/`。

测试使用 xunit.v3 与 Microsoft Testing Platform。

## 项目结构

- `LightBoard/`：主程序。`InkCanvasNext/` 为画布控件，`Canvas/` 为页面与板模型，`Document/` 为文档渲染与背景，`Camera/` 为视频展台，`Annotation/` 为屏幕批注与放映批注，`Export/` 为导出，`Lottery/` 为抽选，`Settings/` 为设置模型与窗口，`External/` 为 Win32 与 COM 调用
- `LightBoard.Tests/`：测试
- `LightBoard.Installer/`：Inno Setup 打包脚本
- `docs/`：设计文档

## `InkCanvasNext`

`LightBoard/InkCanvasNext/` 是可复用的 WPF 控件

复制该文件夹到目标项目，启用 WPF，并引用 NuGet 包 `DependencyPropertyGenerator`。

文档见 [docs/InkCanvasNext.md](docs/InkCanvasNext.md)。

## 更新日志

见 [CHANGELOG.md](./CHANGELOG.md)

## LLM 声明

- 除以下内容，其余均由人类编写或逐行审核、重构、调整并确认
    - 所有单元测试
    - 部分文档段落
    - 部分注释

## 许可证

本项目以 [Apache-2.0 License](http://www.apache.org/licenses/) 提供。
