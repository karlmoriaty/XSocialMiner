-- Copyright (c) 2026 karlmoriaty. All rights reserved. | XSocialMiner | https://github.com/karlmoriaty
-- 网站流量日志数据仓库 DDL
-- 库：xlog_dw
-- 学生：2499041610239 杨鸿记　任务编号：KM-0239

CREATE DATABASE IF NOT EXISTS xlog_dw;
USE xlog_dw;

-- ODS：Flume 落地的原始行
DROP TABLE IF EXISTS ods_access_log;
CREATE EXTERNAL TABLE ods_access_log (
    line STRING
)
PARTITIONED BY (dt STRING)
ROW FORMAT DELIMITED
FIELDS TERMINATED BY '\t'
LINES TERMINATED BY '\n'
STORED AS TEXTFILE
LOCATION '/xlog/2499041610239/raw';

-- ODS：MapReduce 清洗后的有效记录（CSV）
DROP TABLE IF EXISTS ods_clean_log;
CREATE EXTERNAL TABLE ods_clean_log (
    ip          STRING,
    session_id  STRING,
    visit_date  STRING,
    visit_time  STRING,
    method      STRING,
    url_path    STRING,
    status      INT,
    bytes       BIGINT,
    rt          DOUBLE,
    event_id    STRING
)
ROW FORMAT DELIMITED
FIELDS TERMINATED BY ','
LINES TERMINATED BY '\n'
STORED AS TEXTFILE
LOCATION '/xlog/2499041610239/clean';

-- DWD：按业务日期分区、按事件编号去重后的明细
DROP TABLE IF EXISTS dwd_access_log;
CREATE TABLE dwd_access_log (
    ip          STRING,
    session_id  STRING,
    visit_date  STRING,
    visit_time  STRING,
    method      STRING,
    url_path    STRING,
    status      INT,
    bytes       BIGINT,
    rt          DOUBLE,
    event_id    STRING
)
PARTITIONED BY (dt STRING)
ROW FORMAT DELIMITED
FIELDS TERMINATED BY ','
LINES TERMINATED BY '\n'
STORED AS TEXTFILE;

-- DWS：每日 PV / UV / 人均页数 / 错误率
DROP TABLE IF EXISTS dws_pv_uv_daily;
CREATE TABLE dws_pv_uv_daily (
    dt          STRING,
    pv          BIGINT,
    uv          BIGINT,
    avg_pages   DOUBLE,
    err_rate    DOUBLE
)
ROW FORMAT DELIMITED FIELDS TERMINATED BY ',';

-- DWS：分时访问量（0-23 全时段补零）
DROP TABLE IF EXISTS dws_hour_traffic;
CREATE TABLE dws_hour_traffic (
    dt          STRING,
    hour        INT,
    pv          BIGINT,
    uv          BIGINT
)
ROW FORMAT DELIMITED FIELDS TERMINATED BY ',';

-- DWS：热门页面 Top20
DROP TABLE IF EXISTS dws_url_topn;
CREATE TABLE dws_url_topn (
    dt          STRING,
    url_path    STRING,
    pv          BIGINT,
    rk          INT
)
ROW FORMAT DELIMITED FIELDS TERMINATED BY ',';

-- DWS：状态码分布
DROP TABLE IF EXISTS dws_status_dist;
CREATE TABLE dws_status_dist (
    dt          STRING,
    status      INT,
    cnt         BIGINT,
    ratio       DOUBLE
)
ROW FORMAT DELIMITED FIELDS TERMINATED BY ',';

-- DWS：节点流量
DROP TABLE IF EXISTS dws_node_traffic;
CREATE TABLE dws_node_traffic (
    dt          STRING,
    node_ip     STRING,
    pv          BIGINT,
    uv          BIGINT
)
ROW FORMAT DELIMITED FIELDS TERMINATED BY ',';

-- DWS：错误率明细（按状态码分组的错误构成）
DROP TABLE IF EXISTS dws_error_rate;
CREATE TABLE dws_error_rate (
    dt          STRING,
    total       BIGINT,
    err_cnt     BIGINT,
    err_rate    DOUBLE
)
ROW FORMAT DELIMITED FIELDS TERMINATED BY ',';
