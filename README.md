# StickyNote

StickyNote 是一个运行在 Windows 桌面上的待办便利贴，构建后的程序名为 `ScreeTool.exe`。半透明面板贴在桌面上，可以透出壁纸，默认锁定在主屏右上角。被其他窗口挡住时，按 `Win + D` 回到桌面即可查看。

## 功能与操作

| 功能 | 怎么用 |
| --- | --- |
| 添加待办 | 输入内容，按 `Enter` 或点击「添加」。 |
| 完成与恢复 | 点条目左侧方框，完成项会打勾、变暗并留在原位。再点一次可恢复为未完成。选中条目后也可以按 `Space` 切换。 |
| 删除待办 | 先勾选完成，再点击右侧的 `×` 删除该条记录。取消勾选后，`×` 会恢复为不可用。 |
| 浏览列表 | 右上角显示未完成数量。长待办会自动换行，可用滚轮或拖动细滑块查看整个列表。 |
| 配色 | 点「桌面待办」标题旁的小调色盘，选择文字和勾选、删除符号的颜色。 |
| 移动和调整尺寸 | 点右上角的锁图标解锁。拖标题栏可移动，拖边缘或四角可调整宽高。再次锁定会固定位置和尺寸。 |
| 退出 | 右键点击面板标题，选择「退出桌面待办」。 |

## 从源码运行

项目已在 Windows 11 上验证，当前目标框架为 `net8.0-windows`。以下构建步骤使用 .NET 8 SDK。运行别人提供的构建产物时，安装对应架构的 .NET 8 Desktop Runtime 即可。

.NET 8 已结束官方支持，所需的安装包仍可从微软下载。 [.NET 8 下载页](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)

有仓库访问权限后，在 PowerShell 运行以下命令。已经下载源码的读者可以在项目根目录从 `dotnet publish` 开始。

```powershell
git clone https://github.com/wander-teenger/StickyNote.git
Set-Location StickyNote
dotnet publish .\src\ScreeTool.csproj -c Release -o .\app
Start-Process .\app\ScreeTool.exe
```

构建完成后，也可以直接双击 `app\ScreeTool.exe` 打开面板。重复启动时，同一数据目录只会保留一个面板。重新构建前，请先退出正在运行的面板。

## 桌面快捷方式与登录自启

1. 在资源管理器中为 `app\ScreeTool.exe` 创建快捷方式。将快捷方式放到桌面，即可双击启动。
2. 如果希望登录 Windows 后自动打开，按 `Win + R`，输入 `shell:startup` 并回车，再把快捷方式复制到打开的文件夹。
3. 需要停用登录自启时，删除启动文件夹中的这份快捷方式即可。

## 本地数据与备份

待办和面板设置保存在 `app/` 同级的 `data/` 目录。重开程序会恢复待办、面板位置和尺寸、锁定状态及配色。

| 文件 | 保存内容 |
| --- | --- |
| `data/todos.json` | 待办文字及每项的完成状态 |
| `data/layout.json` | 面板位置、尺寸、锁定状态及配色 |

备份或迁移时，先退出面板，再复制整个 `data/` 目录。恢复时将备份放回项目下的 `data/`。如果文件暂时被其他程序占用，工具会自动重试保存。持续占用时，面板会提示保存失败，输入内容会保留，解除占用后可以重试。

`data/`、构建产物 `app/` 和常见的本地凭据文件已加入 [`.gitignore`](.gitignore)。

## 许可证

许可条款见 [LICENSE](LICENSE)。
