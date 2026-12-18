-- Copyright (c) 2026 karlmoriaty. All rights reserved. | XSocialMiner | https://github.com/karlmoriaty
-- 指标分析：六张 DWS 结果表
USE xlog_dw;

-- 1. 每日 PV / UV / 人均页面数 / 错误率
INSERT OVERWRITE TABLE dws_pv_uv_daily
SELECT dt,
       count(*)                                            AS pv,
       count(DISTINCT session_id)                          AS uv,
       round(count(*) / count(DISTINCT session_id), 2)     AS avg_pages,
       round(sum(if(status >= 400, 1, 0)) * 100.0 / count(*), 2) AS err_rate
FROM dwd_access_log
GROUP BY dt;

-- 2. 分时访问量：0-23 全时段，缺失补 0
CREATE TABLE IF NOT EXISTS dim_hour (h INT);
INSERT OVERWRITE TABLE dim_hour
SELECT explode(array(0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,19,20,21,22,23));

INSERT OVERWRITE TABLE dws_hour_traffic
SELECT d.dt, hh.h, nvl(t.pv, 0), nvl(t.uv, 0)
FROM (SELECT DISTINCT dt FROM dwd_access_log) d
JOIN dim_hour hh
LEFT JOIN (
    SELECT dt,
           int(substr(visit_time, 1, 2)) AS hour_no,
           count(*)                      AS pv,
           count(DISTINCT session_id)    AS uv
    FROM dwd_access_log
    GROUP BY dt, int(substr(visit_time, 1, 2))
) t ON t.dt = d.dt AND t.hour_no = hh.h;

-- 3. 热门页面 Top20（去掉 query 参数后聚合）
INSERT OVERWRITE TABLE dws_url_topn
SELECT dt, url_path, pv, rk
FROM (
    SELECT dt, url_path, count(*) AS pv,
           row_number() OVER (PARTITION BY dt ORDER BY count(*) DESC) AS rk
    FROM (
        SELECT dt, split(url_path, '\\?')[0] AS url_path
        FROM dwd_access_log
    ) x
    GROUP BY dt, url_path
) y
WHERE rk <= 20;

-- 4. 状态码分布
INSERT OVERWRITE TABLE dws_status_dist
SELECT a.dt, a.status, a.cnt, round(a.cnt * 100.0 / b.total, 2) AS ratio
FROM (
    SELECT dt, status, count(*) AS cnt
    FROM dwd_access_log
    GROUP BY dt, status
) a
JOIN (
    SELECT dt, count(*) AS total
    FROM dwd_access_log
    GROUP BY dt
) b ON a.dt = b.dt;

-- 5. 节点流量
INSERT OVERWRITE TABLE dws_node_traffic
SELECT dt, ip, count(*) AS pv, count(DISTINCT session_id) AS uv
FROM dwd_access_log
GROUP BY dt, ip;

-- 6. 错误率明细
INSERT OVERWRITE TABLE dws_error_rate
SELECT dt, count(*) AS total,
       sum(if(status >= 400, 1, 0)) AS err_cnt,
       round(sum(if(status >= 400, 1, 0)) * 100.0 / count(*), 2) AS err_rate
FROM dwd_access_log
GROUP BY dt;

-- 核对：同一天三处数值（供报告截图）
SELECT dt, pv, uv, avg_pages, err_rate FROM dws_pv_uv_daily ORDER BY dt;
SELECT dt, hour, pv, uv FROM dws_hour_traffic ORDER BY dt, hour;
SELECT dt, url_path, pv, rk FROM dws_url_topn ORDER BY dt, rk LIMIT 20;
SELECT dt, status, cnt, ratio FROM dws_status_dist ORDER BY dt, status;
