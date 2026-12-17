# XSocialMiner

从「单机社交数据抓取工具」演进为「网站流量日志分析平台」的一次版本升级。

v1 是一个本地抓取工具：Python + Playwright 抓取 X（Twitter）内容，WPF 前端展示任务与趋势，数据落 SQLite。
v2 保留原有 WPF 前端资产，新增 C# 访问日志生成器、B 站真实采集器，并接入 Flume → HDFS → MapReduce → Hive → Sqoop → MySQL 的大数据链路，由 WPF 看板直连结果库展示指标。

## 系统架构

```
┌──────────────────────┐        ┌────────────┐        ┌─────────────┐
│ XSocialMiner.LogGen  │  log   │   Flume    │  HDFS  │ MapReduce   │
│ (C# 模拟访问日志)      ├───────►│ exec+hdfs  ├───────►│ 清洗/异常分离 │
└──────────────────────┘        └────────────┘        └──────┬──────┘
┌──────────────────────┐                                     │
│ XSocialMiner.Collector│  real status/bytes/rt               │ CSV
│ (C# 真实采集样本)      │                                     ▼
└──────────────────────┘                            ┌──────────────────┐
                                                    │ Hive xlog_dw     │
                                                    │ ODS→DWD→DWS      │
                                                    └────────┬─────────┘
                                                             │ Sqoop
                                                             ▼
┌──────────────────────┐        ┌────────────┐        ┌──────────────┐
│ DarknessRise (WPF)   │◄───────┤  MySQL     │◄───────┤ xlog_report  │
│ 看板：PV/UV/状态码/分时 │ 查询   │ 结果库      │  导出   │ 六张结果表     │
└──────────────────────┘        └────────────┘        └──────────────┘
```

## 目录结构

```
XSocialMiner/
├── DarknessRise/                WPF 前端（v2 中改造为数据看板）
├── src/
│   └── XSocialMiner.Core/       日志模型与解析器（C#）
├── tools/
│   ├── XSocialMiner.LogGen/     模拟访问日志生成器（C# 控制台）
│   └── XSocialMiner.Collector/  真实采集器（规划中）
├── tests/
│   └── XSocialMiner.Tests/      xUnit 测试（格式契约、生成器）
├── hadoop/
│   ├── xlog-clean/              MapReduce 清洗工程（Java + Maven）
│   ├── conf/                    Flume 采集配置模板
│   └── sql/                     Hive DDL、指标 SQL、MySQL DDL
├── scripts/                     采集/清洗/建仓/导出/核对脚本
├── samples/                     日志样本（契约样例）
└── python/                      v1 的 X 抓取器（legacy，保留不删除）
```

## 访问日志格式

一行一条，与 Nginx combined 兼容，`remote_user` 位承载采集会话：

```
192.168.30.11 - sess-KM0239-20261215T093000-01 [15/Dec/2026:09:30:00 +0800] "GET /x/web-interface/view?bvid=BV1xx411c7mD HTTP/1.1" 200 18432 "-" "Mozilla/5.0 ..." 0.352
```

| 字段 | 含义 |
|---|---|
| remote_ip | 采集节点 IP |
| session_id | 访客会话，`sess-KM0239-<时间戳>-<序号>` |
| time_local | `dd/MMM/yyyy:HH:mm:ss +0800` |
| request | 方法 + 路径 + 协议 |
| status / body_bytes | HTTP 状态码、响应字节数 |
| referer / user_agent | 扩展字段 |
| request_time | 响应耗时（秒） |

## 快速开始

### 1. 生成模拟日志（Windows）

```powershell
.\scripts\windows\01-gen-log.ps1 -Days 3 -RowsPerDay 35000 -Start 2026-12-15
```

输出 `data/access-20261215.log` 等文件，共约 10.5 万行。

### 2. 上传到集群

```powershell
.\scripts\windows\02-upload.ps1 -Host 192.168.30.11
```

### 3. 采集进 HDFS

```bash
cd scripts && cp config.local.sh.example config.local.sh   # 填入数据库口令
./03-start-flume.sh 2026-12-15
```

### 4. 清洗

```bash
./04-run-mr.sh
```

### 5. 建仓与去重

```bash
./05-hive-build.sh
./06-hive-analyze.sh
```

### 6. 导出与核对

```bash
./07-sqoop-export.sh
./99-verify.sh 2026-12-15
```

### 7. 看板

```powershell
dotnet run --project DarknessRise/DarknessRise.csproj
```

## 环境版本

| 组件 | 版本 |
|---|---|
| CentOS | 7.9 |
| JDK | 8 |
| Hadoop | 3.3.0 |
| Flume | 1.9.0 |
| Hive | 3.1.2 |
| Sqoop | 1.4.7 |
| MySQL | 5.7 |
| .NET | 10.0 |
| Maven | 3.9 |

## 数据声明

- 主数据由 `XSocialMiner.LogGen` 模拟生成，符合课程「模拟网站访问日志数据」的要求，可复现（固定 seed）。
- `XSocialMiner.Collector` 仅在需要真实样本时使用，遵守目标站 robots 与频率限制，不登录、不绕过风控。
- 仓库不包含任何真实用户名、口令或个人信息；数据目录 `data/` 已被忽略。

## License

MIT
