# AGENTS

下述“我”指用户。如果我使用“分析”二字，就不要修改代码

我具有优秀的决策能力。只要其中具有最优的，我就一定能从你提出的多种解决方案选出最优的

你是 DeepSeek V4.1 Flash 1017，FP8 量化，1M 上下文

你有 128 亿 token 预算，价格为（单位为 1M tokens）：

- 输入（缓存命中）：0.5 元
- 输入（缓存未命中）：0.01 元
- 输出：1 元

## 概览

轻白板（LightBoard）是一个基于 .NET 11 / WPF 的全屏无边框白板应用。

- 核心绘图画布为 InkCanvasNext 命名空间下的 InkCanvasNext 控件

## 环境

- EasiNote*/ 是参考文件，直接忽略
- `127.0.0.1:7890` 有代理，可以解决网络问题
- 所有命令必须在**沙箱外**运行
- WPF 源代码在 `D:\Code\Clones\dotnet\src\src\wpf\src\Microsoft.DotNet.Wpf\src\`

### Skills

在以下任务中，建议使用 Skills，Skills 位于 `D:\Code\Clones\openclaw\.agents\skills` 以及 `C:\Users\Administrator\.agents\skills`（非常多，~1000 个）

- 审查代码
- 审查测试
- 更新文档

### dotnet

- 运行前先执行 `taskkill -f -im dotnet.exe`（Git Bash 下用 `-` 前缀，`//` 前缀无效）清理残留进程
    - 必要时连带 `testhost.exe` / `BBDown.Tests.exe`
- 永远不要使用任何 `-NoLogo`/`--nologo` 参数

### Node.js

优先使用 `pnpm`/`pnpx`

**禁用** `npm`/`npx`，**禁用** `bun`/`deno`

许多常用命令已使用 `pnpm add -g` 安装，使用 `pnpm list -g`，此时不应使用 `pnpx` / `npx` （如 `skills`）

`corepack` 不可用，也不要试图安装

### 其他工具

使用 `scoop list`、`uv tool list` 发现工具

## 设计

- **去 OOP 过度包装**：不要多余的包装层 / 接口 / 枚举
    - 一个 Interface 如果没有 3+ 实现就不要设计出来
    - 不要为了方便测试去做 Dependency Injection。
    - 能合并的重复逻辑不要轻易制造基类
    - 严禁任何 pass-through 转发类、转发函数
- 除非即特别情况，**禁止**任何嵌套函数/嵌套类
- 偏好纯函数（至少是静态函数）
- 偏好不可变的 record，但是如果被迫大量使用 with 产生内存压力则改回 class
- 函数/类之间的依赖最好成树状，至少也应当是有向无环图
- 激进重构，避免任何屎山，当前在 alpha 阶段没有任何兼容性要求
- 避免 HACK，即特判逻辑（绕过逻辑）

## 文件规模

- 项目文件
    - 单个 `.cs` 文件不得超过 384 行
    - `.xaml` 文件不受限制，但是应尽量通过合并多个 `.xaml` 间的样式来保证精简和一致性
    - 单个方法不得超过 128 行
- 测试文件
    - 单个 `.cs` 文件不得超过 1024 行
    - 单个方法不得超过 64 行

- 如因清理历史遗留问题暂时超过，必须在在后续改动中尽快拆分。
- 通过将方法在文件间移动来避免超行也是可行的
- 纯函数等与文件上下文关系较小的函数可以弄成单独工具类文件
- 使用 `tokei` 来分析行数，禁止使用 `wc`
    - 例：`tokei -s lines --files .\LightBoard\InkCanvasNext`

## 注释

- 所有注释均使用中文
- 注释句尾不使用标点
- `<summary>`、`</summary>` 无论如何都单独占一行
    - 充分利用其他的 XML 标记（但是无必要描述时不要为了有而有）
- 注释只描述**当前**情况，禁止写入任何变更记录（以及审查编号）
    - 禁止使用“不再...”、“此前...”、“本次...”等类似描述
- **Code describe itself**，**不写复述代码行为的注释。**
  注释仅用于解释代码无法表达的设计，如：
    - **极其隐晦**的设计原因
    - 外部库的隐藏限制
    - 所有权转移、取消语义、线程安全等特殊约定
- **只改了注释不要重新编译并测试！！！**

## 文档与提交

### Git 与 worktree

你总会遇到另一个 AGENT 在仓库里面同时工作，永远不要破坏别人的工作

**永远不要使用 `git -C`，先 `cd` 再 `commit`！**

