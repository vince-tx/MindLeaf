<p align="center"><img src="src/MindLeaf/MindLeaf.png" width="88" alt=""></p>
<h1 align="center">MindLeaf</h1>
<p align="center">Windows 原生思维导图 · WinUI 3 · 本地保存 · MIT 开源</p>

**[下载安装包（Windows x64）](https://github.com/vince-tx/MindLeaf/releases/latest/download/MindLeaf-Setup-x64.msi)**　·　[免安装 ZIP](https://github.com/vince-tx/MindLeaf/releases/latest/download/MindLeaf-Portable-x64.zip)　·　[版本记录与校验值](https://github.com/vince-tx/MindLeaf/releases)

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/dark.png">
  <img src="docs/light.png" alt="用 MindLeaf 规划周末露营，整理营地、装备、美食和活动">
</picture>

## 第一次使用

支持 Windows 10 2004（19041）及以上版本的 x64 系统，包括 Windows 11。发行包自带 .NET 8 和 Windows App SDK 运行库。

- **安装版**　双击 MSI，按提示安装到当前用户目录。从桌面或开始菜单启动，在 Windows 设置的「应用」中卸载。
- **免安装版**　完整解压 ZIP，双击 `MindLeaf.exe`。请保留同目录下的运行库。草稿和偏好仍会写入本机用户目录。

当前版本未进行代码签名，Windows 可能提示未知发布者或阻止运行。请从本项目 Releases 下载，使用 PowerShell 的 `Get-FileHash .\MindLeaf-Setup-x64.msi` 与同版本 `SHA256SUMS.txt` 核对。请保留系统安全防护。

启动后可以直接编辑露营示例。按 **Ctrl+N** 新建，输入中心主题，按 **Tab** 添加分支，按 **Enter** 继续添加同级主题。按 **Ctrl+S** 保存为 `.leaf`。也可以用 **Ctrl+O** 打开随包提供的 [产品发布示例](examples/launch.leaf)。

## 从大纲到导图

- 复制带缩进的多行文本，选中主题后粘贴，按层级生成分支。
- 在画布上拖动主题调整父级和顺序，也可以在大纲中编辑、缩进和排序。
- 按 **Ctrl+F** 搜索，**Ctrl+Shift+F** 聚焦分支，**Ctrl+0** 查看全图。
- 从六套配色中选择主题，切换浅色、深色或跟随系统。文件菜单可导出当前可见分支为 SVG。

最近文件路径和临时草稿保存在本机。意外退出后可从文件菜单恢复草稿并另存为。请主动保存重要修改。详见 [快捷键与草稿说明](docs/guide.txt)。

## 从源码构建

在 Windows x64 上安装 .NET 8 SDK（8.0.4xx），从项目根目录运行以下 PowerShell 命令。

```powershell
dotnet restore src/MindLeaf --locked-mode
dotnet run --project tests -c Release
dotnet run --project src/MindLeaf -c Release
```

制作发行包需要 PowerShell 7.2+ 和 WiX 4。在干净的工作目录中运行以下命令，脚本会执行测试，并将 MSI、ZIP 和校验值写入 `artifacts/release`。再次打包前先移走旧的 `artifacts` 目录。

```powershell
dotnet tool install wix --version 4.0.6 --tool-path .wix/tools
$env:PATH = "$PWD\.wix\tools;$env:PATH"
./scripts/package.ps1
```

欢迎[提交问题和改进](CONTRIBUTING.md)。本项目采用 [MIT 许可证](LICENSE)，允许商用、修改和再分发，请保留版权和许可声明。随包运行库遵循[各自的许可条款](THIRD_PARTY.md)。
