#!/usr/bin/env bash
# Copyright (c) 2026 karlmoriaty. All rights reserved. | XSocialMiner | https://github.com/karlmoriaty
# 指标分析：生成六张 DWS 结果表
set -eu

HERE="$(cd "$(dirname "$0")" && pwd)"
. "$HERE/config.sh"

BEELINE="beeline -u jdbc:hive2://hadoop3:10000 -n root --silent=true"

log "执行指标 SQL"
$BEELINE -f "$HERE/../hadoop/sql/03-analysis.sql"

log "PV/UV 结果"
$BEELINE -e "SELECT * FROM ${HIVE_DB}.dws_pv_uv_daily ORDER BY dt;"
