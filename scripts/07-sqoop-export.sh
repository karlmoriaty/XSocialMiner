#!/usr/bin/env bash
# Copyright (c) 2026 karlmoriaty. All rights reserved. | XSocialMiner | https://github.com/karlmoriaty
# 导出六张结果表到 MySQL：先清空再导出，逐表核对条数
set -eu

HERE="$(cd "$(dirname "$0")" && pwd)"
. "$HERE/config.sh"

TABLES="dws_pv_uv_daily dws_hour_traffic dws_url_topn dws_status_dist dws_node_traffic dws_error_rate"
MYSQL="mysql -h${MYSQL_HOST} -u${MYSQL_USER} -p${MYSQL_PASS}"

log "创建结果库与表结构"
$MYSQL < "$HERE/../hadoop/sql/04-mysql.sql"

for T in $TABLES; do
  log "导出 ${T}"
  $MYSQL -e "TRUNCATE TABLE ${MYSQL_DB}.${T};"

  sqoop export \
    --connect "jdbc:mysql://${MYSQL_HOST}:3306/${MYSQL_DB}?useUnicode=true&characterEncoding=utf8" \
    --username "$MYSQL_USER" \
    --password "$MYSQL_PASS" \
    --table "$T" \
    --export-dir "/user/hive/warehouse/${HIVE_DB}.db/${T}" \
    --fields-terminated-by ',' \
    --input-null-string '\\N' \
    --input-null-non-string '\\N' \
    --num-mappers 1

  HIVE_CNT=$(hive -e "SELECT count(*) FROM ${HIVE_DB}.${T};" 2>/dev/null | tail -1 | tr -d '[:space:]')
  MYSQL_CNT=$($MYSQL -N -e "SELECT count(*) FROM ${MYSQL_DB}.${T};")
  log "${T}: hive=${HIVE_CNT} mysql=${MYSQL_CNT}"
  if [ "$HIVE_CNT" != "$MYSQL_CNT" ]; then
    log "条数不一致，终止"
    exit 1
  fi
done

log "全部导出完成且条数一致"
