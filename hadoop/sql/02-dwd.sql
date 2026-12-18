-- Copyright (c) 2026 karlmoriaty. All rights reserved. | XSocialMiner | https://github.com/karlmoriaty
-- 建仓：注册 ODS 分区 → 去重写入 DWD
USE xlog_dw;

SET hive.exec.dynamic.partition = true;
SET hive.exec.dynamic.partition.mode = nonstrict;
SET hive.exec.max.dynamic.partitions = 1000;

-- 分区注册：按 Flume 落地的日期目录逐个添加（日期由脚本传入，此处为示例）
ALTER TABLE ods_access_log ADD IF NOT EXISTS
    PARTITION (dt = '2026-12-15') LOCATION '/xlog/2499041610239/raw/2026-12-15';
ALTER TABLE ods_access_log ADD IF NOT EXISTS
    PARTITION (dt = '2026-12-16') LOCATION '/xlog/2499041610239/raw/2026-12-16';
ALTER TABLE ods_access_log ADD IF NOT EXISTS
    PARTITION (dt = '2026-12-17') LOCATION '/xlog/2499041610239/raw/2026-12-17';

-- 去重：同一 event_id 只保留最早一条
INSERT OVERWRITE TABLE dwd_access_log PARTITION (dt)
SELECT ip, session_id, visit_date, visit_time, method,
       url_path, status, bytes, rt, event_id, visit_date AS dt
FROM (
    SELECT ip, session_id, visit_date, visit_time, method,
           url_path, status, bytes, rt, event_id,
           row_number() OVER (PARTITION BY event_id ORDER BY visit_time) AS rn
    FROM ods_clean_log
) t
WHERE rn = 1;

-- 核对：原始行数 / 去重后行数
SELECT 'ods_raw_rows' AS metric, count(*) AS value FROM ods_access_log
UNION ALL
SELECT 'ods_clean_rows', count(*) FROM ods_clean_log
UNION ALL
SELECT 'dwd_rows', count(*) FROM dwd_access_log
UNION ALL
SELECT 'dwd_distinct_event', count(DISTINCT event_id) FROM dwd_access_log;