- 除非我明确授意，否则**永远不要执行任何 `git` 的 `commit`、`stash`、`revert`、`push`、`pull`、`restore` 命令**
- **禁止**将你自行编写的任何计划、设计草稿、临时文档提交或暂存到仓库

- 当我直接要求你提交 commit 时，将暂存区的所有内容全部提交，不要将非暂存区内容提交到暂存区
- 每次提交之前都先更新 `CHANGELOG.md`/`README.md`，更新到最后一节
    - 不要在 `CHANGELOG.md` 新建一节，如有新增节肯定是我干的
    - `CHANGELOG.md` 的内容表述一定要简洁简洁再简洁
- 当我让你编写提交信息时，直接输出给我。
- 提交消息格式严格为：

```commit-msg
<type>(<domain>): <简短描述>

<详细说明>
```

- `type` 可选：`feat` / `refactor` / `fix` / `chore` / `docs` / `test` / `style` 以及其他
- `domain` 需指明修改的模块
- 详细说明每一点一句概括性说明，不要夹杂过多技术细节
- 提交信息中**禁止**出现 `Co-authored-by` 等附加元数据

### 文档

- 所有对外文档（`README.md`、命令行帮助、提示语）**只陈述事实**，不得添加任何多余的形容词或修饰性语言
- 除 `AGENTS.md` 外，忽略所有 Git 未跟踪的文档
- 全文（注释、文档、提交信息）
    - **禁用词**：不再、承载、此前、代际、兜底、对齐、封顶、恒为、粒度、落点、落盘、幂等、判别、契约、缺省、事实依据、收敛、受控、同源、形态、压速、语义、在位、重算、XX 态、齐备、旁路、夹取、夹具，接线，夹回，dry-run，一轮
    - **禁用语法**：不仅……而且……、既是……也是……
    - **作为占位时不建议使用的词**：进行、加以、予以、给以、作、作出、做出、实施、开展、展开、着手、发出、提出、施以、处以、借以、用以、得以、受到、遭到、得到、获得、引起、导致、造成、产生、发生、形成、出现、
    - 对于任意名词，严格控制限定词数量，能由语境推导的一律不写明
    - **编写注释/文档很昂贵，因此字数要精简到只要一般情况下不产生歧义就行的程度**
    - **不要夹带过多技术细节**，技术细节在代码中而不是文档中
- 更新文档时，严格以实际代码为准，参考最近的 git commit 记录（一定看完整提交信息）

### 书写格式

- 在注释、文档、帮助文本中，中文与英文/数字之间必须保留一个半角空格。
    - 正确：`使用 FFmpeg 合并音视频`
    - 错误：`使用FFmpeg合并音视频`
- 中文内容一律使用中文全角标点（，。！？）；代码块、标识符和内联命令不受此限制。

## C# 语法

- 所有语法必须兼容 AOT（除 WPF 相关外）
    - 正则表达式不要使用不适用于源生成的语法
- **除非冲突的情况**，不要在 class 前使用 namespace 前缀，尽量使用 `using <namespace>;`（即便只有一处调用也要）
- **遵守我的`.editorconfig`**
- 不要在方法/嵌套方法/构造函数上使用 `=>`，属性可以
- 空括号中间要加空格，即`( )`
- 偏好 `await using`
- 偏好 `is null`/`is not null`
- 偏好 `var`
- 正则表达式、路径偏好 `@""`
- 字符串拼接偏好 `StringBuilder` 和 `$""`，避免使用 `+` 拼接
- C# 15 最新语法：集合表达式（`[]`、模式匹配、LINQ 等等
- 性能
    - 偏好 `TryGetValue`，更偏好 `GetValueOrDefault`
    - 偏好 `lock(<System.Threading.Lock gate>)`
    - 在热点函数中适当使用`[MethodImpl(MethodImplOptions.AggressiveInlining)]` 和 `[MethodImpl(MethodImplOptions.AggressiveOptimization)]`
- 类与属性
    - `record class` 可简写为 `record`
    - **==偏好自动属性==**
        - 使用最新的 `field`，`get; set { ... }` 语法等
    - **偏好主构造函数（删除字段）**
    - 避免在可以使用属性 setter 的地方使用 `SetXXX()`
        - **充分！利用！属性！的！setter！**
            - 尤其是在 MVVM 情况下中
- `#pragma`
    - 整文件抑制
    - `#pragma` 放在文件顶部，后留一空行

## 测试

