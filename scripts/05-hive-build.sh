#!/usr/bin/env bash
# Copyright (c) 2026 karlmoriaty. All rights reserved. | XSocialMiner | https://github.com/karlmoriaty
# 建仓：建库建表 + 注册分区 + 去重写入 DWD
set -eu

HERE="$(cd "$(dirname "$0")" && pwd)"
. "$HERE/config.sh"

BEELINE="beeline -u jdbc:hive2://hadoop3:10000 -n root --silent=true"

log "创建库表"
$BEELINE -f "$HERE/../hadoop/sql/01-ddl.sql"

log "注册 ODS 分区"
for D in $DATES; do
  $BEELINE -e "ALTER TABLE ${HIVE_DB}.ods_access_log ADD IF NOT EXISTS PARTITION (dt='${D}') LOCATION '${HDFS_BASE}/raw/${D}';"
done

log "去重写入 DWD"
$BEELINE -f "$HERE/../hadoop/sql/02-dwd.sql"

log "核对行数"
$BEELINE -e "SELECT dt, count(*) FROM ${HIVE_DB}.dwd_access_log GROUP BY dt ORDER BY dt;"
