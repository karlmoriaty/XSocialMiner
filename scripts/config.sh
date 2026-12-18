#!/usr/bin/env bash
# Copyright (c) 2026 karlmoriaty. All rights reserved. | XSocialMiner | https://github.com/karlmoriaty
# 全局配置：所有脚本共用
set -eu

export STUDENT_NO="2499041610239"
export TASK_NO="KM-0239"
export HDFS_BASE="/xlog/${STUDENT_NO}"
export LOCAL_LOG_DIR="/export/data/weblog/${STUDENT_NO}"
export HIVE_DB="xlog_dw"
export MYSQL_DB="xlog_report"
export MYSQL_HOST="hadoop3"
export MYSQL_USER="root"
export MR_JAR="/export/data/xlog-clean-jar-with-dependencies.jar"
export MR_MAIN="cn.xsm.xlog.CleanDriver"
export DATES="2026-12-15 2026-12-16 2026-12-17"
export FLUME_HOME="/export/servers/flume-1.9.0"

# 口令不入库：优先读取同目录下的 config.local.sh（已在 .gitignore 中排除）
if [ -f "$(dirname "$0")/config.local.sh" ]; then
  # shellcheck source=/dev/null
  . "$(dirname "$0")/config.local.sh"
fi

if [ -z "${MYSQL_PASS:-}" ]; then
  echo "缺少 MYSQL_PASS：请复制 config.local.sh.example 为 config.local.sh 并填写" >&2
  exit 1
fi

log() {
  printf '[%s] %s\n' "$(date '+%H:%M:%S')" "$*"
}