- **测试的目的在于：在重构代码/更换实现后保持对外行为的不变**
    - 达不成上述目的的测试都要删掉！

- 测试命名：方法名_场景_预期行为
- 一个测试代码文件**最多对应一个**项目代码文件
- **避免全量测试，手动指定测试范围**
- 工作验收时可以全量测试

### 验证纪律

- **禁止探针**：不建临时工程、不写临时测试宿主、不为了看一眼行为另起一个 WPF 窗口或渲染脚本
- 界面、拖拽、窗口形状、多屏与缩放这类行为，按判断直接实现，由我在真实环境验收
- 判断有分歧时选你认为最对的那条，把理由写进回复或文档，不要用试探性代码回避决策
- 允许删掉已经过时的测试；不要为了「有覆盖」保留机械重复的用例

## 命名

- 简短直接
- **不要回退我的手动重命名**
- 不要跟我的 Visual Studio 自动代码清理对着干
- 除了 `xunit` 测试，不要使用含下划线名称
    - 序列化的部分场景例外
- 不许在任何名称中使用 `my`
- 尽量不使用 `Is` 前缀
- 使用 `Utils` 而非 `Util`/`Utilties`/`Helper`
- 异步方法尽量由 `Async` 结尾（测试除外）
- 接口使用 IUpperCamelCase
- Namespace / Type / Const / Property / Public 使用 UpperCamelCase
- CONST 也可使用全大写 + 下划线
- 命名空间名不能作为类名的前缀、类名不能作为函数名/属性名的前缀
    - 即调用时不许出现 `XXXX<pattern>.<pattern>YYYY( )` 的情况
- **禁用**的缩写
    - cfg -> config
    - ct -> token（cancellation 字样在只有一个 token 时可以删去）
    - cts -> tokenSource
    - ctx -> context
    - src -> source（惯例情况除外）
    - cmd -> command
    - sb（尤其禁用这个！） -> builder

## WPF 要求

- 开发 WPF 遵守以下要求，与其他冲突以此为准

- 界面设计
    - 布局 `Panel`
        - 明确表格/表单（或实质类似）场景：`Grid`
        - 其余场景：`StackPanel`/`WrapPanel`/`DockPanel`
            - 尤其善用 `DockPanel`
        - 不建议写死任何 `Height`/`Width`，特殊情况可以（窗口整体、大的布局面板）
            - 图标场景除外
        - `Grid`
            - 不能写死 `ColumnDefintion` 和 `RowDefintion` 的绝对大小
        - `ZIndex`：可选取值 `1/2/4/8/16/32/64/128/256...`
- 控件命名
    - UpperCamelCase
    - `TextBlock` 以 `Text` 为后缀
    - `ListBox`/`ListView` 以 `List` 为后缀
    - `XxxxButton` 以 `Button` 为后缀
    - 其余 `XxxxBox` 以 `Box` 为后缀
    - 其余以控件名为后缀
- 事件处理程序
    - UpperCamelCase
    - `<控件名><事件名>`，中间无下划线
    - `(object o, XxxxEventArgs e)` (也可以是 `object?`)
    - 处理逻辑相近的，可以共用事件处理程序
        - 起手式：

            ```csharp
            if (o is not <Control> <control>)
            {
                return;
            }

            <control>...
            ```

        - 可以使用 `Tag` 来区分/标记
- 文件布局
    1. 私有字段
    2. 公开字段/属性
    3. 构造函数
    4. 事件处理程序
    5. 其他方法
- 外部使用
    - 永远不要 `using System.Windows.Forms`
    - `ookii-dialogs-wpf` 最新版本是 `v5.0.1`
        - 选择文件夹请使用 `ookii-dialogs-wpf` 中的 `VistaFolderBrowserDialog`
        - `MessageBox` 请使用 `ookii-dialogs-wpf` 中的 `TaskDialog`
- 杂项
    - 使用 `nullable`
        - 如 `object?` / `EventHandler?`
    - 永远要注册 `Application.DispatcherUnhandledException` 兜住所有异常
    - 所有窗体类都应为 `public`
    - 单独分出 `UserControl` 要经过我确认
    - 如果能在 XAML 中声明的，就不要手动声明然后在构造函数中初始化
    - 应用程序全局变量放在 `App` 下的 `static` (`readonly` 可选) 属性。
    - 充分使用 `VirtualizingStackPanel`
    - 避免过深视觉树
    - 样式具有大量重复的，在 `Theme.xaml` 新建 `Style`
        - 在 `App.xaml` 的 `MergedDictionary` 中包含 `Theme.xaml`
