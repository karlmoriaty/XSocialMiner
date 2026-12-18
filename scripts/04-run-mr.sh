#!/usr/bin/env bash
# Copyright (c) 2026 karlmoriaty. All rights reserved. | XSocialMiner | https://github.com/karlmoriaty
# 提交 MapReduce 清洗作业并打印计数器
set -eu

HERE="$(cd "$(dirname "$0")" && pwd)"
. "$HERE/config.sh"

OUT="${HDFS_BASE}/clean"
ARCHIVE="${HDFS_BASE}/archive"
STAMP=$(date '+%Y%m%d-%H%M%S')

hdfs dfs -mkdir -p "$ARCHIVE"
if hdfs dfs -test -d "$OUT"; then
  hdfs dfs -mv "$OUT" "${ARCHIVE}/clean-${STAMP}"
  log "旧结果已归档到 ${ARCHIVE}/clean-${STAMP}"
fi

log "提交清洗作业：${HDFS_BASE}/raw -> ${OUT}"
hadoop jar "$MR_JAR" "$MR_MAIN" "${HDFS_BASE}/raw" "$OUT"

log "输出文件清单"
hdfs dfs -ls "$OUT" | tail -n +2

log "有效条数：$(hdfs dfs -cat "${OUT}/valid-r-"* 2>/dev/null | wc -l)"
log "异常条数：$(hdfs dfs -cat "${OUT}/invalid-r-"* 2>/dev/null | wc -l)"
log "异常样本（前 5 条）"
hdfs dfs -cat "${OUT}/invalid-r-"* 2>/dev/null | head -5 || true
