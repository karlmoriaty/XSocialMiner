#!/usr/bin/env bash
# Copyright (c) 2026 karlmoriaty. All rights reserved. | XSocialMiner | https://github.com/karlmoriaty
# 三处一致性核对：Hive 与 MySQL 同一天 PV/UV
set -eu

HERE="$(cd "$(dirname "$0")" && pwd)"
. "$HERE/config.sh"

D="${1:-$(echo "$DATES" | awk '{print $1}')}"

log "Hive 结果（${D}）"
hive -e "SELECT dt, pv, uv, avg_pages, err_rate FROM ${HIVE_DB}.dws_pv_uv_daily WHERE dt='${D}';" 2>/dev/null

log "MySQL 结果（${D}）"
mysql -h"${MYSQL_HOST}" -u"${MYSQL_USER}" -p"${MYSQL_PASS}" \
  -e "SELECT dt, pv, uv, avg_pages, err_rate FROM ${MYSQL_DB}.dws_pv_uv_daily WHERE dt='${D}';"

log "Hive 状态码分布"
hive -e "SELECT status, cnt, ratio FROM ${HIVE_DB}.dws_status_dist WHERE dt='${D}' ORDER BY status;" 2>/dev/null

log "MySQL 状态码分布"
mysql -h"${MYSQL_HOST}" -u"${MYSQL_USER}" -p"${MYSQL_PASS}" \
  -e "SELECT status, cnt, ratio FROM ${MYSQL_DB}.dws_status_dist WHERE dt='${D}' ORDER BY status;"