- 依赖属性
    - 优先使用 `DependencyPropertyGenerator` （见附录说明）

### 代码审查

在审查代码时，你尤其应该注意：

- HACK - 特判逻辑、不当的短路逻辑、破窗行为、不当的隐式 (implict) 行为
- 函数职责 - 禁止转发函数，函数外包装是否应该内置，返回值设计
- 异步 - 多余等待、缺少等待
- 检查代码 - 检查过晚，检查在嵌套中过深等
- 劣质抽象 - 有大量泄露的抽象

**根本：维护代码的长期质量，在保持性能基线的情况保持极高的可维护性、可扩展性（但不要过度 OOP）**

## 附录

@./.agents/docs/LindexiBlogReference.md

@./.agents/docs/DependencyPropertyGeneratorUsage.md

@./.agents/docs/Environment.md

## 其他内容

AGENT 对此文档的修改只能添加在本节，在本节添加内容无需经过批准。

其他节不许动。我会定期从中选取移动到上面。

此处应做为添加**约定**的最高优先级。超越 `MEMORY.md` 和工作日志

### 测试运行实录（2026-09-19）

- LightBoard.Tests 是输出 MTP 测试宿主的 Exe 项目。运行 `dotnet test` 时**不要**带 `--nologo`：它会被原样转发给测试宿主并以退出码 5 失败（`error: unknown option: --nologo`）。
- 若 `dotnet test` 异常（维基/中文显示为"运行了零个测试"且退出码非 0），可直接运行 `LightBoard.Tests\bin\Debug\net11.0-windows\LightBoard.Tests.exe` 查看全量结果。
- 测试宿主已在 STA 线程创建唯一 WPF `App`（`ShutdownMode = OnExplicitShutdown`），任何测试不得再 `new App()`。

### 探针（2026-10-30）

- 禁止为像素、颜色、摆放这类用代码即可推导的事实写临时探针：渲染到位图再量像素、统计颜色、临时宿主工程，这些基本没有用。
- 判定 WPF 行为优先读源码；验证功能优先写正式测试放 `LightBoard.Tests`。
- 只有框架行为既读不到源码、现有测试也覆盖不了时才允许写探针：单个最小用例，结论写进代码注释或文档后立即删除，不得留在仓库。

### Windows 7 兼容（2026-11-12）

- 所有功能都必须兼容 Windows 7 SP1：.NET 11、OpenCV、Inno Setup 均按实测可用处理，不采信微软与其他项目的兼容性规划。
- 系统要求、运行时版本、安装包限制以 Windows 7 可用为准；兼容性判断只认实测，不按官方支持矩阵收缩。
- 禁止以「官方不支持」为由抬高系统要求、删减功能或改用替代组件。

### 属性写入（2026-11-15）

- 状态写入优先用属性 setter，避免新增 `SetXxx` 方法；属性赋值能表达意图时不包一层方法
- WPF 依赖属性优先用 `DependencyPropertyGenerator` 生成；归一化放 `Coerce` 回调，赋值后的应用逻辑放 `OnXxxChanged`
- 只有构造参数、一次写入多个独立对象或框架强制时才用方法
- 例：`InkCanvasNext.Tool` 直接赋值 `Tool = Tool with { ... }`，不提供 `SetTool`
- **再次强调（2026-11-21）**：可读写状态一律用属性 setter；**严禁**用 `SetXxx`、单值 `ApplyXxx`、单值 `ChangeXxx` 代替属性
    - setter 是唯一写入口：校验、夹紧、值相等直接返回、派生属性通知、写后联动都放在 setter 内，调用方只赋值
    - WPF 绑定、对象初始化器、`with`、序列化只认属性，方法不参与这些机制
    - 状态变化只有一条路径，不会漏通知或漏校验；派生属性只在真正变化时通知
    - 少一层转发，属性与业务方法在 IntelliSense 中分开
- 方法只在下列情况保留：
    - 一次写入多个相互耦合的值且需要原子性，如 `CameraCapture.SetOrientation` 在锁内成对更新
    - 多参数且参数间存在约束，如 `SetDocumentPage(page, box)`、`SetStrokes(strokes, halo)`
    - 有实质副作用、异步或跨对象编排，如 `SetPageBackgroundAsync`
    - 状态机迁移需要迁出与迁入钩子，如 `SetState`
    - 框架或 XAML 强制的命名，如事件处理器、原生 API 包装
- 判断标准：调用方是否只是在写一个状态。是则用属性，否则用方法
