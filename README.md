# PCL Harness 插件市场

> 基于目前开发的 PCL-Harness 分离出来的插件商店。
> 一个为 [PCL Harness](https://github.com/Badqf/PCL2) 3.7.3+ 提供插件发现、安装与更新的
> 独立插件。市场本身也是普通插件，不依赖启动器内置商店，不占用启动器版本号。

![插件市场页面](docs/screenshots/market.png)

| 自更新提示 | 下载进度 |
| --- | --- |
| ![自更新提示](docs/screenshots/self-update.png) | ![下载进度](docs/screenshots/progress.png) |

## 功能

- **索引发现**：从可配置的 JSON 索引读取插件列表，支持搜索、排序、精简快捷标签筛选与精选优先排序；顶部横向分类「发现 / 可更新 / 已安装 / 收藏」，「已安装」同时包含已启用与已禁用插件。
- **一键安装 / 更新 / 回滚**：下载 `.pclplugin`，按索引声明的 SHA-256 校验后交给宿主导入；卡片内显示下载进度。3.8.3+ 可在卡片上回滚到宿主保留的上一版本，回滚同样排队到重启生效。
- **市场自更新**：市场从 `update.json` 检查自己的新版本，更新后提示「需要重启以生效」并提供快速重启；不打断其他操作。
- **离线缓存**：索引与安装包缓存在插件自己的 data 目录；断网时回退到上一次索引。
- **镜像回退**：安装包与自更新默认按 `ghfast.top` → `gh-proxy.com` → 原地址的顺序尝试；索引始终先试官方 raw，失败再回退镜像。
- **本地管理**：显示已安装版本与启用状态，支持安装、更新、启用、禁用、卸载、回滚；分类只统计索引中的插件。
- **兼容性提示**：索引可声明插件支持的启动器版本范围，卡片在标签后显示「适配 …」；当前启动器不在范围内时卡片变暗并提示，安装/更新按钮禁用。
- **自适应卡片与独立详情页**：卡片随窗口宽度自动切换单列紧凑 / 双列等高网格，配备大尺寸矢量图标（支持索引可选 `icon`）；主动作突出显示，次要操作收进「⋯」菜单；点击卡片平滑进入页内独立详情页，查看兼容性体检、一键复制 SHA-256、更新说明与完整管理操作。
- **下载量**：索引可携带 Release 资产的累计下载量，卡片显示「下载 N」；缺失时不显示，不伪造 0。
- **收藏**：卡片可一键收藏，收藏列表保存在插件自己的 `data/favorites.txt`，不写 `.json`，避免触发起动器热重载。
- **签名状态**：3.8.3+ 的详情里显示宿主读取的签名状态（未签名 / 已签名 / 无效 / 未知发布者）；市场本身不验证签名。
- **旧宿主降级**：下载结果分类、回滚、签名状态等 3.8.3 能力通过反射探测，缺失时自动退回旧行为，`minApiVersion` 仍为 6。
- **权限边界**：使用 `plugins` 权限调用宿主管理 API；访问未知主机时通过 `net.dynamic`
  弹窗申请，授权记录长期有效并可撤销。

## 安装

要求 **PCL Harness 3.7.3 或更高版本**（插件 API v6），系统为 Windows 10/11，
启动器使用 .NET Framework 4.8。3.8.3+ 额外支持回滚与签名状态显示；旧宿主会自动降级。

1. 从 [Releases](https://github.com/Badqf/PCL-Harness-Market/releases) 下载最新的
   `pcl-harness-market-<version>.pclplugin`。
2. 打开启动器 →「插件」→「导入插件…」，选择下载的包。
3. 导入后插件默认未启用，在插件列表里启用「插件市场」。
4. 标题栏出现「插件市场」入口。

也可以手动把 `plugin.json` 与 `PCLHarness.Market.dll` 放进
`PCLHarness\Plugins\pcl-harness-market\`，再在插件页启用。

## 使用

- 顶部搜索框按名称、作者、标签过滤，支持排序与快捷标签筛选；分类标签横向切换「发现 / 可更新 / 已安装 / 收藏」。
- 右上角刷新图标按钮立即拉取索引；点击卡片空白处（或「⋯」→「查看详情」）平滑进入独立详情页，左上角「← 返回插件市场」返回列表；有多个可更新插件时顶部提供「全部更新」横幅。
- 安装完成后插件**默认不启用**，需要手动点「启用」——启用等于运行插件代码。
- 更新正在运行的插件时，3.7.4+ 会把新版本放进待生效队列；完成后按提示点「立即重启」即可加载新版本。3.7.3 需要手动禁用、重启启动器后再更新。
- 3.8.3+ 若卡片的 `↶` 可用，可回滚到宿主保留的上一版本；回滚同样进入待生效队列。
- 3.8.3+ 若宿主要求确认中/高风险权限，市场的「启用」会被拒绝并提示到「插件」页手动确认信任。
- 市场页只列出索引里的插件；自己导入、或已从索引下架的插件，请到「插件」页管理。
- 市场自身的更新入口在控制卡下方，只有检测到新版本或存在待重启更新时才显示。

### 设置

| 设置 | 默认 | 说明 |
| --- | --- | --- |
| 索引地址 | 本仓库 `main/index.json` 的 raw 地址 | 可填自建镜像或本地开发服务器。 |
| 优先使用镜像 | 开 | 安装包与自更新优先走 `ghfast.top` / `gh-proxy.com`；索引仍先试官方 raw，失败回退镜像。 |
| 打开时自动刷新 | 开 | 进入市场时后台更新索引；关闭后只读缓存。 |

设置由宿主自动持久化到 `Plugins\plugins.settings.json`。

## 官方补位插件

PCL Harness 3.9.0 起，本体不再内置「下载」「联机」页面，改为由官方插件提供。市场索引内置两个补位插件：

| 插件 | id | 作用 | 要求 |
| --- | --- | --- | --- |
| 下载页面 | `download-page` | 恢复顶栏「下载」页：游戏、Mod、整合包、资源包、光影包与数据包 | 3.9.0+ / API v8 |
| 联机页面 | `link-page` | 恢复顶栏「联机」页：房间码 P2P 直连与 TUN 模式 | 3.9.0+ / API v8 |

两者都只申请 `ui` 权限，页面内容仍由启动器内核渲染；启用后标签立即出现，禁用或卸载后立即收回，不删除已下载内容或联机设置。

## 本地开发

工具链需要 Windows PowerShell 5.1+、Roslyn `vbc.exe` 与 .NET Framework 4.8 参考程序集。
`build.ps1` 会依次查找：

1. `-Launcher` 参数；
2. 环境变量 `PCL_HARNESS_EXE`；
3. 脚本同目录的 `PCL Harness.exe`；
4. `F:\PCL2-Release\PCL Harness.exe`。

参考程序集默认取 NuGet 缓存
`microsoft.netframework.referenceassemblies.net48\1.0.3\build\.NETFramework\v4.8`，
可用 `-ReferencePath` 覆盖。

```powershell
# 编译到仓库根目录的 PCLHarness.Market.dll
powershell -ExecutionPolicy Bypass -File .\build.ps1

# 打包（输出 dist\pcl-harness-market-<version>.pclplugin）
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Pack

# 本地预览索引与安装包（默认 _dev\www，端口 8765）
powershell -ExecutionPolicy Bypass -File .\tools\dev-server.ps1
```

调试时把「索引地址」指向 `http://127.0.0.1:8765/index.json`。首次访问回环地址会触发
`net.dynamic` 授权弹窗，这是宿主的安全机制。

`_dev/` 是本地测试目录，已被 `.gitignore` 排除；可参考
[`docs/PUBLISHING.md`](docs/PUBLISHING.md) 构造一个测试条目。

## 索引与发布插件

索引格式见 [`index/schema.md`](index/schema.md)，插件作者流程见
[`docs/PUBLISHING.md`](docs/PUBLISHING.md)。简短版：

1. 在插件仓库发布 Release，上传 `.pclplugin`，记下稳定下载地址与 SHA-256。
2. 在市场仓库新增 `index/plugins/<id>.json`，填写 `latest`。
3. 运行 `tools\make-index.ps1` 生成根 `index.json`，提交 PR。

`latest` 可选填 `minLauncher` / `maxLauncher`（如 `"minLauncher": "3.9.0"`）。市场会把范围显示在标签后；当前启动器不在范围内时，卡片变暗、显示不兼容提示并禁用安装/更新。它们只影响展示与安装入口，不替代 `minApiVersion`。

### 自动同步 GitHub Release

GitHub Release 来源的条目可以交给
[`.github/workflows/sync-index.yml`](.github/workflows/sync-index.yml) 自动同步：
工作流每 10 分钟运行一次，也可在 Actions 页手动触发。它在源条目里读取：

```json
"source": {
  "type": "github",
  "repo": "Badqf/PCLH-Ai-chat-Plugin",
  "asset": "aichat-*.pclplugin"
}
```

只更新 `latest` 的版本、发布时间、大小、SHA-256 与下载地址；`featured`、摘要、
描述、标签和 `notes` 保持人工维护。用 `latest.package` 的本地包条目应加
`"sync": false`，不会被自动覆盖。同步后脚本会重新生成 `index.json`，只有确实
变化时才提交。

## 下载量

索引条目携带 `downloads.total` 时，客户端卡片会显示「下载 N」；缺失时不显示，不伪造 0。目前 `update-downloads.yml` 只汇总本市场仓库的 Release 资产下载计数；`index.json` 中的 4 个条目均为仓库本地包（`download-page`、`link-page`）或托管在外部仓库（`aichat`、`aiplus`），因此当前均不包含 `downloads` 字段。完整方案（一期由 Action 把 Release `download_count` 烘焙进 `index.json`；二期用 Cloudflare Worker 做趋势）见
[`docs/DOWNLOAD-STATS.md`](docs/DOWNLOAD-STATS.md)。

## 目录结构

```
plugin.json              插件清单
MarketPlugin.vb          插件入口：页面、设置、事件、后台任务
MarketPage.vb            市场 UI
MarketClient.vb          索引/包下载、镜像回退、缓存、安装调用
MarketModel.vb           索引模型、JSON 读取、版本比较
build.ps1 / pack.ps1     编译与打包
index.json               生成的根索引（默认拉取地址）
index/schema.md          索引格式说明
index/plugins/           插件条目源文件（每个 <id>.json）
tools/make-index.ps1     校验条目并生成 index.json
tools/dev-server.ps1     本地静态服务器
docs/                    设计、发布说明、截图
```

## 兼容性与已知限制

- 只面向 **PCL Harness 3.7.3+ / API v6**；旧版启动器没有 `plugins` 权限与管理 API。
- **运行中的插件不能直接替换**：3.7.4+ 由宿主排队到 `Plugins\.pending`，重启后生效；3.7.3 需要先禁用、重启启动器，再更新或卸载。
- 回滚依赖宿主保留的备份（3.8.3+）；市场不评分、不评论，也不自行验证签名，只展示宿主读取的签名状态。
- 3.8.3+ 对声明中/高风险权限的插件，启用需要宿主侧确认信任；市场会提示去「插件」页操作。
- 镜像由第三方提供，可用性不受本项目控制；摘要校验只保证字节一致，不保证来源可信。
- 索引缓存 3 分钟；强制刷新会重新走网络。

## 许可

插件与仓库内容沿用《PCL 分发有限许可》，见 [LICENSE](LICENSE)。

