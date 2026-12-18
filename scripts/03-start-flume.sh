#!/usr/bin/env bash
# Copyright (c) 2026 karlmoriaty. All rights reserved. | XSocialMiner | https://github.com/karlmoriaty
# 通过 Flume 把一个业务日的日志采集进 HDFS
# 用法：./03-start-flume.sh 2026-12-15
set -eu

HERE="$(cd "$(dirname "$0")" && pwd)"
. "$HERE/config.sh"

DATE="${1:?用法: $0 <业务日期 yyyy-MM-dd>}"
CONF="/tmp/xlog-agent-${DATE}.conf"

sed "s|__DATE__|${DATE}|g" "$HERE/../hadoop/conf/xlog-agent.conf.tpl" > "$CONF"

log "启动 Flume，采集 ${DATE} 的日志 -> ${HDFS_BASE}/raw/${DATE}"
"${FLUME_HOME}/bin/flume-ng" agent \
  --conf "${FLUME_HOME}/conf" \
  --conf-file "$CONF" \
  --name a1 \
  -Dflume.root.logger=INFO,console > "/tmp/flume-${DATE}.log" 2>&1 &

FLUME_PID=$!
log "Flume PID=${FLUME_PID}，日志 /tmp/flume-${DATE}.log"

for i in $(seq 1 60); do
  sleep 5
  LINES=$(hdfs dfs -cat "${HDFS_BASE}/raw/${DATE}"/xlog-* 2>/dev/null | wc -l || true)
  if [ -d "${HDFS_BASE}/raw/${DATE}" ] && [ "$LINES" -ge 1000 ]; then
    log "已采集 ${LINES} 行"
    break
  fi
done

kill "$FLUME_PID" 2>/dev/null || true
sleep 3
FINAL=$(hdfs dfs -cat "${HDFS_BASE}/raw/${DATE}"/xlog-* 2>/dev/null | wc -l || true)
log "完成：HDFS ${HDFS_BASE}/raw/${DATE} 共 ${FINAL} 行"
